using System.ComponentModel.DataAnnotations.Schema;

namespace BianchiLatina.Backend.Models
{
    public class DetalleVenta
    {
        public int Id { get; set; }

        public int VentaId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore] // Para evitar ciclos infinitos al serializar
        public Venta Venta { get; set; }

        public int ProductoId { get; set; }
        public Producto Producto { get; set; }

        // --- CAMPOS NUEVOS QUE FALTABAN ---
        public string NombreProducto { get; set; } = string.Empty; // Guardamos el nombre histórico
        public decimal Subtotal { get; set; } // PrecioUnitario * Cantidad
        // ----------------------------------

        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
    }
}