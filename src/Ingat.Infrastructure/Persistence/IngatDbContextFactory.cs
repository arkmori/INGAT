using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ingat.Infrastructure.Persistence;

public sealed class IngatDbContextFactory : IDesignTimeDbContextFactory<IngatDbContext>
{
    public IngatDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<IngatDbContext>()
            .UseSqlite(SqliteDatabasePath.GetConnectionString())
            .Options;

        return new IngatDbContext(options);
    }
}