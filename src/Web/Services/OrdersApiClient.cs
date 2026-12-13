using System.Net;
using Api.Contracts;

namespace Web.Services;

public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null);

public sealed record ProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);

// Клієнт Api: знає лише маршрути і структуру JSON. Бізнес-правил тут немає.
public sealed class OrdersApiClient(HttpClient http)
{
    private static readonly ApiResult Unavailable = new(false, "Api недоступний. Перевірте, чи запущено src/Api.");

    public async Task<List<OrderDto>> ListAsync(string search, string sort, CancellationToken ct = default)
    {
        string url = $"api/orders?pageSize=100&sort={Uri.EscapeDataString(sort)}&search={Uri.EscapeDataString(search)}";
        PagedResponse<OrderDto>? page = await http.GetFromJsonAsync<PagedResponse<OrderDto>>(url, ct);
        return page?.Items.ToList() ?? [];
    }

    // Повертає null, якщо запис не існує (404 — це «немає», а не виняток).
    public async Task<OrderDto?> GetAsync(string id, CancellationToken ct = default)
    {
        using HttpResponseMessage response = await http.GetAsync($"api/orders/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderDto>(ct);
    }

    public Task<ApiResult> CreateAsync(SaveOrderRequest request, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/orders", request, ct);

    public Task<ApiResult> UpdateAsync(string id, SaveOrderRequest request, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/orders/{id}", request, ct);

    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using HttpResponseMessage response = await http.DeleteAsync($"api/orders/{id}", ct);
            if (response.IsSuccessStatusCode)
                return new ApiResult(true);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Замовлення вже видалено.");
            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return Unavailable;
        }
    }

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, SaveOrderRequest model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(model) };
            using HttpResponseMessage response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Замовлення не знайдено.");

            // 400 — помилки полів; 409 — порушено бізнес-правило (загальне повідомлення).
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
            {
                ProblemResponse? problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
                string message = problem?.Detail ?? problem?.Title ?? "Дані не пройшли перевірку.";
                return new ApiResult(false, message, problem?.Errors);
            }

            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return Unavailable;
        }
    }
}
