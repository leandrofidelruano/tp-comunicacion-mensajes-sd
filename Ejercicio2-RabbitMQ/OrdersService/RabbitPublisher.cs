using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace OrdersService
{
    public class RabbitPublisher : IDisposable
    {
        public const string Cola = "pedidos_creados";

        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly object _lock = new();

        public RabbitPublisher(IConfiguration config)
        {
            var factory = new ConnectionFactory()
            {
                HostName = config["RabbitHost"] ?? "localhost"
            };

            // reintento porque rabbit tarda en levantar
            IConnection? conn = null;
            for (int i = 1; i <= 10 && conn == null; i++)
            {
                try
                {
                    conn = factory.CreateConnection();
                }
                catch
                {
                    Console.WriteLine($"No se pudo conectar a RabbitMQ, reintento {i}...");
                    Thread.Sleep(3000);
                }
            }
            _connection = conn ?? throw new Exception("No se pudo conectar a RabbitMQ");
            _channel = _connection.CreateModel();

            _channel.QueueDeclare(queue: Cola,
                                  durable: true,
                                  exclusive: false,
                                  autoDelete: false,
                                  arguments: null);
        }

        public void Publicar(object mensaje)
        {
            var json = JsonSerializer.Serialize(mensaje);
            var body = Encoding.UTF8.GetBytes(json);

            lock (_lock)
            {
                var props = _channel.CreateBasicProperties();
                props.Persistent = true;

                _channel.BasicPublish(exchange: "",
                                      routingKey: Cola,
                                      basicProperties: props,
                                      body: body);
            }
            Console.WriteLine($"[x] Enviado: {json}");
        }

        public void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
        }
    }
}
