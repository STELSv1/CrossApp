using System.Security.Cryptography;
using Api.Contracts;
using Core;
using Core.Abstractions;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

// Маршрути /api/orders. Сховище приходить через DI, назовні йдуть DTO, а не Order.
public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        RouteGroupBuilder group = app.MapGroup("/api/orders").WithTags("Orders");

        // Додаткове завдання 1: пагінація ?page=1&pageSize=20
        group.MapGet("/", Results<Ok<PagedResponse<OrderDto>>, ValidationProblem>
            (IOrderStore store, int page = 1, int pageSize = 20) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (page < 1)
                errors[nameof(page)] = ["Сторінка має бути 1 або більше."];
            if (pageSize is < 1 or > 100)
                errors[nameof(pageSize)] = ["Розмір сторінки має бути від 1 до 100."];
            if (errors.Count > 0)
                return TypedResults.ValidationProblem(errors);

            IReadOnlyList<Order> all = store.List();
            List<OrderDto> items = all
                .OrderBy(o => o.Id, StringComparer.Ordinal)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(ToDto)
                .ToList();

            return TypedResults.Ok(new PagedResponse<OrderDto>(items, all.Count, page, pageSize));
        });

        group.MapGet("/{id}", Results<Ok<OrderDto>, NotFound>
            (string id, IOrderStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(ToDto(found))
                : TypedResults.NotFound());

        group.MapPost("/", Results<Created<OrderDto>, ValidationProblem>
            (SaveOrderRequest request, IOrderStore store) =>
        {
            if (!request.TryValidate(out var errors))
                return TypedResults.ValidationProblem(errors);

            string id = "ORD-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
            Order order = BuildOrder(id, request);   // правила сутності; порушення -> 400/409 через обробник
            store.Add(order);
            return TypedResults.Created($"/api/orders/{order.Id}", ToDto(order));
        })
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", Results<Ok<OrderDto>, NotFound, ValidationProblem>
            (string id, SaveOrderRequest request, IOrderStore store) =>
        {
            if (!request.TryValidate(out var errors))
                return TypedResults.ValidationProblem(errors);

            Order? existing = store.GetById(id);
            if (existing is null)
                return TypedResults.NotFound();

            // Підтверджене замовлення не можна замінити: порушення правила стану -> 409.
            if (existing.Status != OrderStatus.Draft)
                throw new DomainException($"Замовлення {id} має статус {existing.Status}, замінити його неможливо.");

            Order replacement = BuildOrder(id, request);
            store.Update(replacement);
            return TypedResults.Ok(ToDto(replacement));
        })
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", Results<NoContent, NotFound>
            (string id, IOrderStore store) =>
            store.Remove(id)
                ? TypedResults.NoContent()
                : TypedResults.NotFound());

        app.MapGet("/health", () => Results.Ok(new { status = "ok" })).WithTags("System");
    }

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
