using Microsoft.AspNetCore.Mvc;

namespace InventoryService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InventoryController : ControllerBase
    {
        private static readonly Dictionary<string, int> Stock = new()
        {
            ["P001"] = 100,
            ["P002"] = 50,
            ["P003"] = 0
        };

        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(Stock);
        }

        [HttpGet("check/{productId}/{cantidad}")]
        public IActionResult Check(string productId, int cantidad)
        {
            bool disponible = Stock.TryGetValue(productId, out var stockActual) && stockActual >= cantidad;
            Console.WriteLine($"Consulta de stock: {productId} x{cantidad} -> {disponible}");
            return Ok(new { ProductId = productId, Disponible = disponible });
        }

        [HttpPost("descontar")]
        public IActionResult Descontar([FromBody] DescontarRequest request)
        {
            if (Stock.TryGetValue(request.ProductId, out var stockActual) && stockActual >= request.Cantidad)
            {
                Stock[request.ProductId] -= request.Cantidad;
                return Ok(new { Success = true, StockRestante = Stock[request.ProductId] });
            }
            return BadRequest(new { Success = false, Message = "Stock insuficiente" });
        }
    }

    public class DescontarRequest
    {
        public string ProductId { get; set; } = "";
        public int Cantidad { get; set; }
    }
}
