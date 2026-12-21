using System.Collections.Concurrent;
using System.Data;
using System.Data.Common;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;

namespace WMS.Practice.Application.Services.InventoryReports
{
    /// <summary>Bound parameters for one report query. Values are never concatenated into SQL.</summary>
    public sealed class ReportParams
    {
        private readonly List<NpgsqlParameter> _items = new();
        public IReadOnlyList<NpgsqlParameter> Items => _items;

        /// <summary>Adds a value and returns its placeholder (for example <c>@p3</c>).</summary>
        public string Add(object? value)
        {
            var name = "p" + (_items.Count + 1);
            _items.Add(new NpgsqlParameter(name, value ?? DBNull.Value));
            return "@" + name;
        }

        public string AddText(string value) => Add(value);
    }

    /// <summary>The connection of one read-only report transaction.</summary>
    public sealed class ReportSession
    {
        private readonly DbConnection _connection;
        private readonly DbTransaction _transaction;
        private readonly int _timeoutMs;

        public ReportSession(DbConnection connection, DbTransaction transaction, int timeoutMs)
        {
            _connection = connection;
            _transaction = transaction;
            _timeoutMs = timeoutMs;
        }

        public async Task<List<T>> QueryAsync<T>(string sql, ReportParams? parameters, CancellationToken ct) where T : new()
        {
            var map = RowMapper<T>.Properties;
            var result = new List<T>();

            try
            {
                await using var command = CreateCommand(sql, parameters);
                await using var reader = await command.ExecuteReaderAsync(ct);

                var targets = new PropertyInfo?[reader.FieldCount];
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    map.TryGetValue(Normalize(reader.GetName(i)), out targets[i]);
                }

                while (await reader.ReadAsync(ct))
                {
                    var row = new T();
                    for (var i = 0; i < targets.Length; i++)
                    {
                        var property = targets[i];
                        if (property is null || await reader.IsDBNullAsync(i, ct))
                        {
                            continue;
                        }

                        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                        var value = reader.GetValue(i);
                        property.SetValue(row, type.IsInstanceOfType(value) ? value : Convert.ChangeType(value, type));
                    }
                    result.Add(row);
                }
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.QueryCanceled)
            {
                throw new ReportTimeoutException(_timeoutMs, ex);
            }

            return result;
        }

        private static string Normalize(string name) => name.Replace("_", "").ToLowerInvariant();

        private DbCommand CreateCommand(string sql, ReportParams? parameters)
        {
            var command = _connection.CreateCommand();
            command.Transaction = _transaction;
            command.CommandText = sql;
            command.CommandTimeout = Math.Max(30, _timeoutMs / 1000 + 10);
            if (parameters is not null)
            {
                foreach (var p in parameters.Items)
                {
                    command.Parameters.Add(p);
                }
            }
            return command;
        }

        private static class RowMapper<T>
        {
            private static string Normalize(string name) => name.Replace("_", "").ToLowerInvariant();

            // Column names come back lower-case from PostgreSQL (snake_case aliases are allowed),
            // so match property names ignoring case and underscores.
            public static readonly Dictionary<string, PropertyInfo> Properties = typeof(T)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite)
                .ToDictionary(p => Normalize(p.Name), p => p);
        }
    }

    public interface IReportDb
    {
        /// <summary>
        /// Runs <paramref name="work"/> in one read-only transaction with a statement timeout.
        /// A timeout raises <see cref="ReportTimeoutException"/>; it never returns partial data.
        /// </summary>
        Task<T> RunAsync<T>(Func<ReportSession, Task<T>> work, CancellationToken ct);
    }

    public class ReportDb : IReportDb
    {
        public const int DefaultTimeoutMs = 5000;

        private readonly WMSDbContext _context;
        private readonly int _timeoutMs;

        public ReportDb(WMSDbContext context, IConfiguration configuration)
        {
            _context = context;
            _timeoutMs = int.TryParse(configuration["InventoryReport:StatementTimeoutMs"], out var ms) && ms > 0 ? ms : DefaultTimeoutMs;
        }

        public async Task<T> RunAsync<T>(Func<ReportSession, Task<T>> work, CancellationToken ct)
        {
            var connection = _context.Database.GetDbConnection();
            var wasClosed = connection.State != ConnectionState.Open;
            if (wasClosed)
            {
                await connection.OpenAsync(ct);
            }

            try
            {
                await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);

                await using (var setup = connection.CreateCommand())
                {
                    setup.Transaction = transaction;
                    // _timeoutMs is a number from configuration, not request text.
                    setup.CommandText = $"SET TRANSACTION READ ONLY; SET LOCAL statement_timeout = {_timeoutMs}";
                    await setup.ExecuteNonQueryAsync(ct);
                }

                var session = new ReportSession(connection, transaction, _timeoutMs);
                var result = await work(session);
                await transaction.RollbackAsync(ct); // read-only: nothing to commit
                return result;
            }
            finally
            {
                if (wasClosed)
                {
                    await connection.CloseAsync();
                }
            }
        }
    }
}
