using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Account.API.Models;

public class Transaction
{
    [Key]
    public Guid TransactionId { get; set; } = Guid.NewGuid();

    [Required]
    public Guid AccountId { get; set; }

    [ForeignKey(nameof(AccountId))]
    public Account Account { get; set; } = null!;

    [Required, MaxLength(40)]
    public string ReferenceNumber { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    public string TransactionType { get; set; } = string.Empty; // Credit or Debit

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal BalanceAfter { get; set; }

    [Required, MaxLength(250)]
    public string Description { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Category { get; set; } = string.Empty; // Salary, Transfer, BillPayment, Shopping, ATM

    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

    [Required, MaxLength(20)]
    public string Status { get; set; } = "Completed"; // Completed, Pending, Failed
}
