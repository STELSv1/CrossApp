namespace Api.Contracts;

// Спільні DTO контракту HTTP: їх використовують Api (сервер) і Web (клієнт).
// Доменна сутність Order сюди не потрапляє.
public sealed record OrderLineRequest(string ProductId, string Name, decimal Price, int Quantity);

public sealed record SaveOrderRequest(string CustomerId, IReadOnlyList<OrderLineRequest>? Lines)
{
    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(CustomerId) || CustomerId.Length > 50)
            found[nameof(CustomerId)] = ["Ідентифікатор клієнта обов'язковий, до 50 символів."];

        if (Lines is null || Lines.Count == 0)
        {
            found[nameof(Lines)] = ["Замовлення має містити щонайменше один рядок."];
        }
        else
        {
            for (int i = 0; i < Lines.Count; i++)
            {
                OrderLineRequest line = Lines[i];
                if (string.IsNullOrWhiteSpace(line.ProductId) || line.ProductId.Length > 50)
                    found[$"Lines[{i}].ProductId"] = ["Ідентифікатор товару обов'язковий, до 50 символів."];
                if (string.IsNullOrWhiteSpace(line.Name) || line.Name.Length > 200)
                    found[$"Lines[{i}].Name"] = ["Назва обов'язкова, до 200 символів."];
                if (line.Price < 0)
                    found[$"Lines[{i}].Price"] = ["Ціна не може бути від'ємною."];
                if (line.Quantity <= 0)
                    found[$"Lines[{i}].Quantity"] = ["Кількість має бути більшою за нуль."];
            }
        }

        errors = found;
        return found.Count == 0;
    }
}

public sealed record OrderLineDto(string ProductId, string Name, decimal Price, int Quantity, decimal Total);

public sealed record OrderDto(string Id, string CustomerId, string Status, decimal Total, IReadOnlyList<OrderLineDto> Lines);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
