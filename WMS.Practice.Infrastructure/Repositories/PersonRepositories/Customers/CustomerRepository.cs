namespace WMS.Practice.Infrastructure.Repositories.PersonRepositories
{
    public class CustomerRepository : BaseRepository, ICustomerRepository
    {
        public CustomerRepository(WMSDbContext context) : base(context)
        {
        }

        public void Create(Customer customer)
        {
            _context.Customers.Add(customer);
        }

        public void Remove(Customer customer)
        {
            _context.Customers.Remove(customer);
        }

        public async Task<bool> ExistsAsync(string customerId)
        {
            return await _context.Customers.AnyAsync(x => x.CustomerId == customerId);
        }

        public async Task<List<Customer>> GetAllAsync()
        {
            return await _context.Customers.ToListAsync();
        }

        public async Task<List<(string CustomerId, string CustomerName)>> GetAllCustomerNameIdAsync()
        {
            var items = await _context.Customers
                                 .Select(c => new { c.CustomerId, c.CustomerName })
                                 .ToListAsync();

            return items.Select(c => (c.CustomerId, c.CustomerName)).ToList();
        }

        public async Task<List<string>> GetCustomerIdsByNameAsync(string customerName)
        {
            return await _context.Customers
                                 .Where(c => EF.Functions.ILike(c.CustomerName, LikePattern.Contains(customerName), LikePattern.Escape))
                                 .Select(c => c.CustomerId)
                                 .ToListAsync();
        }

        public async Task<Customer?> GetCustomerByIdAsync(string Id)
        {
            return await _context.Customers
                                 .FirstOrDefaultAsync(c => c.CustomerId == Id);
        }

        public void Update(Customer customer)
        {
            _context.Customers.Update(customer);
        }

        public async Task<string?> GetCustomerNameByIdAsync(string customerId)
        {
            return await _context.Customers.Where(c => c.CustomerId == customerId)
                                 .Select(c => c.CustomerName)
                                 .FirstOrDefaultAsync();
        }

        public async Task<(string CustomerId, string CustomerName)?> GetCustomerNameAndIdByIdAsync(string customerId)
        {
            var item = await _context.Customers.Where(c => c.CustomerId == customerId)
                                 .Select(c => new { c.CustomerId, c.CustomerName })
                                 .FirstOrDefaultAsync();

            return item is not null ? (item.CustomerId, item.CustomerName) : null;
        }
    }
}
