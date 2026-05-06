using System;

namespace BianchiLatina.Backend.Models 
{
    public class MovimientoLibreta
    {
        public int Id { get; set; }

        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; }

        public DateTime FechaHora { get; set; } = DateTime.Now;

        
        public string Tipo { get; set; }

        public decimal Monto { get; set; }
        public string Detalle { get; set; }

        public string ResponsableCaja { get; set; } 

        
        public string AutorizadoPor { get; set; } 
    }
}