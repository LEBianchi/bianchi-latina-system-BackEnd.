namespace BianchiLatina.Backend.Models
{
    public class MovimientoCajaDto
    {
        public int Id { get; set; }
        public DateTime FechaHora { get; set; }
        public string Tipo { get; set; } = string.Empty; // "Ingreso" o "Egreso"
        public string Concepto { get; set; } = string.Empty; // Ej: "Venta #123"
        public decimal Monto { get; set; }
        public string MedioPago { get; set; } = "Efectivo";
    }
}