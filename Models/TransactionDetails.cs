using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExpenseTrackers.Models
{
    public class TransactionDetails
    {
        public int Id { get; set; }

        [Required]
        public int TransactionId { get; set; }

        [Required(ErrorMessage = "Item Name is required")]
        [StringLength(200)]
        public string ItemName { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Nominal { get; set; }

        [Required(ErrorMessage = "Category is required")]
        [StringLength(100)]
        public string Category { get; set; } = string.Empty;

        // Navigation Property
        [ForeignKey("TransactionId")]
        public Transactions? Transaction { get; set; }
    }
}