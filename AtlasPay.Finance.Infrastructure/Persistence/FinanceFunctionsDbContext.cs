using Microsoft.EntityFrameworkCore;

namespace AtlasPay.Finance.Infrastructure.Persistence;

// Keep SQL functions in a separate migration sequence, independent of schema timestamps.
public sealed class FinanceFunctionsDbContext(
    DbContextOptions<FinanceFunctionsDbContext> options) : DbContext(options);
