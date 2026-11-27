using BankManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BankManagementSystem;

public class BankDbContext : DbContext
{
    public BankDbContext(DbContextOptions<BankDbContext> options)
        : base(options) { }

    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Manager> Managers => Set<Manager>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();
    public DbSet<BankTransaction> Transactions => Set<BankTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.HasKey(x => x.Code);
            entity.Property(x => x.Code).HasMaxLength(10);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(250).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();

            entity.HasMany(x => x.Accounts)
                .WithOne(x => x.Branch)
                .HasForeignKey(x => x.BranchCode)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasData(
                new Branch
                {
                    Code = "CAI01",
                    Name = "Cairo Main",
                    Address = "Downtown Cairo",
                    PhoneNumber = "0223456789"
                },
                new Branch
                {
                    Code = "GIZ01",
                    Name = "Giza Branch",
                    Address = "Dokki, Giza",
                    PhoneNumber = "0234567890"
                });
        });

        modelBuilder.Entity<Manager>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
            entity.Property(x => x.BranchCode).HasMaxLength(10).IsRequired();

            entity.HasIndex(x => x.BranchCode).IsUnique();

            entity.HasOne(x => x.Branch)
                .WithOne(x => x.Manager)
                .HasForeignKey<Manager>(x => x.BranchCode)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasData(
                new Manager
                {
                    Id = 1,
                    FullName = "Ahmed Hassan",
                    Email = "ahmed.hassan@nationalbank.local",
                    PhoneNumber = "01000000001",
                    HireDate = new DateOnly(2018, 3, 1),
                    BranchCode = "CAI01"
                },
                new Manager
                {
                    Id = 2,
                    FullName = "Mona Ali",
                    Email = "mona.ali@nationalbank.local",
                    PhoneNumber = "01000000002",
                    HireDate = new DateOnly(2020, 6, 15),
                    BranchCode = "GIZ01"
                });
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.NationalId)
                .HasMaxLength(30)
                .IsRequired();

            entity.HasIndex(x => x.NationalId).IsUnique();

            entity.Property(x => x.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Email)
                .HasMaxLength(254)
                .IsRequired();

            entity.HasIndex(x => x.Email).IsUnique();

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.Address)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.CustomerType)
                .HasConversion<string>()
                .HasMaxLength(20);
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(x => x.AccountNumber);
            entity.Property(x => x.AccountNumber).HasMaxLength(34);
            entity.Property(x => x.CurrentBalance).HasPrecision(18, 2);

            entity.Property(x => x.AccountType)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.BranchCode)
                .HasMaxLength(10)
                .IsRequired();

            entity.HasMany(x => x.Transactions)
                .WithOne(x => x.Account)
                .HasForeignKey(x => x.AccountNumber)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerAccount>(entity =>
        {
            entity.HasKey(x => new { x.CustomerId, x.AccountNumber });

            entity.Property(x => x.AccountNumber).HasMaxLength(34);

            entity.Property(x => x.OwnershipType)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.AccountStatus)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasOne(x => x.Customer)
                .WithMany(x => x.CustomerAccounts)
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Account)
                .WithMany(x => x.CustomerAccounts)
                .HasForeignKey(x => x.AccountNumber)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BankTransaction>(entity =>
        {
            entity.HasKey(x => x.TransactionNumber);
            entity.Property(x => x.Amount).HasPrecision(18, 2);

            entity.Property(x => x.TransactionType)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.Note).HasMaxLength(500);
        });
    }
}