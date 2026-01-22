using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExpenseTrackers.Models
{
    public class Transactions
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public DateTime Date { get; set; } = DateTime.Now;

        [StringLength(500)]
        public string? ImagePath { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal GrandTotal { get; set; } = 0;

        // Navigation Properties
        [ForeignKey("UserId")]
        public Users? User { get; set; }

        public ICollection<TransactionDetails>? TransactionDetails { get; set; }
    }
}