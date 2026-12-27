using Account.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Account.API.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AccountDbContext context)
    {
        if (await context.Accounts.AnyAsync())
            return;

        // Share these exact GUIDs with Student 1 so accounts link to their seeded customers
        var customer1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var customer2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var now = DateTime.UtcNow;

        var acc1 = new Models.Account
        {
            AccountId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111"),
            CustomerId = customer1Id,
            AccountNumber = "ACC10004567",
            AccountType = "Savings",
            BranchName = "Nagpur Main",
            IFSCCode = "HCLB0000123",
            Balance = 145000.00m,
            Currency = "INR",
            Status = "Active",
            OpenedDate = now.AddMonths(-18)
        };

        var acc2 = new Models.Account
        {
            AccountId = Guid.Parse("aaaa2222-2222-2222-2222-222222222222"),
            CustomerId = customer1Id,
            AccountNumber = "ACC10004568",
            AccountType = "FixedDeposit",
            BranchName = "Nagpur Main",
            IFSCCode = "HCLB0000123",
            Balance = 100000.00m,
            Currency = "INR",
            Status = "Active",
            OpenedDate = now.AddMonths(-10)
        };

        var acc3 = new Models.Account
        {
            AccountId = Guid.Parse("bbbb1111-1111-1111-1111-111111111111"),
            CustomerId = customer2Id,
            AccountNumber = "ACC10007890",
            AccountType = "Current",
            BranchName = "Pune Central",
            IFSCCode = "HCLB0000456",
            Balance = 320500.00m,
            Currency = "INR",
            Status = "Active",
            OpenedDate = now.AddMonths(-24)
        };

        var transactions = new List<Transaction>
        {
            new()
            {
                AccountId = acc1.AccountId,
                ReferenceNumber = "TXN20261201001",
                TransactionType = "Credit",
                Amount = 45000.00m,
                BalanceAfter = 151250.00m,
                Description = "Salary Credit - December",
                Category = "Salary",
                TransactionDate = now.AddDays(-20),
                Status = "Completed"
            },
            new()
            {
                AccountId = acc1.AccountId,
                ReferenceNumber = "TXN20261205002",
                TransactionType = "Debit",
                Amount = 1250.00m,
                BalanceAfter = 150000.00m,
                Description = "UPI Payment - Electricity Bill",
                Category = "BillPayment",
                TransactionDate = now.AddDays(-12),
                Status = "Completed"
            },
            new()
            {
                AccountId = acc1.AccountId,
                ReferenceNumber = "TXN20261215003",
                TransactionType = "Debit",
                Amount = 5000.00m,
                BalanceAfter = 145000.00m,
                Description = "ATM Withdrawal - Sitabuldi",
                Category = "ATM",
                TransactionDate = now.AddDays(-4),
                Status = "Completed"
            },
            new()
            {
                AccountId = acc2.AccountId,
                ReferenceNumber = "TXN20260210001",
                TransactionType = "Credit",
                Amount = 100000.00m,
                BalanceAfter = 100000.00m,
                Description = "Fixed Deposit Opening",
                Category = "Transfer",
                TransactionDate = now.AddMonths(-10),
                Status = "Completed"
            },
            new()
            {
                AccountId = acc3.AccountId,
                ReferenceNumber = "TXN20261218001",
                TransactionType = "Credit",
                Amount = 85000.00m,
                BalanceAfter = 320500.00m,
                Description = "Client Invoice Payment #402",
                Category = "Transfer",
                TransactionDate = now.AddDays(-2),
                Status = "Completed"
            }
        };

        await context.Accounts.AddRangeAsync(acc1, acc2, acc3);
        await context.Transactions.AddRangeAsync(transactions);
        await context.SaveChangesAsync();
    }
}
