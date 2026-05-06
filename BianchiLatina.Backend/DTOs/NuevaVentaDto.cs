namespace BianchiLatina.Backend.DTOs
{
    public class NuevaVentaDto
    {
        public int ClienteId { get; set; }
        public List<DetalleVentaItemDto> Items { get; set; } = new();
        public string MetodoPago { get; set; } = "Efectivo";
        public decimal PorcentajeDescuento { get; set; }
        public string Responsable { get; set; }

        public decimal EntregaInicial { get; set; }

        // 👇 ESTA ES LA LÍNEA NUEVA QUE TENÉS QUE AGREGAR
        public string MedioPagoEntrega { get; set; } = "Efectivo";

        public int CantidadCuotas { get; set; }
        public decimal MontoCuotaManual { get; set; }
        public int DiaDeCobroPreferido { get; set; }
        public int NumeroCaja { get; set; } = 1;
        public decimal InteresSemanal { get; set; } = 0;
    }
}