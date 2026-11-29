using System.Net;
using System.Net.Http.Json;
using Api.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

// Інтеграційні тести: повний HTTP-цикл через WebApplicationFactory (додаткове завдання 4).
public class OrdersApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static SaveOrderRequest ValidRequest() =>
        new("CU-TEST", [new OrderLineRequest("P-1", "Товар", 10m, 2)]);

    [Fact]
    public async Task Post_ValidOrder_Returns201_WithLocation()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/orders", ValidRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        OrderDto? created = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(20m, created!.Total);
    }

    [Fact]
    public async Task Get_CreatedOrderByLocation_Returns200()
    {
        HttpResponseMessage post = await _client.PostAsJsonAsync("/api/orders", ValidRequest());
        string location = post.Headers.Location!.ToString();

        HttpResponseMessage get = await _client.GetAsync(location);

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
    }

    [Fact]
    public async Task Get_UnknownId_Returns404()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/orders/ORD-NOPE");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_InvalidBody_Returns400_WithFieldErrors()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/orders", new SaveOrderRequest("", []));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        HttpValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.ContainsKey("CustomerId"));
        Assert.True(problem.Errors.ContainsKey("Lines"));
    }

    [Fact]
    public async Task Delete_ThenGet_Returns404()
    {
        HttpResponseMessage post = await _client.PostAsJsonAsync("/api/orders", ValidRequest());
        string location = post.Headers.Location!.ToString();

        HttpResponseMessage del = await _client.DeleteAsync(location);
        HttpResponseMessage get = await _client.GetAsync(location);

        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Get_InvalidPageSize_Returns400()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/orders?pageSize=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_ConfirmedOrder_Returns409()
    {
        // Замовлення з SampleData з парним номером підтверджене.
        HttpResponseMessage response = await _client.PutAsJsonAsync("/api/orders/ORD-002", ValidRequest());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
