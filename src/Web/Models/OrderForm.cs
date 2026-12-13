using System.ComponentModel.DataAnnotations;

namespace Web.Models;

// Модель форми з Data Annotations. Це лише зручність для користувача: правила остаточно перевіряє Api.
public sealed class OrderForm
{
    [Required, StringLength(50)]
    public string CustomerId { get; set; } = "";

    public List<LineForm> Lines { get; set; } = [new()];

    public sealed class LineForm
    {
        [Required, StringLength(50)]
        public string ProductId { get; set; } = "";

        [Required, StringLength(200)]
        public string Name { get; set; } = "";

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(1, int.MaxValue)]
        public int Quantity { get; set; } = 1;
    }
}
