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
        public int CantidadCuotas { get; set; }
        public decimal MontoCuotaManual { get; set; } // El usuario define cuánto vale cada una
        public int DiaDeCobroPreferido { get; set; } // 1=Lunes, 2=Martes ... 7=Domingo
    }
}
