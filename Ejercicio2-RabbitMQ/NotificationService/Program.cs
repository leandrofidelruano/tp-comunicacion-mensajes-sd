using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

const string cola = "pedidos_creados";

var host = Environment.GetEnvironmentVariable("RabbitHost") ?? "localhost";
var factory = new ConnectionFactory() { HostName = host };

IConnection? connection = null;
for (int i = 1; i <= 10 && connection == null; i++)
{
    try
    {
        connection = factory.CreateConnection();
    }
    catch
    {
        Console.WriteLine($"No se pudo conectar a RabbitMQ, reintento {i}...");
        Thread.Sleep(3000);
    }
}
if (connection == null)
{
    Console.WriteLine("No se pudo conectar a RabbitMQ");
    return;
}

using var channel = connection.CreateModel();

channel.QueueDeclare(queue: cola,
                     durable: true,
                     exclusive: false,
                     autoDelete: false,
                     arguments: null);

// de a un mensaje por vez
channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

var consumer = new EventingBasicConsumer(channel);
consumer.Received += (model, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    try
    {
        var pedido = JsonSerializer.Deserialize<PedidoCreado>(json);
        Console.WriteLine($"[x] Recibido pedido {pedido!.PedidoId}");
        EnviarCorreo(pedido);

        // ack manual, recien aca rabbit borra el mensaje
        channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error procesando mensaje: " + ex.Message);
        channel.BasicNack(deliveryTag: ea.DeliveryTag, multiple: false, requeue: false);
    }
};

channel.BasicConsume(queue: cola,
                     autoAck: false,
                     consumer: consumer);

Console.WriteLine("NotificationService esperando mensajes...");
Thread.Sleep(Timeout.Infinite);

static void EnviarCorreo(PedidoCreado p)
{
    // simulamos el envio del mail
    Thread.Sleep(1000);
    Console.WriteLine($"    Correo enviado a {p.Email}: Hola {p.Cliente}, tu pedido de {p.Cantidad} x {p.ProductId} fue creado.");
}

class PedidoCreado
{
    public Guid PedidoId { get; set; }
    public string Cliente { get; set; } = "";
    public string Email { get; set; } = "";
    public string ProductId { get; set; } = "";
    public int Cantidad { get; set; }
    public DateTime Fecha { get; set; }
}
