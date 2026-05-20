using System.ComponentModel.DataAnnotations;

namespace Cartify.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        public string CustomerName { get; set; }

        [Required]
        public string Address { get; set; }

        [Required]
        public string PhoneNumber { get; set; }

        public string? UserEmail { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        public decimal TotalAmount { get; set; }

        public List<OrderItem>? OrderItems { get; set; }

        public string Status { get; set; } = "Pending";
    }
}