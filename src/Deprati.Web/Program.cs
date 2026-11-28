using Deprati.Web.Components;
using Deprati.Web.Servicios;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var urlApi = builder.Configuration["Api:UrlBase"] ?? "http://localhost:5080";
builder.Services.AddHttpClient<ApiCliente>(cliente => cliente.BaseAddress = new Uri(urlApi));
// Un carrito por circuito de Blazor, es decir, por pestaña del navegador.
builder.Services.AddScoped<EstadoCarrito>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
