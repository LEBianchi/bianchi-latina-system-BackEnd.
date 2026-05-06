namespace BianchiLatina.Backend.Models
{
    public class MovimientoCaja
    {
        public int Id { get; set; }
        public DateTime FechaHora { get; set; }
        public string Tipo { get; set; } = string.Empty; // "Ingreso" o "Egreso"
        public string Concepto { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string MedioPago { get; set; } = "Efectivo";
        public string Responsable { get; set; } = "Sistema";
        public int NumeroCaja { get; set; } = 1;

        // --- NUEVO: Para saber a qué cierre pertenece ---
        public int? CierreId { get; set; } // Puede ser null si todavía no se cerró la caja
        // ------------------------------------------------
    }
}