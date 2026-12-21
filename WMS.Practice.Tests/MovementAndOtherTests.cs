using System.Net;
using WMS.Practice.Application.DTOs.InventoryReportDTOs;
using WMS.Practice.Application.Services.InventoryReports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using WMS.Practice.Application.Exceptions;

namespace WMS.Practice.Tests;

[Collection("api")]
public class MovementTests
{
    private readonly ApiFixture _api;
    public MovementTests(ApiFixture api) => _api = api;

    private Task<ApiResult> Get(string url) => _api.GetAsync("WarehouseAPI/InventoryReport/" + url);

    [PostgresFact]
    public async Task Movement_for_a_mid_period_splits_opening_received_adjusted_and_closing()
    {
        var r = await Get("MovementReport?from=2026-11-15&to=2026-11-30");
        Assert.Equal("2026-11-15", r.Json.GetProperty("from").GetString());

        var steel = r.Row("materialId", "M1");
        Assert.Equal(19870, steel.GetProperty("opening").GetDouble());   // 20000 - 100 - 30 (positive-stored issue)
        Assert.Equal(9500, steel.GetProperty("received").GetDouble());
        Assert.Equal(0, steel.GetProperty("issued").GetDouble());
        Assert.Equal(-50, steel.GetProperty("adjusted").GetDouble());
        Assert.Equal(29320, steel.GetProperty("closing").GetDouble());
        Assert.Equal(29490, steel.GetProperty("currentStock").GetDouble());
        Assert.False(steel.GetProperty("reconciled").GetBoolean()); // L1 logs say 19820 but 9490 is on the shelf
        Assert.Equal("kg", steel.GetProperty("unit").GetString());
    }

    [PostgresFact]
    public async Task Issues_are_positive_numbers_and_an_issue_stored_positive_counts_like_a_negative_one()
    {
        var r = await Get("MovementReport?from=2026-11-01&to=2026-11-30");
        var steel = r.Row("materialId", "M1");
        Assert.Equal(0, steel.GetProperty("opening").GetDouble());
        Assert.Equal(29500, steel.GetProperty("received").GetDouble());
        Assert.Equal(130, steel.GetProperty("issued").GetDouble()); // LG2 stored -100 and LG3 stored +30
        Assert.Equal(29320, steel.GetProperty("closing").GetDouble());

        var bolt = r.Row("materialId", "M2");
        Assert.Equal(500, bolt.GetProperty("received").GetDouble());
        Assert.Equal(450, bolt.GetProperty("issued").GetDouble());
        Assert.Equal(50, bolt.GetProperty("closing").GetDouble());
        Assert.True(bolt.GetProperty("reconciled").GetBoolean());
    }

    [PostgresFact]
    public async Task Stock_without_any_log_still_appears_and_is_not_reconciled()
    {
        var r = await Get("MovementReport?from=2026-11-01&to=2026-11-30");
        var glue = r.Row("materialId", "M3");
        Assert.Equal(20, glue.GetProperty("currentStock").GetDouble());
        Assert.Equal(0, glue.GetProperty("received").GetDouble());
        Assert.False(glue.GetProperty("reconciled").GetBoolean());
        Assert.False(r.Json.GetProperty("reconciled").GetBoolean());
        Assert.DoesNotContain("M4", r.Column("materialId")); // all zero: dropped
    }

    [PostgresFact]
    public async Task Movement_rows_are_ordered_by_issued_then_received()
    {
        var r = await Get("MovementReport?from=2026-11-01&to=2026-11-30");
        Assert.Equal(new[] { "M2", "M1", "M3" }.Length, r.Column("materialId").Length);
        Assert.Equal("M2", r.Rows[0].GetProperty("materialId").GetString()); // issued 450 beats 130
    }

    [PostgresFact]
    public async Task Movement_by_lot_reconciles_each_lot_on_its_own()
    {
        var r = await Get("MovementReport?from=2026-11-01&to=2026-11-30&groupBy=lot");
        Assert.True(r.RowWhere(("lotNumber", "L2")).GetProperty("reconciled").GetBoolean());
        Assert.False(r.RowWhere(("lotNumber", "L1")).GetProperty("reconciled").GetBoolean());
        Assert.Equal(10500, r.RowWhere(("lotNumber", "L3")).GetProperty("currentStock").GetDouble()); // stock, no logs
        Assert.DoesNotContain("L6", r.Column("lotNumber"));
        Assert.Equal("M1", r.RowWhere(("lotNumber", "L2")).GetProperty("materialId").GetString());
    }

    [PostgresFact]
    public async Task Movement_by_warehouse_and_filters()
    {
        var byWarehouse = await Get("MovementReport?from=2026-11-01&to=2026-11-30&groupBy=warehouse");
        Assert.All(byWarehouse.Column("warehouseId"), w => Assert.Equal("WH1", w));

        // only bolts: log and stock agree, so the whole report is reconciled
        var bolts = await Get("MovementReport?from=2026-11-01&to=2026-11-30&materialId=m2");
        Assert.Equal(new[] { "M2" }, bolts.Column("materialId"));
        Assert.True(bolts.Json.GetProperty("reconciled").GetBoolean());

        var none = await Get("MovementReport?from=2026-11-01&to=2026-11-30&warehouseId=WH2");
        Assert.Equal(HttpStatusCode.OK, none.Status);
        Assert.Empty(none.RowList);
    }

    [PostgresFact]
    public async Task SearchStockTakes_returns_rows_totals_and_the_difference_by_location()
    {
        var r = await Get("SearchStockTakes");
        Assert.Equal(new[] { "ST2", "ST1" }, r.Column("stockTakeId"));

        var st1 = r.Row("stockTakeId", "ST1");
        Assert.Equal(9500, st1.GetProperty("before").GetDouble());
        Assert.Equal(9490, st1.GetProperty("after").GetDouble());
        Assert.Equal(-10, st1.GetProperty("difference").GetDouble());
        Assert.Equal("A.1.1: -10", st1.GetProperty("differenceByLocation").GetString());
        Assert.Equal("Steel", st1.GetProperty("materialName").GetString());
        Assert.Equal("kg", st1.GetProperty("unit").GetString());
        Assert.Equal("Alice", st1.GetProperty("employee").GetString());
        Assert.Equal("Recount", st1.GetProperty("reason").GetString());

        var totals = r.Json.GetProperty("totals");
        Assert.Equal(2, totals.GetArrayLength());
        var pending = totals.EnumerateArray().Single(t => t.GetProperty("status").GetString() == "Pending");
        Assert.Equal(1, pending.GetProperty("stockTakeCount").GetInt32());
        Assert.Equal(-100, pending.GetProperty("totalDifference").GetDouble());
    }

    [PostgresFact]
    public async Task SearchStockTakes_filters_and_applies_them_to_the_totals()
    {
        Assert.Equal(new[] { "ST2" }, (await Get("SearchStockTakes?status=Pending")).Column("stockTakeId"));
        Assert.Equal(new[] { "ST1" }, (await Get("SearchStockTakes?lotNumber=l1")).Column("stockTakeId"));
        Assert.Equal(new[] { "ST2" }, (await Get("SearchStockTakes?type=random")).Column("stockTakeId"));
        Assert.Equal(new[] { "ST1" }, (await Get("SearchStockTakes?reason=Recount&warehouseId=WH1")).Column("stockTakeId"));
        Assert.Equal(new[] { "ST2" }, (await Get("SearchStockTakes?from=2026-12-01")).Column("stockTakeId"));
        Assert.Equal(new[] { "ST1" }, (await Get("SearchStockTakes?to=2026-11-28")).Column("stockTakeId"));

        var filtered = await Get("SearchStockTakes?status=Done");
        Assert.Equal(1, filtered.Json.GetProperty("totals").GetArrayLength());
    }

    [PostgresFact]
    public async Task LocationHistory_returns_newest_events_first_with_totals_by_movement()
    {
        var r = await Get("LocationHistory?locationId=a.1.1");
        Assert.Equal("A.1.1", r.Json.GetProperty("locationId").GetString());

        var events = r.Json.GetProperty("events");
        Assert.Equal(3, events.GetArrayLength());
        Assert.Equal(20, events[0].GetProperty("quantity").GetDouble());
        Assert.Equal("Outbound", events[0].GetProperty("movement").GetString());
        Assert.Equal("kg", events[0].GetProperty("unit").GetString());

        var outbound = r.Json.GetProperty("totals").EnumerateArray().Single(t => t.GetProperty("movement").GetString() == "Outbound");
        Assert.Equal(2, outbound.GetProperty("eventCount").GetInt32());
        Assert.Equal(30, outbound.GetProperty("totalQuantity").GetDouble());

        var ranged = await Get("LocationHistory?locationId=A.1.1&from=2026-11-12&to=2026-11-12");
        Assert.Equal(1, ranged.Json.GetProperty("events").GetArrayLength());
    }
}

[Collection("api")]
public class ReliabilityTests
{
    private readonly ApiFixture _api;
    public ReliabilityTests(ApiFixture api) => _api = api;

    private static ReportDb NewDb(int timeoutMs)
    {
        var options = new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<WMS.Practice.Infrastructure.WMSDbContext>()
            .UseNpgsql(TestEnvironment.ConnectionString).Options;
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["InventoryReport:StatementTimeoutMs"] = timeoutMs.ToString() })
            .Build();
        return new ReportDb(new WMS.Practice.Infrastructure.WMSDbContext(options, null!), config);
    }

    private class One { public int Value { get; set; } }

    [PostgresFact]
    public async Task A_statement_timeout_is_an_error_and_never_empty_data()
    {
        var db = NewDb(200);
        await Assert.ThrowsAsync<ReportTimeoutException>(() =>
            db.RunAsync(s => s.QueryAsync<One>("SELECT 1 AS value FROM pg_sleep(3)", null, default), default));
    }

    [PostgresFact]
    public async Task The_report_transaction_is_read_only()
    {
        var db = NewDb(5000);
        var ex = await Assert.ThrowsAsync<PostgresException>(() =>
            db.RunAsync(s => s.QueryAsync<One>(
                "WITH x AS (INSERT INTO \"Warehouses\" (\"WarehouseId\",\"WarehouseName\") VALUES ('WX','x') RETURNING 1) SELECT 1 AS value FROM x", null, default), default));
        Assert.Equal(PostgresErrorCodes.ReadOnlySqlTransaction, ex.SqlState);
    }

    [PostgresFact]
    public async Task The_endpoint_answers_408_when_the_service_times_out()
    {
        using var factory = _api.WithWebHostBuilder(b => b.ConfigureServices(services =>
        {
            services.RemoveAll<IInventoryReportService>();
            services.AddScoped<IInventoryReportService, TimingOutService>();
        }));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _api.TokenFor("Manager"));

        var response = await client.GetAsync("WarehouseAPI/InventoryReport/StockSummary");
        Assert.Equal(HttpStatusCode.RequestTimeout, response.StatusCode);
        Assert.Contains("took longer", await response.Content.ReadAsStringAsync());
    }

    private class TimingOutService : IInventoryReportService
    {
        private static T Boom<T>() => throw new ReportTimeoutException(5000);
        public Task<ReportPageDTO<OrderRowDTO>> SearchOrdersAsync(OrderFilter filter, int? limit, CancellationToken ct) => Boom<Task<ReportPageDTO<OrderRowDTO>>>();
        public Task<OrderStatisticsDTO> OrderStatisticsAsync(OrderFilter filter, string? groupBy, CancellationToken ct) => Boom<Task<OrderStatisticsDTO>>();
        public Task<WarehouseSummaryDTO> WarehouseSummaryAsync(string? warehouseId, CancellationToken ct) => Boom<Task<WarehouseSummaryDTO>>();
        public Task<ReportPageDTO<LocationRowDTO>> SearchLocationsAsync(SearchLocationsFilter filter, CancellationToken ct) => Boom<Task<ReportPageDTO<LocationRowDTO>>>();
        public Task<ReportPageDTO<StockRowDTO>> StockSummaryAsync(StockSummaryFilter filter, CancellationToken ct) => Boom<Task<ReportPageDTO<StockRowDTO>>>();
        public Task<ReportPageDTO<LotRowDTO>> FindLotsAsync(FindLotsFilter filter, CancellationToken ct) => Boom<Task<ReportPageDTO<LotRowDTO>>>();
        public Task<MovementReportDTO> MovementReportAsync(MovementReportFilter filter, CancellationToken ct) => Boom<Task<MovementReportDTO>>();
        public Task<StockTakeReportDTO> SearchStockTakesAsync(StockTakeFilter filter, CancellationToken ct) => Boom<Task<StockTakeReportDTO>>();
        public Task<LocationHistoryDTO> LocationHistoryAsync(string? locationId, DateOnly? from, DateOnly? to, int? limit, CancellationToken ct) => Boom<Task<LocationHistoryDTO>>();
    }
}
