using System.ComponentModel.DataAnnotations;

namespace BianchiLatina.Backend.Models
{
    public class CierreCaja
    {
        public int Id { get; set; }
        public DateTime FechaCierre { get; set; }
        public string Responsable { get; set; } = string.Empty;

        // --- CAJA 1 (MOSTRADOR) ---
        public decimal SistemaEfectivoCaja1 { get; set; }
        public decimal RealEfectivoCaja1 { get; set; }
        public decimal DiferenciaEfectivoCaja1 { get; set; }

        public decimal SistemaTransfCaja1 { get; set; }
        public decimal RealTransfCaja1 { get; set; }
        public decimal DiferenciaTransfCaja1 { get; set; }

        // --- CAJA 2 (REPUESTOS) ---
        public decimal SistemaEfectivoCaja2 { get; set; }
        public decimal RealEfectivoCaja2 { get; set; }
        public decimal DiferenciaEfectivoCaja2 { get; set; }

        public decimal SistemaTransfCaja2 { get; set; }
        public decimal RealTransfCaja2 { get; set; }
        public decimal DiferenciaTransfCaja2 { get; set; }

        // --- TOTALES GLOBALES ---
        public decimal DiferenciaTotal { get; set; } // Suma de diferencias de ambas cajas
        public string? Observaciones { get; set; }

        public List<MovimientoCaja> Movimientos { get; set; } = new();
    }
}