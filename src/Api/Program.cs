using System.Text.Json;
using Api.Endpoints;
using Api.Errors;
using Core;
using Core.Domain;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Єдиний стиль імен JSON (camelCase) для всіх відповідей API.
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);

// Єдиний формат помилок: ProblemDetails (RFC 9457) для 400, 404, 409 і 500.
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// CORS: лише для браузерних клієнтів з іншим origin (Blazor WebAssembly).
string webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";
builder.Services.AddCors(o => o.AddPolicy("web", p => p.WithOrigins(webOrigin)
    .AllowAnyHeader().AllowAnyMethod()));

// Сховище і БД реєструє Infrastructure; Api лише викликає реєстрацію.
builder.Services.AddAppDb(builder.Configuration.GetConnectionString("AppDb"), builder.Environment.ContentRootPath);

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
app.UseCors("web");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar/v1
}

app.MapOrders();

app.Run();

// Потрібно для WebApplicationFactory у тестах.
public partial class Program { }
