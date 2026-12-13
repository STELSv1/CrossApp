using Core;
using Core.Domain;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

// Тести EfOrderStore на SQLite у пам'яті. З'єднання тримаємо відкритим: інакше база зникає між операціями.
// Кожен тест отримує нову базу (xUnit створює новий екземпляр класу для кожного тесту).
public sealed class EfOrderStoreTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;
    private readonly AppDbContext _db;

    public EfOrderStoreTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _db = new AppDbContext(_options);
        _db.Database.EnsureCreated();   // схема з моделі; міграції для тестів не потрібні
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static Order SampleOrder(string id)
    {
        Order order = Order.Create(id, "CU-1");
        order.AddLine("P-1", "Товар", 10m, 2);
        order.AddLine("P-2", "Інший", 5m, 1);
        return order;
    }

    [Fact] // шапка і рядки зберігаються; нове з'єднання бачить ті самі дані і суму
    public void Add_ThenReadFromNewContext_KeepsLinesAndTotal() //додаткове 5
    {
        new EfOrderStore(_db).Add(SampleOrder("ORD-T1"));

        using var fresh = new AppDbContext(_options);
        Order? loaded = new EfOrderStore(fresh).GetById("ORD-T1");

        Assert.NotNull(loaded);
        Assert.Equal(2, loaded!.Lines.Count);
        Assert.Equal(25m, loaded.Total);
    }

    [Fact] // дублікат id дає доменний виняток, а не технічний UNIQUE-збій
    public void Add_DuplicateId_ThrowsDomainException()
    {
        var store = new EfOrderStore(_db);
        store.Add(SampleOrder("ORD-DUP"));

        Assert.Throws<DomainException>(() => store.Add(SampleOrder("ORD-DUP")));
    }

    [Fact] // статус Confirmed зберігається і відновлюється через Order.FromDto
    public void ConfirmedStatus_RoundTrips()
    {
        Order order = SampleOrder("ORD-CONF");
        order.Confirm();
        new EfOrderStore(_db).Add(order);

        Order? loaded = new EfOrderStore(_db).GetById("ORD-CONF");

        Assert.Equal(OrderStatus.Confirmed, loaded!.Status);
    }

    [Fact] // Update замінює рядки: старі видаляються, у БД лишаються лише нові
    public void Update_ReplacesLines()
    {
        var store = new EfOrderStore(_db);
        store.Add(SampleOrder("ORD-UPD"));

        var replacement = Order.Create("ORD-UPD", "CU-9");
        replacement.AddLine("P-9", "Нова", 100m, 1);
        store.Update(replacement);

        using var fresh = new AppDbContext(_options);
        Order? loaded = new EfOrderStore(fresh).GetById("ORD-UPD");

        Assert.Equal("CU-9", loaded!.CustomerId);
        Assert.Single(loaded.Lines);
        Assert.Equal(1, fresh.OrderLines.Count());
    }

    [Fact] // Remove видаляє замовлення і його рядки каскадно
    public void Remove_DeletesOrderAndItsLines()
    {
        var store = new EfOrderStore(_db);
        store.Add(SampleOrder("ORD-DEL"));

        Assert.True(store.Remove("ORD-DEL"));
        Assert.Null(store.GetById("ORD-DEL"));
        Assert.Equal(0, _db.OrderLines.Count());
    }

    [Fact] // Where фільтрує за C#-предикатом (у пам'яті)
    public void Where_FiltersByPredicate()
    {
        var store = new EfOrderStore(_db);
        store.Add(SampleOrder("ORD-A"));                       // сума 25
        Order small = Order.Create("ORD-B", "CU-2");
        small.AddLine("P-1", "Товар", 1m, 1);                  // сума 1
        store.Add(small);

        IReadOnlyList<Order> big = store.Where(o => o.Total > 20m);

        Assert.Single(big);
        Assert.Equal("ORD-A", big[0].Id);
    }
}
