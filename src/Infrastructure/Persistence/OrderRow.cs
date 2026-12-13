namespace Infrastructure.Persistence;

// Модель зберігання замовлення (не доменна сутність): публічні сетери і навігація потрібні ORM.
public sealed class OrderRow
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public string Status { get; set; } = "Draft";

    // Додано другою міграцією (AddCreatedAtUtc). Nullable: існуючі рядки отримають NULL.
    public DateTime? CreatedAtUtc { get; set; }

    public List<OrderLineRow> Lines { get; set; } = [];
}

// Рядок замовлення: зв'язок 1:N з OrderRow.
public sealed class OrderLineRow
{
    public int Id { get; set; }
    public string OrderId { get; set; } = "";
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public OrderRow Order { get; set; } = null!;
}
