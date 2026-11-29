using Api.Endpoints;
using Api.Errors;
using Core;
using Core.Abstractions;
using Core.Storage;
using Microsoft.AspNetCore.Diagnostics;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// Сховище в DI: Singleton, потокобезпечне (lock усередині InMemoryOrderStore).
builder.Services.AddSingleton<IOrderStore>(_ => new InMemoryOrderStore(SampleData.Orders()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// OpenAPI і Scalar лише в Development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar/v1
}

app.MapOrders();

app.Run();

// Потрібно для WebApplicationFactory у тестах.
public partial class Program { }
