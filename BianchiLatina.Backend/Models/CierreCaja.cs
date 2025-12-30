namespace BianchiLatina.Backend.Models
{
    public class CierreCaja
    {
        public int Id { get; set; }
        public DateTime FechaCierre { get; set; }
        public string Responsable { get; set; } = string.Empty;

        // --- EFECTIVO (Cajón) ---
        public decimal SaldoSistemaEfectivo { get; set; }
        public decimal SaldoRealEfectivo { get; set; }
        public decimal DiferenciaEfectivo { get; set; }

        // --- DIGITAL (Bancos/MP) ---
        public decimal SaldoSistemaTransferencia { get; set; }
        public decimal SaldoRealTransferencia { get; set; }
        public decimal DiferenciaTransferencia { get; set; }

        // Totales Globales
        public decimal DiferenciaTotal { get; set; }

        public List<MovimientoCaja> Movimientos { get; set; } = new();
    }
}