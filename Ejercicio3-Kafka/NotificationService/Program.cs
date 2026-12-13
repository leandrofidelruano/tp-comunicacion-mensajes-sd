using System.Text.Json;
using Confluent.Kafka;

const string topic = "pedidos-estados";

var config = new ConsumerConfig
{
    BootstrapServers = Environment.GetEnvironmentVariable("KafkaServer") ?? "localhost:9092",
    GroupId = "notification-service",
    AutoOffsetReset = AutoOffsetReset.Earliest,
    EnableAutoCommit = false
};

using var consumer = new ConsumerBuilder<string, string>(config).Build();
consumer.Subscribe(topic);

Console.WriteLine("NotificationService escuchando " + topic);

while (true)
{
    try
    {
        var cr = consumer.Consume();
        var evento = JsonSerializer.Deserialize<EventoPedido>(cr.Message.Value)!;

        string texto = evento.Estado switch
        {
            "CREADO" => "recibimos tu pedido",
            "CONFIRMADO" => "tu pedido fue confirmado",
            "ENVIADO" => "tu pedido esta en camino",
            _ => "tu pedido cambio de estado a " + evento.Estado
        };

        Console.WriteLine($"[x] Correo a {evento.Email}: Hola {evento.Cliente}, {texto} ({evento.PedidoId})");

        consumer.Commit(cr);
    }
    catch (ConsumeException ex)
    {
        // pasa si el topic todavia no existe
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
