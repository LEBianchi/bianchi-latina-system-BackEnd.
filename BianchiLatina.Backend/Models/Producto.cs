namespace BianchiLatina.Backend.Models
{
    public class Producto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty; // Ej: "Mostrador Vidriado 1.5m"
        public string Categoria { get; set; } = string.Empty;
       
        public string Descripcion { get; set; } = string.Empty;
        public decimal PrecioCosto { get; set; }
        public decimal PrecioVenta { get; set; }
        public int StockActual { get; set; }
        public bool Activo { get; set; } = true;
    }
}
