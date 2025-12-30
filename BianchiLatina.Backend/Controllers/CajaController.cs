using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BianchiLatina.Backend.Controllers
{
    [ApiController]
    [Route("api/caja")]
    public class CajaController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CajaController(AppDbContext context)
        {
            _context = context;
        }

        // 1. GET MOVIMIENTOS (Igual que antes)
        [HttpGet("movimientos")]
        public async Task<IActionResult> GetMovimientos([FromQuery] string periodo = "hoy")
        {
            var query = _context.MovimientosCaja.AsQueryable();
            var hoy = DateTime.Today;

            if (periodo == "hoy") query = query.Where(m => m.FechaHora >= hoy);
            else if (periodo == "mes") query = query.Where(m => m.FechaHora >= new DateTime(hoy.Year, hoy.Month, 1));

            var movimientos = await query.OrderByDescending(m => m.FechaHora).ToListAsync();
            var saldoTotal = await _context.MovimientosCaja.SumAsync(m => m.Tipo == "Ingreso" ? m.Monto : -m.Monto);

            return Ok(new { movimientos, saldoTotal });
        }

        // 2. NUEVO MOVIMIENTO (Igual que antes)
        [HttpPost]
        public async Task<IActionResult> NuevoMovimiento([FromBody] MovimientoCaja mov)
        {
            if (mov.Monto <= 0) return BadRequest("Monto inválido");
            mov.FechaHora = DateTime.Now;
            _context.MovimientosCaja.Add(mov);
            await _context.SaveChangesAsync();
            return Ok(mov);
        }

        // --- CIERRE DE CAJA MEJORADO ---

        [HttpGet("estado-actual")]
        public async Task<IActionResult> GetEstadoActual()
        {
            // Traemos TODO lo que no está cerrado (Efectivo y Transferencias)
            var pendientes = await _context.MovimientosCaja
                .Where(m => m.CierreId == null)
                .ToListAsync();

            // Calculamos saldo EFECTIVO
            var efectivo = pendientes.Where(m => m.MedioPago == "Efectivo" || m.MedioPago == null);
            decimal sistEfectivo = efectivo.Where(m => m.Tipo == "Ingreso").Sum(m => m.Monto)
                                 - efectivo.Where(m => m.Tipo == "Egreso").Sum(m => m.Monto);

            // Calculamos saldo TRANSFERENCIA
            var transf = pendientes.Where(m => m.MedioPago == "Transferencia");
            decimal sistTransf = transf.Where(m => m.Tipo == "Ingreso").Sum(m => m.Monto)
                               - transf.Where(m => m.Tipo == "Egreso").Sum(m => m.Monto);

            return Ok(new
            {
                saldoSistemaEfectivo = sistEfectivo,
                saldoSistemaTransferencia = sistTransf,
                cantidadMovimientos = pendientes.Count
            });
        }

        [HttpPost("cerrar")]
        public async Task<IActionResult> CerrarCaja([FromBody] CierreDto dto)
        {
            var pendientes = await _context.MovimientosCaja.Where(m => m.CierreId == null).ToListAsync();

            if (pendientes.Count == 0) return BadRequest("No hay movimientos para cerrar.");

            // 1. Cálculos Efectivo
            var efectivo = pendientes.Where(m => m.MedioPago == "Efectivo" || m.MedioPago == null);
            decimal sistEfec = efectivo.Where(m => m.Tipo == "Ingreso").Sum(m => m.Monto) - efectivo.Where(m => m.Tipo == "Egreso").Sum(m => m.Monto);

            // 2. Cálculos Transferencia
            var transf = pendientes.Where(m => m.MedioPago == "Transferencia");
            decimal sistTrans = transf.Where(m => m.Tipo == "Ingreso").Sum(m => m.Monto) - transf.Where(m => m.Tipo == "Egreso").Sum(m => m.Monto);

            // 3. Generar Cierre
            var cierre = new CierreCaja
            {
                FechaCierre = DateTime.Now,
                Responsable = dto.Responsable,

                SaldoSistemaEfectivo = sistEfec,
                SaldoRealEfectivo = dto.SaldoRealEfectivo,
                DiferenciaEfectivo = dto.SaldoRealEfectivo - sistEfec,

                SaldoSistemaTransferencia = sistTrans,
                SaldoRealTransferencia = dto.SaldoRealTransferencia,
                DiferenciaTransferencia = dto.SaldoRealTransferencia - sistTrans,

                DiferenciaTotal = (dto.SaldoRealEfectivo - sistEfec) + (dto.SaldoRealTransferencia - sistTrans),
                Movimientos = pendientes
            };

            _context.CierresCaja.Add(cierre);
            await _context.SaveChangesAsync();

            return Ok(cierre);
        }
    }

    public class CierreDto
    {
        public decimal SaldoRealEfectivo { get; set; }
        public decimal SaldoRealTransferencia { get; set; }
        public string Responsable { get; set; } = "Sistema";
    }
}