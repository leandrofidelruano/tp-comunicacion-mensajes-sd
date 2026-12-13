using OrdersService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<KafkaPublisher>();

var app = builder.Build();

app.MapControllers();

app.Run();
