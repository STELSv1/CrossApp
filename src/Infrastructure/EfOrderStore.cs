using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// Синхронна реалізація IOrderStore на EF Core (для Cli, тестів і стартового сіду).
public sealed class EfOrderStore(AppDbContext db) : IOrderStore
{
    public IReadOnlyList<Order> List() =>
        db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .OrderBy(o => o.Id)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();

    public Order? GetById(string id)
    {
        OrderRow? row = db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .SingleOrDefault(o => o.Id == id);
        return row is null ? null : ToDomain(row);
    }

    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (db.Orders.Any(o => o.Id == order.Id))
            throw new DomainException($"Замовлення з id={order.Id} уже існує.");

        db.Orders.Add(ToRow(order));
        db.SaveChanges();
    }

    public void Update(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        OrderRow row = db.Orders.Include(o => o.Lines).SingleOrDefault(o => o.Id == order.Id)
            ?? throw new DomainException($"Немає замовлення з id={order.Id} для оновлення.");

        OrderRow fresh = ToRow(order);
        row.CustomerId = fresh.CustomerId;
        row.Status = fresh.Status;
        db.OrderLines.RemoveRange(row.Lines);
        row.Lines = fresh.Lines;
        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        OrderRow? row = db.Orders.SingleOrDefault(o => o.Id == id);
        if (row is null)
            return false;

        db.Orders.Remove(row);
        db.SaveChanges();
        return true;
    }

    public IReadOnlyList<Order> Where(Func<Order, bool> predicate) =>
        List().Where(predicate).ToList();

    internal static Order ToDomain(OrderRow row)
    {
        var dto = new OrderDto(
            row.Id,
            row.CustomerId,
            row.Status,
            row.Lines.OrderBy(l => l.Id)
                .Select(l => new OrderLineDto(l.ProductId, l.Name, l.Price, l.Quantity))
                .ToList());
        return Order.FromDto(dto);
    }

    internal static OrderRow ToRow(Order order)
    {
        OrderDto dto = order.ToDto();
        return new OrderRow
        {
            Id = dto.Id,
            CustomerId = dto.CustomerId,
            Status = dto.Status,
            CreatedAtUtc = DateTime.UtcNow,
            Lines = dto.Lines.Select(l => new OrderLineRow
            {
                ProductId = l.ProductId,
                Name = l.Name,
                Price = l.Price,
                Quantity = l.Quantity
            }).ToList()
        };
    }
}
