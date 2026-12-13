namespace OrdersService.Models
{
    public class PedidoRequest
    {
        public string Cliente { get; set; } = "";
        public string Email { get; set; } = "";
        public string ProductId { get; set; } = "";
        public int Cantidad { get; set; }
    }

    public class Pedido
    {
        public Guid Id { get; set; }
        public string Cliente { get; set; } = "";
        public string Email { get; set; } = "";
        public string ProductId { get; set; } = "";
        public int Cantidad { get; set; }
        public string Estado { get; set; } = "";
    }

    public class EventoPedido
    {
        public Guid PedidoId { get; set; }
        public string Estado { get; set; } = "";
        public string Cliente { get; set; } = "";
        public string Email { get; set; } = "";
        public string ProductId { get; set; } = "";
        public int Cantidad { get; set; }
        public DateTime Fecha { get; set; }
    }
}
