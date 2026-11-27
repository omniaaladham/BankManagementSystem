using System.Globalization;
using System.Net.Mail;
using BankManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BankManagementSystem;

internal class Program
{
    private static BankDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<BankDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\MSSQLLocalDB;" +
                "Database=NationalBankDb;" +
                "Trusted_Connection=True;" +
                "TrustServerCertificate=True;")
            .Options;

        return new BankDbContext(options);
    }

    private static async Task Main()
    {
        try
        {
            await using var db = CreateDb();
            await db.Database.MigrateAsync();
            Console.WriteLine("Database is ready.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Could not connect to SQL Server or apply migrations.");
            Console.WriteLine(ex.GetBaseException().Message);
            Console.WriteLine("Check SQL Server and create the migration first.");
            return;
        }

        while (true)
        {
            Console.Clear();

            Console.WriteLine("=== National Bank Management System ===");
            Console.WriteLine("1) Add a new Customer");
            Console.WriteLine("2) Open a new Account for a Customer");
            Console.WriteLine("3) Update Account Status");
            Console.WriteLine("4) Remove an Account from a Customer");
            Console.WriteLine("5) List all Customers (with accounts)");
            Console.WriteLine("0) Exit");
            Console.Write("Choose an option: ");

            string? choice = Console.ReadLine()?.Trim();

            if (choice == "0")
                break;

            try
            {
                switch (choice)
                {
                    case "1":
                        await AddCustomer();
                        break;

                    case "2":
                        await OpenAccount();
                        break;

                    case "3":
                        await ToggleAccountStatus();
                        break;

                    case "4":
                        await RemoveAccountFromCustomer();
                        break;

                    case "5":
                        await ListCustomers();
                        break;

                    default:
                        Console.WriteLine("Please enter a number from 0 to 5.");
                        break;
                }
            }
            catch (DbUpdateException ex)
            {
                Console.WriteLine(
                    "Could not save the change. Check that the values are valid and unique.");
                Console.WriteLine(ex.GetBaseException().Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Operation failed: {ex.GetBaseException().Message}");
            }

            Console.WriteLine();
            Console.WriteLine("Press any key to return to the menu...");
            Console.ReadKey(true);
        }

        Console.WriteLine("Goodbye.");
    }

    private static async Task AddCustomer()
    {
        await using var db = CreateDb();

        var customer = new Customer
        {
            FullName = ReadRequired("Full name: ", 150),
            NationalId = ReadRequired("National ID: ", 30),
            DateOfBirth = ReadDate("Date of birth (yyyy-MM-dd): "),
            Email = ReadEmail(),
            PhoneNumber = ReadRequired("Phone number: ", 20),
            Address = ReadRequired("Address: ", 250),
            CustomerType = ReadEnum<CustomerType>(
                "Customer type (Individual / Business): ")
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        Console.WriteLine($"Customer added. Customer ID: {customer.Id}");
    }

    private static async Task OpenAccount()
    {
        await using var db = CreateDb();

        string accountNumber = ReadRequired("Account number: ", 34);
        AccountType accountType =
            ReadEnum<AccountType>("Account type (Savings / Current): ");
        string branchCode = ReadRequired("Branch code: ", 10);
        int customerId = ReadPositiveInt("Customer ID: ");
        OwnershipType role =
            ReadEnum<OwnershipType>("Ownership role (Primary / CoHolder): ");

        bool branchExists =
            await db.Branches.AnyAsync(x => x.Code == branchCode);

        if (!branchExists)
        {
            Console.WriteLine("That branch does not exist.");
            return;
        }

        bool customerExists =
            await db.Customers.AnyAsync(x => x.Id == customerId);

        if (!customerExists)
        {
            Console.WriteLine("That customer does not exist.");
            return;
        }

        bool accountExists = await db.Accounts
            .AnyAsync(x => x.AccountNumber == accountNumber);

        if (accountExists)
        {
            Console.WriteLine("That account number is already in use.");
            return;
        }

        var account = new Account
        {
            AccountNumber = accountNumber,
            AccountType = accountType,
            BranchCode = branchCode,
            CurrentBalance = 0,
            OpenDate = DateOnly.FromDateTime(DateTime.Today)
        };

        var customerAccount = new CustomerAccount
        {
            AccountNumber = accountNumber,
            CustomerId = customerId,
            OwnershipType = role,
            OwnershipStartDate = DateOnly.FromDateTime(DateTime.Today),
            AccountStatus = AccountStatus.Active
        };

        db.Accounts.Add(account);
        db.CustomerAccounts.Add(customerAccount);

        await db.SaveChangesAsync();

        Console.WriteLine("Account opened and linked to the customer.");
    }

    private static async Task ToggleAccountStatus()
    {
        await using var db = CreateDb();

        string accountNumber = ReadRequired("Account number: ", 34);
        int customerId = ReadPositiveInt("Customer ID: ");

        var link = await db.CustomerAccounts
            .SingleOrDefaultAsync(x =>
                x.AccountNumber == accountNumber &&
                x.CustomerId == customerId);

        if (link == null)
        {
            Console.WriteLine("No matching customer-account relationship was found.");
            return;
        }

        link.AccountStatus =
            link.AccountStatus == AccountStatus.Active
                ? AccountStatus.Inactive
                : AccountStatus.Active;

        await db.SaveChangesAsync();

        Console.WriteLine($"Account status changed to {link.AccountStatus}.");
    }

    private static async Task RemoveAccountFromCustomer()
    {
        await using var db = CreateDb();

        string accountNumber = ReadRequired("Account number: ", 34);
        int customerId = ReadPositiveInt("Customer ID: ");

        var link = await db.CustomerAccounts
            .SingleOrDefaultAsync(x =>
                x.AccountNumber == accountNumber &&
                x.CustomerId == customerId);

        if (link == null)
        {
            Console.WriteLine("No matching customer-account relationship was found.");
            return;
        }

        db.CustomerAccounts.Remove(link);
        await db.SaveChangesAsync();

        Console.WriteLine("Customer removed from the account. Account is kept.");
    }

    private static async Task ListCustomers()
    {
        await using var db = CreateDb();

        var customers = await db.Customers
            .AsNoTracking()
            .Include(x => x.CustomerAccounts)
            .ThenInclude(x => x.Account)
            .OrderBy(x => x.FullName)
            .ToListAsync();

        if (customers.Count == 0)
        {
            Console.WriteLine("No customers found.");
            return;
        }

        foreach (var customer in customers)
        {
            Console.WriteLine();
            Console.WriteLine(
                $"{customer.FullName} | ID: {customer.Id} | " +
                $"National ID: {customer.NationalId} | " +
                $"Type: {customer.CustomerType}");

            if (customer.CustomerAccounts.Count == 0)
            {
                Console.WriteLine("  Accounts: none");
                continue;
            }

            foreach (var link in customer.CustomerAccounts)
            {
                Console.WriteLine(
                    $"  Account: {link.AccountNumber} | " +
                    $"Type: {link.Account.AccountType} | " +
                    $"Balance: {link.Account.CurrentBalance:0.00} | " +
                    $"Status: {link.AccountStatus} | " +
                    $"Role: {link.OwnershipType} | " +
                    $"Branch: {link.Account.BranchCode}");
            }
        }
    }

    private static string ReadRequired(string prompt, int maxLength)
    {
        while (true)
        {
            Console.Write(prompt);
            string value = Console.ReadLine()?.Trim() ?? "";

            if (value.Length > 0 && value.Length <= maxLength)
                return value;

            Console.WriteLine(
                $"Enter a value between 1 and {maxLength} characters.");
        }
    }

    private static int ReadPositiveInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);

            if (int.TryParse(Console.ReadLine(), out int value) && value > 0)
                return value;

            Console.WriteLine("Enter a valid positive whole number.");
        }
    }

    private static DateOnly ReadDate(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);

            bool valid = DateOnly.TryParseExact(
                Console.ReadLine(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateOnly date);

            if (valid && date < DateOnly.FromDateTime(DateTime.Today))
                return date;

            Console.WriteLine("Enter a past date as yyyy-MM-dd.");
        }
    }

    private static string ReadEmail()
    {
        while (true)
        {
            string email = ReadRequired("Email: ", 254);

            try
            {
                _ = new MailAddress(email);
                return email;
            }
            catch (FormatException)
            {
                Console.WriteLine("Enter a valid email address.");
            }
        }
    }

    private static T ReadEnum<T>(string prompt) where T : struct, Enum
    {
        while (true)
        {
            Console.Write(prompt);

            string input = (Console.ReadLine() ?? "")
                .Trim()
                .Replace(" ", "");

            if (Enum.TryParse(input, true, out T value) &&
                Enum.IsDefined(value))
            {
                return value;
            }

            Console.WriteLine(
                $"Choose one of: {string.Join(" / ", Enum.GetNames<T>())}.");
        }
    }
}