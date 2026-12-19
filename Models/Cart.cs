using System.ComponentModel.DataAnnotations;

namespace TechZone.Models
{
    public class Cart
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public AppUser? User { get; set; }

        public ICollection<CartItem> CartItems { get; set; }
            = new List<CartItem>();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
    }
}