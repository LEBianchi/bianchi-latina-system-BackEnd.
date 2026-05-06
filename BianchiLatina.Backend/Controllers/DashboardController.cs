using BianchiLatina.Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BianchiLatina.Backend.Controllers
{
    [ApiController]
    [Route("api/dashboard")]
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("resumen")]
        public async Task<IActionResult> GetResumen([FromQuery] string periodo = "todo")
        {
            var hoy = DateTime.Today;
            DateTime fechaInicio = DateTime.MinValue; // Para ventas/caja (Pasado)
            DateTime fechaFin = DateTime.MaxValue;    // Para deuda (Vencimientos futuros)

            // 1. CONFIGURAMOS LAS FECHAS SEGÚN EL FILTRO
            switch (periodo.ToLower())
            {
                case "hoy":
                    fechaInicio = hoy;
                    fechaFin = hoy.AddDays(1).AddTicks(-1); // Final del día
                    break;
                case "semana":
                    fechaInicio = hoy.AddDays(-7); // Ventas de la última semana
                    fechaFin = hoy.AddDays(7);     // Vencimientos de la próxima semana
                    break;
                case "30dias":
                    fechaInicio = hoy.AddDays(-30);
                    fechaFin = hoy.AddDays(30);
                    break;
                case "todo":
                default:
                    fechaInicio = DateTime.MinValue;
                    fechaFin = DateTime.MaxValue;
                    break;
            }

            // 2. VENTAS (Miramos lo facturado en el periodo seleccionado)
            // Si es "todo", trae el histórico. Si es "hoy", solo las de hoy.
            var ventasPeriodo = await _context.Ventas
                .Where(v => v.Fecha >= fechaInicio && (periodo == "hoy" ? v.Fecha <= fechaFin : true))
                .SumAsync(v => v.TotalVenta);

            // 3. SALDO CAJA (Lo que entró en el periodo seleccionado)
            var ingresos = await _context.MovimientosCaja
                .Where(m => m.FechaHora >= fechaInicio && (periodo == "hoy" ? m.FechaHora <= fechaFin : true) && m.Tipo == "Ingreso")
                .SumAsync(m => m.Monto);

            var egresos = await _context.MovimientosCaja
                .Where(m => m.FechaHora >= fechaInicio && (periodo == "hoy" ? m.FechaHora <= fechaFin : true) && m.Tipo == "Egreso")
                .SumAsync(m => m.Monto);

            var saldoCaja = ingresos - egresos;

            // 4. POR COBRAR (DEUDA) - ACÁ ESTÁ EL CAMBIO CLAVE
            // Filtramos las cuotas que VENCEN en el rango seleccionado
            // Si es "todo", muestra TODA la deuda histórica.
            // Si es "hoy", muestra solo lo que tenés que cobrar hoy.

            var queryDeuda = _context.Cuotas.Where(c => c.MontoPagado < c.MontoCuota);

            if (periodo != "todo")
            {
                // Si NO es "todo", filtramos por fecha de vencimiento.
                // Ejemplo: Hoy mostramos lo que vence hoy.
                // Semana: Lo que vence en estos dias.
                queryDeuda = queryDeuda.Where(c => c.FechaVencimiento >= hoy && c.FechaVencimiento <= fechaFin);
            }

            var deudaPeriodo = await queryDeuda.SumAsync(c => c.MontoCuota - c.MontoPagado);

            // Cantidad de ventas (solo estadística)
            var cantidadVentas = await _context.Ventas
                .Where(v => v.Fecha >= fechaInicio)
                .CountAsync();

            return Ok(new
            {
                VentasHoy = ventasPeriodo,  // Ahora respeta el filtro
                SaldoCajaHoy = saldoCaja,   // Ahora respeta el filtro
                PorCobrar = deudaPeriodo,   // ¡AHORA SÍ! Muestra lo que vence en el filtro
                CantidadVentas = cantidadVentas
            });
        }
    }
}