using System.Security.Cryptography;
using Api.Contracts;
using Core;
using Core.Abstractions;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

// Маршрути /api/orders. Асинхронні обробники: сховище через DI, назовні йдуть DTO.
public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        RouteGroupBuilder group = app.MapGroup("/api/orders").WithTags("Orders");

        // Пошук, сортування і сторінки виконує сервер: ?search=&sort=id|total&desc=&page=&pageSize=
        group.MapGet("/", async Task<Results<Ok<PagedResponse<OrderDto>>, ValidationProblem>>
            (IOrderStoreAsync store, int page = 1, int pageSize = 20, string? search = null,
             string sort = "id", bool desc = false, CancellationToken ct = default) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (page < 1)
                errors[nameof(page)] = ["Сторінка має бути 1 або більше."];
            if (pageSize is < 1 or > 100)
                errors[nameof(pageSize)] = ["Розмір сторінки має бути від 1 до 100."];
            if (sort is not ("id" or "total"))
                errors[nameof(sort)] = ["Сортування: id або total."];
            if (errors.Count > 0)
                return TypedResults.ValidationProblem(errors);

            IReadOnlyList<Order> all = await store.ListAsync(ct);

            IEnumerable<Order> filtered = all;
            if (!string.IsNullOrWhiteSpace(search))
                filtered = filtered.Where(o =>
                    o.Id.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    o.CustomerId.Contains(search, StringComparison.OrdinalIgnoreCase));

            IEnumerable<Order> ordered = (sort, desc) switch
            {
                ("total", true) => filtered.OrderByDescending(o => o.Total),
                ("total", false) => filtered.OrderBy(o => o.Total),
                (_, true) => filtered.OrderByDescending(o => o.Id, StringComparer.Ordinal),
                _ => filtered.OrderBy(o => o.Id, StringComparer.Ordinal)
            };

            List<Order> matched = ordered.ToList();
            List<OrderDto> items = matched
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(ToDto)
                .ToList();

            return TypedResults.Ok(new PagedResponse<OrderDto>(items, matched.Count, page, pageSize));
        });

        group.MapGet("/{id}", async Task<Results<Ok<OrderDto>, ProblemHttpResult>>
            (string id, IOrderStoreAsync store, CancellationToken ct = default) =>
        {
            Order? found = await store.GetByIdAsync(id, ct);
            if (found is null)
                return NotFoundProblem(id);
            return TypedResults.Ok(ToDto(found));
        });

        group.MapPost("/", async Task<Results<Created<OrderDto>, ValidationProblem>>
            (SaveOrderRequest request, IOrderStoreAsync store, CancellationToken ct = default) =>
        {
            if (!request.TryValidate(out var errors))
                return TypedResults.ValidationProblem(errors);

            string id = "ORD-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
            Order order = BuildOrder(id, request);
            await store.AddAsync(order, ct);
            return TypedResults.Created($"/api/orders/{order.Id}", ToDto(order));
        })
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", async Task<Results<Ok<OrderDto>, ProblemHttpResult, ValidationProblem>>
            (string id, SaveOrderRequest request, IOrderStoreAsync store, CancellationToken ct = default) =>
        {
            if (!request.TryValidate(out var errors))
                return TypedResults.ValidationProblem(errors);

            Order? existing = await store.GetByIdAsync(id, ct);
            if (existing is null)
                return NotFoundProblem(id);

            if (existing.Status != OrderStatus.Draft)
                throw new DomainException($"Замовлення {id} має статус {existing.Status}, замінити його неможливо.");

            Order replacement = BuildOrder(id, request);
            await store.UpdateAsync(replacement, ct);
            return TypedResults.Ok(ToDto(replacement));
        })
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", async Task<Results<NoContent, ProblemHttpResult>>
            (string id, IOrderStoreAsync store, CancellationToken ct = default) =>
        {
            bool removed = await store.RemoveAsync(id, ct);
            if (!removed)
                return NotFoundProblem(id);
            return TypedResults.NoContent();
        });

        app.MapGet("/health", () => Results.Ok(new { status = "ok" })).WithTags("System");
    }

    // Немає сутності: та сама структура ProblemDetails, що й для інших помилок.
    private static ProblemHttpResult NotFoundProblem(string id) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Замовлення не знайдено.",
            detail: $"Id {id}");

    private static Order BuildOrder(string id, SaveOrderRequest request)
    {
        Order order = Order.Create(id, request.CustomerId);
        foreach (OrderLineRequest line in request.Lines!)
            order.AddLine(line.ProductId, line.Name, line.Price, line.Quantity);
        return order;
    }

    private static OrderDto ToDto(Order order)
    {
        var lines = order.Lines
            .Select(l => new OrderLineDto(l.ProductId, l.Name, l.Price, l.Quantity, l.Total))
            .ToList();
        return new OrderDto(order.Id, order.CustomerId, order.Status.ToString(), order.Total, lines);
    }
}
