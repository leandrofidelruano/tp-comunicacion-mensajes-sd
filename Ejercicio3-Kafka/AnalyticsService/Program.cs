using System.Text.Json;
using Confluent.Kafka;

const string topic = "pedidos-estados";

var config = new ConsumerConfig
{
    BootstrapServers = Environment.GetEnvironmentVariable("KafkaServer") ?? "localhost:9092",
    GroupId = "analytics-service",
    AutoOffsetReset = AutoOffsetReset.Earliest,
    // como en NotificationService: el offset se confirma recien despues
    // de procesar, asi no se pierden eventos si el servicio se cae
    EnableAutoCommit = false
};

var contadores = new Dictionary<string, int>();
var unidadesPorProducto = new Dictionary<string, int>();

using var consumer = new ConsumerBuilder<string, string>(config).Build();
consumer.Subscribe(topic);

Console.WriteLine("AnalyticsService escuchando " + topic);

while (true)
{
    try
    {
        var cr = consumer.Consume();
        var evento = JsonSerializer.Deserialize<EventoPedido>(cr.Message.Value)!;

        contadores[evento.Estado] = contadores.GetValueOrDefault(evento.Estado) + 1;

        if (evento.Estado == "CONFIRMADO")
            unidadesPorProducto[evento.ProductId] = unidadesPorProducto.GetValueOrDefault(evento.ProductId) + evento.Cantidad;

        Console.WriteLine($"[x] Evento {evento.Estado} del pedido {evento.PedidoId} (offset {cr.Offset})");
        Console.WriteLine("    Pedidos por estado: " + string.Join(", ", contadores.Select(c => $"{c.Key}={c.Value}")));
        Console.WriteLine("    Unidades vendidas: " + string.Join(", ", unidadesPorProducto.Select(c => $"{c.Key}={c.Value}")));

        // recien aca queda confirmado el offset
        consumer.Commit(cr);
    }
    catch (ConsumeException ex)
    {
        Console.WriteLine("Error al consumir: " + ex.Error.Reason);
        Thread.Sleep(2000);
    }
}

class EventoPedido
{
    public Guid PedidoId { get; set; }
    public string Estado { get; set; } = "";
    public string Cliente { get; set; } = "";
    public string Email { get; set; } = "";
    public string ProductId { get; set; } = "";
    public int Cantidad { get; set; }
    public DateTime Fecha { get; set; }
}
