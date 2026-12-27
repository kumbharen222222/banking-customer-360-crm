using Account.API.Data;
using Account.API.DTOs;
using Account.API.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Account.API.Services;

public class AccountService : IAccountService
{
    private readonly AccountDbContext _context;
    private readonly ICustomerApiClient _customerApiClient;

    public AccountService(AccountDbContext context, ICustomerApiClient customerApiClient)
    {
        _context = context;
        _customerApiClient = customerApiClient;
    }

    public async Task<AccountDto> CreateAccountAsync(
        CreateAccountDto dto,
        string authorizationHeader,
        CancellationToken cancellationToken)
    {
        await _customerApiClient.VerifyActiveCustomerAsync(dto.CustomerId, authorizationHeader, cancellationToken);
        var accountNumber = await GenerateUniqueAccountNumberAsync();

        var account = new Models.Account
        {
            AccountId = Guid.NewGuid(),
            CustomerId = dto.CustomerId,
            AccountNumber = accountNumber,
            AccountType = dto.AccountType,
            BranchName = dto.BranchName,
            IFSCCode = dto.IFSCCode,
            Balance = dto.InitialBalance,
            Currency = string.IsNullOrWhiteSpace(dto.Currency) ? "INR" : dto.Currency.ToUpper(),
            Status = "Active",
            OpenedDate = DateTime.UtcNow
        };

        _context.Accounts.Add(account);

        if (dto.InitialBalance > 0)
        {
            _context.Transactions.Add(new Models.Transaction
            {
                TransactionId = Guid.NewGuid(),
                AccountId = account.AccountId,
                ReferenceNumber = $"TXN{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}",
                TransactionType = "Credit",
                Amount = dto.InitialBalance,
                BalanceAfter = dto.InitialBalance,
                Description = "Opening Balance Deposit",
                Category = "Transfer",
                TransactionDate = DateTime.UtcNow,
                Status = "Completed"
            });
        }

        await _context.SaveChangesAsync();
        return MapToDto(account);
    }

    public async Task<AccountDto?> GetAccountByIdAsync(Guid accountId)
    {
        var account = await _context.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AccountId == accountId);

        return account is null ? null : MapToDto(account);
    }

    public async Task<List<AccountDto>> GetAccountsByCustomerIdAsync(Guid customerId)
    {
        var accounts = await _context.Accounts
            .AsNoTracking()
            .Where(a => a.CustomerId == customerId)
            .OrderByDescending(a => a.OpenedDate)
            .ToListAsync();

        return accounts.Select(MapToDto).ToList();
    }

    public async Task<AccountSummaryDto> GetCustomerAccountSummaryAsync(Guid customerId)
    {
        var accounts = await _context.Accounts
            .AsNoTracking()
            .Where(a => a.CustomerId == customerId)
            .ToListAsync();

        var accountIds = accounts.Select(a => a.AccountId).ToList();
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var monthlyTransactions = await _context.Transactions
            .AsNoTracking()
            .Where(t => accountIds.Contains(t.AccountId) && t.TransactionDate >= startOfMonth)
            .ToListAsync();

        var recentTransactions = await _context.Transactions
            .AsNoTracking()
            .Include(t => t.Account)
            .Where(t => accountIds.Contains(t.AccountId))
            .OrderByDescending(t => t.TransactionDate)
            .Take(5)
            .ToListAsync();

        return new AccountSummaryDto
        {
            CustomerId = customerId,
            TotalBalance = accounts.Sum(a => a.Balance),
            TotalAccounts = accounts.Count,
            ActiveAccounts = accounts.Count(a => a.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)),
            MonthlyCredits = monthlyTransactions
                .Where(t => t.TransactionType.Equals("Credit", StringComparison.OrdinalIgnoreCase))
                .Sum(t => t.Amount),
            MonthlyDebits = monthlyTransactions
                .Where(t => t.TransactionType.Equals("Debit", StringComparison.OrdinalIgnoreCase))
                .Sum(t => t.Amount),
            Accounts = accounts.Select(MapToDto).ToList(),
            RecentTransactions = recentTransactions.Select(t => new TransactionDto
            {
                TransactionId = t.TransactionId,
                AccountId = t.AccountId,
                MaskedAccountNumber = MaskAccountNumber(t.Account.AccountNumber),
                ReferenceNumber = t.ReferenceNumber,
                TransactionType = t.TransactionType,
                Amount = t.Amount,
                BalanceAfter = t.BalanceAfter,
                Description = t.Description,
                Category = t.Category,
                TransactionDate = t.TransactionDate,
                Status = t.Status
            }).ToList()
        };
    }

    private async Task<string> GenerateUniqueAccountNumberAsync()
    {
        string number;
        do
        {
            number = $"ACC{Random.Shared.Next(10000000, 99999999)}";
        }
        while (await _context.Accounts.AnyAsync(a => a.AccountNumber == number));

        return number;
    }

    private static AccountDto MapToDto(Models.Account a) => new()
    {
        AccountId = a.AccountId,
        CustomerId = a.CustomerId,
        AccountNumber = a.AccountNumber,
        MaskedAccountNumber = MaskAccountNumber(a.AccountNumber),
        AccountType = a.AccountType,
        BranchName = a.BranchName,
        IFSCCode = a.IFSCCode,
        Balance = a.Balance,
        Currency = a.Currency,
        Status = a.Status,
        OpenedDate = a.OpenedDate
    };

    public static string MaskAccountNumber(string accountNumber)
    {
        if (string.IsNullOrWhiteSpace(accountNumber) || accountNumber.Length <= 4)
            return accountNumber;

        return new string('*', accountNumber.Length - 4) + accountNumber[^4..];
    }
}
