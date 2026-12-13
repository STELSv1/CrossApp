using Web.Components;
using Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// Базова адреса Api з конфігурації. Жодного localhost у сторінках.
string apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Не задано Api:BaseUrl у appsettings.json.");
builder.Services.AddHttpClient<OrdersApiClient>(c => c.BaseAddress = new Uri(apiBaseUrl));

var app = builder.Build();

app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
