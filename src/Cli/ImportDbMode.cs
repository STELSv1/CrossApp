using Core;
using Core.Domain;
using Core.Import;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cli;

// Лабораторна 11, додаткове завдання 3: імпорт JSON-файлу замовлень прямо в базу даних.
// Використання: --import-db <файл.json> [--db=<шлях до app.db>]
internal static class ImportDbMode
{
    public static async Task<int> RunAsync(string[] args)
    {
        string? file = args.FirstOrDefault(a => a.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
        if (file is null || !File.Exists(file))
        {
            Console.WriteLine("Вкажіть існуючий JSON-файл: --import-db <файл.json>");
            return 1;
        }

        string? dbArg = args.FirstOrDefault(a => a.StartsWith("--db=", StringComparison.OrdinalIgnoreCase));
        string dbPath = dbArg is null
            ? Path.GetFullPath(Path.Combine("src", "Api", "data", "app.db"))
            : Path.GetFullPath(dbArg["--db=".Length..]);

        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={dbPath}").Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();   // схема відповідає останній міграції

        IReadOnlyList<Order> orders;
        try
        {
            orders = await new JsonOrderImporter().LoadAsync(file);
        }
        catch (DomainException ex)
        {
            Console.WriteLine($"Дані відхилено: {ex.Message}");
            return 1;
        }

        var store = new EfOrderStore(db);
        int added = 0;
        int skipped = 0;
        foreach (Order order in orders)
        {
            if (store.GetById(order.Id) is null)
            {
                store.Add(order);
                added++;
            }
            else
            {
                skipped++;
            }
        }

        Console.WriteLine($"Імпорт у БД: додано {added}, пропущено (уже є) {skipped}.");
        Console.WriteLine($"База: {dbPath}");
        return 0;
    }
}
