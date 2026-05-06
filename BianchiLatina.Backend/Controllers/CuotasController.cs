using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.DTOs;
using BianchiLatina.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BianchiLatina.Backend.Controllers
{
    [ApiController]
    [Route("api/ventas/{ventaId:int}/cuotas")]
    public class CuotasController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CuotasController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("{numeroCuota:int}/pagar")]
        public async Task<IActionResult> PagarCuota(
            int ventaId,
            int numeroCuota,
            [FromBody] CobroCuotaDto dto)
        {
            var cuota = await _context.Cuotas
                .Include(c => c.Venta)
                .ThenInclude(v => v.Cliente)
                .FirstOrDefaultAsync(c =>
                    c.VentaId == ventaId &&
                    c.NumeroCuota == numeroCuota);

            if (cuota == null)
                return NotFound("Cuota no encontrada");

            // 🔒 BLOQUEO DE COBRO DUPLICADO
            if (cuota.Estado == "Pagada")
                return BadRequest("La cuota ya fue cobrada");

            if (dto.Monto <= 0)
                return BadRequest("Monto inválido");

            cuota.MontoPagado = dto.Monto;
            cuota.FechaPago = DateTime.Now;
            cuota.Estado = "Pagada";

            // 💰 IMPACTO EN CAJA (AHORA CON MEDIO DE PAGO DINÁMICO)
            var movimiento = new MovimientoCaja
            {
                FechaHora = DateTime.Now,
                Tipo = "Ingreso",
                // Le agregamos un fallback por si el cliente es nulo
                Concepto = $"Cobro cuota #{cuota.NumeroCuota} - {cuota.Venta.Cliente?.Nombre ?? "Consumidor Final"}",
                Monto = dto.Monto,

                // 👇 ACÁ ENTRA LA MAGIA DEL FRONTEND ("Efectivo" o "Transferencia")
                MedioPago = dto.MedioPago,

                // 👇 BONUS: Mandamos la plata a la caja donde se originó la venta
                NumeroCaja = cuota.Venta.NumeroCaja,
                Responsable = cuota.Venta.Responsable ?? "Sistema"
            };

            _context.MovimientosCaja.Add(movimiento);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Cuota cobrada correctamente" });
        }
    }
}