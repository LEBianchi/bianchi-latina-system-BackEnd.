using System.Collections.Generic;

namespace BianchiLatina.Backend.Models
{
    public class Cliente
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Dni { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty; // Vital para cobrar
        public string Localidad { get; set; } = "Monteros";
        public List<Venta> Ventas { get; set; } = new List<Venta>();
        public string Direccion { get; set; } = string.Empty; // Para envíos/cobranza
        public decimal DeudaLibreta { get; set; } = 0;
        public DateTime? UltimoPagoLibreta { get; set; }

        public List<MovimientoLibreta> MovimientoLibretas { get; set; } = new List<MovimientoLibreta>();
    }
}
