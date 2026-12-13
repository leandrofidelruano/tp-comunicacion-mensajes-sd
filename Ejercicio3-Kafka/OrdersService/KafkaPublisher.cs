using System.Text.Json;
using Confluent.Kafka;
using OrdersService.Models;

namespace OrdersService
{
    public class KafkaPublisher : IDisposable
    {
        public const string Topic = "pedidos-estados";

        private readonly IProducer<string, string> _producer;

        public KafkaPublisher(IConfiguration config)
        {
            var conf = new ProducerConfig
            {
                BootstrapServers = config["KafkaServer"] ?? "localhost:9092",
                Acks = Acks.All
            };
            _producer = new ProducerBuilder<string, string>(conf).Build();
        }

        public async Task Publicar(EventoPedido evento)
        {
            var json = JsonSerializer.Serialize(evento);

            // la key es el id del pedido, asi todos los eventos de un mismo
            // pedido van a la misma particion y se mantiene el orden
            var result = await _producer.ProduceAsync(Topic, new Message<string, string>
            {
                Key = evento.PedidoId.ToString(),
                Value = json
            });

            Console.WriteLine($"[x] Publicado en {result.TopicPartitionOffset}: {json}");
        }

        public void Dispose()
        {
            _producer.Flush(TimeSpan.FromSeconds(5));
            _producer.Dispose();
        }
    }
}
