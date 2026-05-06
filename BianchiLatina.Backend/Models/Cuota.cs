namespace BianchiLatina.Backend.Models
{
    public class Cuota
    {
        public int Id { get; set; }

        public int VentaId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public Venta Venta { get; set; }

        public int NumeroCuota { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal MontoPagado { get; set; }
        public DateTime? FechaPago { get; set; }

        // --- CAMPO NUEVO QUE FALTABA ---
        public string Estado { get; set; } = "Pendiente";
        // -------------------------------

        // Campo calculado (opcional, no se guarda en BD pero sirve en código)
        public decimal SaldoCuota => MontoCuota - MontoPagado;
    }
}