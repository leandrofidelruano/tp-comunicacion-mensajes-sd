using OrdersService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<RabbitPublisher>();

var app = builder.Build();

app.MapControllers();

app.Run();
