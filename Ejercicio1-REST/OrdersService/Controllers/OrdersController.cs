using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using OrdersService.Models;

namespace OrdersService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private static readonly List<Pedido> Pedidos = new();
        private readonly HttpClient _inventory;

        public OrdersController(IHttpClientFactory factory)
        {
            _inventory = factory.CreateClient("inventory");
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(Pedidos);
        }

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] PedidoRequest request)
        {
            if (request.Cantidad <= 0)
                return BadRequest(new { Message = "La cantidad tiene que ser mayor a 0" });

            CheckResponse? check;
            try
            {
                // llamada sincronica: el pedido espera la respuesta de inventario
                check = await _inventory.GetFromJsonAsync<CheckResponse>(
                    $"api/inventory/check/{request.ProductId}/{request.Cantidad}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error al consultar inventario: " + ex.Message);
                return StatusCode(503, new { Message = "InventoryService no disponible" });
            }

            if (check == null || !check.Disponible)
                return BadRequest(new { Message = $"No hay stock suficiente de {request.ProductId}" });

            var resp = await _inventory.PostAsJsonAsync("api/inventory/descontar",
                new { ProductId = request.ProductId, Cantidad = request.Cantidad });

            if (!resp.IsSuccessStatusCode)
                return BadRequest(new { Message = "No se pudo descontar el stock" });

            var pedido = new Pedido
            {
                Id = Guid.NewGuid(),
                ProductId = request.ProductId,
                Cantidad = request.Cantidad,
                Estado = "CONFIRMADO",
                Fecha = DateTime.Now
            };
            Pedidos.Add(pedido);

            Console.WriteLine($"Pedido {pedido.Id} confirmado");
            return Ok(pedido);
        }
    }
}
