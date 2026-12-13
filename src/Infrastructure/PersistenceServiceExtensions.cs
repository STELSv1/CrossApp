using Core.Abstractions;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

// Єдине місце, де Infrastructure повідомляє DI про SQLite і реалізації сховищ.
// Api викликає AddAppDb і не знає про SQLite.
public static class PersistenceServiceExtensions
{
    public static IServiceCollection AddAppDb(this IServiceCollection services, string? connectionString, string contentRoot)
    {
        var csb = new SqliteConnectionStringBuilder(connectionString ?? "Data Source=data/app.db");

        // Відносний шлях — від каталогу застосунку, а не від поточного каталогу терміналу.
        if (!Path.IsPathRooted(csb.DataSource))
        {
            string full = Path.Combine(contentRoot, csb.DataSource);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            csb.DataSource = full;
        }

        services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
        services.AddScoped<IOrderStore, EfOrderStore>();
        services.AddScoped<IOrderStoreAsync, EfOrderStoreAsync>();
        return services;
    }
}
