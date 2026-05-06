namespace BianchiLatina.Backend.DTOs
{
    public class CobroCuotaDto
    {
        public int VentaId { get; set; }
        public int NumeroCuota { get; set; }
        public decimal Monto { get; set; }
        public string MedioPago { get; set; } = "Efectivo";
    }

}
