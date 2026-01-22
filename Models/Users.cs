using System.ComponentModel.DataAnnotations;

namespace ExpenseTrackers.Models
{
    public class Users
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Full Name is required")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [StringLength(256)]
        public string Password { get; set; } = string.Empty;

        // Navigation Property
        public ICollection<Transactions>? Transactions { get; set; }
    }
}