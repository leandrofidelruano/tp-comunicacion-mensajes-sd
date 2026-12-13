var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var inventoryUrl = builder.Configuration["InventoryUrl"] ?? "http://localhost:5001/";
builder.Services.AddHttpClient("inventory", c =>
{
    c.BaseAddress = new Uri(inventoryUrl);
    c.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();

app.MapControllers();

app.Run();
