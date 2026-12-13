using Api.Endpoints;
using Api.Errors;
using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// Рядок підключення з конфігурації. Відносний шлях — від каталогу застосунку, а не від поточного каталогу.
string raw = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(raw);
if (!Path.IsPathRooted(csb.DataSource))
{
    string full = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    csb.DataSource = full;
}

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<IOrderStore, EfOrderStore>();
builder.Services.AddScoped<IOrderStoreAsync, EfOrderStoreAsync>();

var app = builder.Build();

// Схема створюється міграціями. У Development застосовуємо їх і заповнюємо порожню БД демо-даними.
using (var scope = app.Services.CreateScope())
{
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (app.Environment.IsDevelopment())
    {
        db.Database.Migrate();
        if (db.Database.GetAppliedMigrations().Any() && !db.Orders.Any())
        {
            var store = new EfOrderStore(db);
            foreach (Order order in SampleData.Orders())
                store.Add(order);
        }
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar/v1
}

app.MapOrders();

app.Run();

// Потрібно для WebApplicationFactory у тестах.
public partial class Program { }
