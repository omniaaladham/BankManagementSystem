using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BankManagementSystem;

public class BankDbContextFactory
    : IDesignTimeDbContextFactory<BankDbContext>
{
    public BankDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder =
            new DbContextOptionsBuilder<BankDbContext>();

        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\MSSQLLocalDB;" +
            "Database=NationalBankDb;" +
            "Trusted_Connection=True;" +
            "TrustServerCertificate=True;");

        return new BankDbContext(optionsBuilder.Options);
    }
}