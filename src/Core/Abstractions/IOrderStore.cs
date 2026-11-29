using Core.Domain;

namespace Core.Abstractions;

// Контракт сховища замовлень. Синхронний, як і раніше: API працює з ним через DI.
public interface IOrderStore
{
    IReadOnlyList<Order> List();
    Order? GetById(string id);
    void Add(Order order);
    void Update(Order order);
    bool Remove(string id);
    IReadOnlyList<Order> Where(Func<Order, bool> predicate);
}
