namespace BianchiLatina.Backend.DTOs
{
    public class CierreDto
    {
        // Inputs Caja 1
        public decimal RealEfectivoCaja1 { get; set; }
        public decimal RealTransfCaja1 { get; set; }

        // Inputs Caja 2
        public decimal RealEfectivoCaja2 { get; set; }
        public decimal RealTransfCaja2 { get; set; }

        public string Responsable { get; set; } = "Sistema";
    }
}