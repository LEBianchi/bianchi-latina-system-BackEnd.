namespace BianchiLatina.Backend.Models
{
    public class Venta
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string TipoVenta { get; set; } = string.Empty; // "Efectivo" o "Cuotas"
        public decimal TotalVenta { get; set; }

        public int NumeroCaja { get; set; } = 1;
        // Relación con Cliente (Fundamental para el reporte de deudas)
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; } // <--- ESTO DEBE ESTAR
        public string Responsable { get; set; } = "Sistema";
        public List<DetalleVenta> Detalles { get; set; } = new();
        public List<Cuota> Cuotas { get; set; } = new();

        public decimal InteresSemanal { get; set; } = 0; // Porcentaje de recargo
    }
}