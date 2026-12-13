namespace OrdersService.Models
{
    public class PedidoRequest
    {
        public string ProductId { get; set; } = "";
        public int Cantidad { get; set; }
    }

    public class Pedido
    {
        public Guid Id { get; set; }
        public string ProductId { get; set; } = "";
        public int Cantidad { get; set; }
        public string Estado { get; set; } = "";
        public DateTime Fecha { get; set; }
    }

    public class CheckResponse
    {
        public string ProductId { get; set; } = "";
        public bool Disponible { get; set; }
    }
}
