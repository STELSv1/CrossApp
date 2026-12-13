using Core.Domain;

namespace Core.Abstractions;

// Асинхронний контракт сховища для API (лабораторна 11, додаткове завдання 5).
// Синхронний IOrderStore залишається для Cli і тестів, поки не відбудеться повний перехід.
public interface IOrderStoreAsync
{
    Task<IReadOnlyList<Order>> ListAsync(CancellationToken ct = default);
    Task<Order?> GetByIdAsync(string id, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
    Task UpdateAsync(Order order, CancellationToken ct = default);
    Task<bool> RemoveAsync(string id, CancellationToken ct = default);
}
