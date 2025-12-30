using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BianchiLatina.Backend.Controllers
{
    [ApiController]
    [Route("api/cuotas")]
    public class CuotasController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CuotasController(AppDbContext context)
        {
            _context = context;
        }

        // Endpoint para registrar el pago
        [HttpPost("pagar/{id}")]
        public async Task<IActionResult> PagarCuota(int id, [FromBody] decimal montoAbonado)
        {
            // 1. Buscamos la cuota
            var cuota = await _context.Cuotas
                .Include(c => c.Venta).ThenInclude(v => v.Cliente) // Traemos cliente para el recibo
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cuota == null) return NotFound("Cuota no encontrada");

            // 2. Validaciones de Seguridad
            if (montoAbonado <= 0) return BadRequest("El monto debe ser mayor a 0");

            decimal deudaPendiente = cuota.MontoCuota - cuota.MontoPagado;

            // Permitimos un margen de error de centavos, pero no que pague de más a lo loco
            if (montoAbonado > (deudaPendiente + 100))
                return BadRequest($"Estás intentando cobrar ${montoAbonado} pero solo debe ${deudaPendiente}");

            // 3. Actualizamos la Cuota
            cuota.MontoPagado += montoAbonado;

            // Si pagó todo (o más), limitamos para que no quede negativo visualmente
            if (cuota.MontoPagado > cuota.MontoCuota) cuota.MontoPagado = cuota.MontoCuota;

            // 4. MOVIMIENTO DE CAJA (¡CRÍTICO! Para que te cierren los números)
            var movimiento = new MovimientoCaja
            {
                FechaHora = DateTime.Now,
                Tipo = "Ingreso",
                Concepto = $"Cobro Cuota #{cuota.NumeroCuota} - {cuota.Venta.Cliente.Nombre}",
                Monto = montoAbonado,
                MedioPago = "Efectivo" // Asumimos efectivo por ahora
            };

            _context.MovimientosCaja.Add(movimiento);

            // 5. Guardamos todo
            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Pago registrado exitosamente", nuevoSaldo = cuota.MontoCuota - cuota.MontoPagado });
        }
    }
}