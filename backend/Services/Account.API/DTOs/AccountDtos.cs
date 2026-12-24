using System.ComponentModel.DataAnnotations;

namespace Account.API.DTOs;

public class AccountDto
{
    public Guid AccountId { get; set; }
    public Guid CustomerId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string MaskedAccountNumber { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string IFSCCode { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string Currency { get; set; } = "INR";
    public string Status { get; set; } = string.Empty;
    public DateTime OpenedDate { get; set; }
}

public class CreateAccountDto
{
    [Required]
    public Guid CustomerId { get; set; }

    [Required, MaxLength(30)]
    public string AccountType { get; set; } = "Savings"; // Savings, Current, FixedDeposit

    [Required, MaxLength(100)]
    public string BranchName { get; set; } = "Nagpur Main";

    [Required, MaxLength(15)]
    public string IFSCCode { get; set; } = "HCLB0000123";

    [Range(0, double.MaxValue)]
    public decimal InitialBalance { get; set; }

    [MaxLength(3)]
    public string Currency { get; set; } = "INR";
}

public class AccountSummaryDto
{
    public Guid CustomerId { get; set; }
    public decimal TotalBalance { get; set; }
    public int TotalAccounts { get; set; }
    public int ActiveAccounts { get; set; }
    public decimal MonthlyCredits { get; set; }
    public decimal MonthlyDebits { get; set; }
    public List<AccountDto> Accounts { get; set; } = new();
    public List<TransactionDto> RecentTransactions { get; set; } = new();
}
