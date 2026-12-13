using Microsoft.AspNetCore.Mvc;
using OrdersService.Models;

namespace OrdersService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private static readonly Dictionary<Guid, Pedido> Pedidos = new();
        private readonly KafkaPublisher _publisher;

        public OrdersController(KafkaPublisher publisher)
        {
            _publisher = publisher;
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(Pedidos.Values);
        }

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] PedidoRequest request)
        {
            var pedido = new Pedido
            {
                Id = Guid.NewGuid(),
                Cliente = request.Cliente,
                Email = request.Email,
                ProductId = request.ProductId,
                Cantidad = request.Cantidad,
                Estado = "CREADO"
            };
            Pedidos[pedido.Id] = pedido;

            await PublicarEstado(pedido);
            return Ok(pedido);
        }

        [HttpPut("{id}/confirmar")]
        public async Task<IActionResult> Confirmar(Guid id)
        {
            if (!Pedidos.TryGetValue(id, out var pedido))
                return NotFound();

            if (pedido.Estado != "CREADO")
                return BadRequest(new { Message = $"El pedido esta {pedido.Estado}, no se puede confirmar" });

            pedido.Estado = "CONFIRMADO";
            await PublicarEstado(pedido);
            return Ok(pedido);
        }

        [HttpPut("{id}/enviar")]
        public async Task<IActionResult> Enviar(Guid id)
        {
            if (!Pedidos.TryGetValue(id, out var pedido))
                return NotFound();

            if (pedido.Estado != "CONFIRMADO")
                return BadRequest(new { Message = $"El pedido esta {pedido.Estado}, no se puede enviar" });

            pedido.Estado = "ENVIADO";
            await PublicarEstado(pedido);
            return Ok(pedido);
        }

        private Task PublicarEstado(Pedido p)
        {
            return _publisher.Publicar(new EventoPedido
            {
                PedidoId = p.Id,
                Estado = p.Estado,
                Cliente = p.Cliente,
                Email = p.Email,
                ProductId = p.ProductId,
                Cantidad = p.Cantidad,
                Fecha = DateTime.Now
            });
        }
    }
}
