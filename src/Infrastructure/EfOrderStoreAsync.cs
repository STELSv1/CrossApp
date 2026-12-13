using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// Асинхронна реалізація: ToListAsync, FirstOrDefaultAsync, AnyAsync, SaveChangesAsync.
// Потік не блокується на час запиту до БД.
public sealed class EfOrderStoreAsync(AppDbContext db) : IOrderStoreAsync
{
    public async Task<IReadOnlyList<Order>> ListAsync(CancellationToken ct = default)
    {
        List<OrderRow> rows = await db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .OrderBy(o => o.Id)
            .ToListAsync(ct);
        return rows.Select(EfOrderStore.ToDomain).ToList();
    }

    public async Task<Order?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        OrderRow? row = await db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
        return row is null ? null : EfOrderStore.ToDomain(row);
    }

    public async Task AddAsync(Order order, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (await db.Orders.AnyAsync(o => o.Id == order.Id, ct))
            throw new DomainException($"Замовлення з id={order.Id} уже існує.");

        db.Orders.Add(EfOrderStore.ToRow(order));
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Order order, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(order);
        OrderRow row = await db.Orders.Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == order.Id, ct)
            ?? throw new DomainException($"Немає замовлення з id={order.Id} для оновлення.");

        OrderRow fresh = EfOrderStore.ToRow(order);
        row.CustomerId = fresh.CustomerId;
        row.Status = fresh.Status;
        db.OrderLines.RemoveRange(row.Lines);
        row.Lines = fresh.Lines;
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> RemoveAsync(string id, CancellationToken ct = default)
    {
        OrderRow? row = await db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);
        if (row is null)
            return false;

        db.Orders.Remove(row);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
