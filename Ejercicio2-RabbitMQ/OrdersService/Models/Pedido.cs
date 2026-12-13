namespace OrdersService.Models
{
    public class PedidoRequest
    {
        public string Cliente { get; set; } = "";
        public string Email { get; set; } = "";
        public string ProductId { get; set; } = "";
        public int Cantidad { get; set; }
    }

    public class PedidoCreado
    {
        public Guid PedidoId { get; set; }
        public string Cliente { get; set; } = "";
        public string Email { get; set; } = "";
        public string ProductId { get; set; } = "";
        public int Cantidad { get; set; }
        public DateTime Fecha { get; set; }
    }
}
