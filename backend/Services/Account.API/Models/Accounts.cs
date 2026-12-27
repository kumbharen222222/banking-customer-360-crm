using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Account.API.Models;

public class Account
{
    [Key]
    public Guid AccountId { get; set; } = Guid.NewGuid();

    // Logical link to Customer.API (no SQL FK across microservices)
    [Required]
    public Guid CustomerId { get; set; }

    [Required, MaxLength(20)]
    public string AccountNumber { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string AccountType { get; set; } = "Savings"; // Savings, Current, FixedDeposit

    [Required, MaxLength(100)]
    public string BranchName { get; set; } = "Nagpur Main";

    [Required, MaxLength(15)]
    public string IFSCCode { get; set; } = "HCLB0000123";

    [Column(TypeName = "decimal(18,2)")]
    public decimal Balance { get; set; }

    [Required, MaxLength(3)]
    public string Currency { get; set; } = "INR";

    [Required, MaxLength(20)]
    public string Status { get; set; } = "Active"; // Active, Dormant, Frozen, Closed

    public DateTime OpenedDate { get; set; } = DateTime.UtcNow;

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
