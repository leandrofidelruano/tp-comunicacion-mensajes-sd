using Microsoft.AspNetCore.Mvc;
using OrdersService.Models;

namespace OrdersService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private static readonly List<PedidoCreado> Pedidos = new();
        private readonly RabbitPublisher _publisher;

        public OrdersController(RabbitPublisher publisher)
        {
            _publisher = publisher;
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(Pedidos);
        }

        [HttpPost]
        public IActionResult Crear([FromBody] PedidoRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
                return BadRequest(new { Message = "El email es obligatorio" });

            var pedido = new PedidoCreado
            {
                PedidoId = Guid.NewGuid(),
                Cliente = request.Cliente,
                Email = request.Email,
                ProductId = request.ProductId,
                Cantidad = request.Cantidad,
                Fecha = DateTime.Now
            };
            Pedidos.Add(pedido);

            // no espera a NotificationService, solo deja el mensaje en la cola
            _publisher.Publicar(pedido);

            return Accepted(pedido);
        }
    }
}
