using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

// Декоратор кешу читання поверх будь-якого IOrderStore (додаткове завдання лаби 5).
public sealed class CachingOrderStore(IOrderStore inner) : IOrderStore
{
    private readonly IOrderStore _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    private readonly Dictionary<string, Order> _byId = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<Order>? _all;

    public IReadOnlyList<Order> List() => _all ??= _inner.List();

    public Order? GetById(string id)
    {
        if (_byId.TryGetValue(id, out Order? cached))
            return cached;

        Order? found = _inner.GetById(id);
        if (found is not null)
            _byId[id] = found;
        return found;
    }

    public void Add(Order order)
    {
        _inner.Add(order);
        Remember(order);
    }

    public void Update(Order order)
    {
        _inner.Update(order);
        Remember(order);
    }

    public bool Remove(string id)
    {
        bool removed = _inner.Remove(id);
        _byId.Remove(id);
        _all = null;
        return removed;
    }

    public IReadOnlyList<Order> Where(Func<Order, bool> predicate) => _inner.Where(predicate);

    private void Remember(Order order)
    {
        _byId[order.Id] = order;
        _all = null;
    }
}
