using System.ComponentModel.DataAnnotations;

namespace BianchiLatina.Backend.DTOs
{
    public class NuevoClienteDto
    {
        [Required]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        public string Dni { get; set; } = string.Empty;

        public string Telefono { get; set; } = string.Empty;
        public string Localidad { get; set; } = string.Empty;

        public string Direccion { get; set; } = string.Empty;
    }
}