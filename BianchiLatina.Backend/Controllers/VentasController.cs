using BianchiLatina.Backend.DTOs;
using BianchiLatina.Backend.Services;
using BianchiLatina.Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BianchiLatina.Backend.Controllers
{
    [ApiController]
    [Route("api/ventas")]
    public class VentasController : ControllerBase
    {
        private readonly VentaService _service;
        private readonly AppDbContext _context;

        public VentasController(VentaService service, AppDbContext context)
        {
            _service = service;
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> CrearVenta([FromBody] NuevaVentaDto dto)
        {
            try
            {
                var ventaCreada = await _service.CrearVenta(dto);
                return Ok(new
                {
                    mensaje = "Venta registrada con éxito",
                    id = ventaCreada.Id,
                    total = ventaCreada.TotalVenta
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // --- CORRECCIÓN EN EL DASHBOARD ---
        // GET: api/ventas
        // GET: api/ventas (VERSIÓN BLINDADA CONTRA ERRORES)
        [HttpGet]
        public async Task<IActionResult> GetVentas()
        {
            var ventas = await _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Cuotas)
                .OrderByDescending(v => v.Fecha)
                .Select(v => new
                {
                    v.Id,
                    Fecha = v.Fecha,

                    // --- AQUÍ ESTABA EL PELIGRO: AGREGAMOS PROTECCIÓN (v.Cliente ? ...) ---
                    Cliente = v.Cliente != null ? v.Cliente.Nombre : "Cliente Eliminado",
                    Localidad = v.Cliente != null ? v.Cliente.Localidad : "-",
                    Direccion = v.Cliente != null ? v.Cliente.Direccion : "-",
                    // ---------------------------------------------------------------------

                    Responsable = v.Responsable,

                    Tipo = v.TipoVenta,
                    Total = v.TotalVenta,

                    Saldo = v.TipoVenta == "Efectivo" ? 0 : v.Cuotas.Sum(c => c.MontoCuota - c.MontoPagado),
                    Pagado = v.TipoVenta == "Efectivo" ? v.TotalVenta : (v.TotalVenta - v.Cuotas.Sum(c => c.MontoCuota - c.MontoPagado)),

                    Estado = v.TipoVenta == "Efectivo" ? "Completado" :
                             (v.Cuotas.Any(c => c.FechaVencimiento < DateTime.Today && c.MontoPagado < c.MontoCuota) ? "Atrasado" : "Al día"),

                    ListaCuotas = v.Cuotas.Select(c => new {
                        c.FechaVencimiento,
                        c.MontoCuota,
                        c.MontoPagado,
                        SaldoCuota = c.MontoCuota - c.MontoPagado
                    }).ToList()
                })
                .ToListAsync();

            return Ok(ventas);
        }

        // --- CORRECCIÓN EN EL DETALLE (MODAL) ---
        [HttpGet("{id}")]
        public async Task<IActionResult> GetVentaDetalle(int id)
        {
            var v = await _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Detalles).ThenInclude(d => d.Producto)
                .Include(v => v.Cuotas)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (v == null) return NotFound();

            int cuotasAtrasadas = 0;

            // Calculamos la deuda real sumando solo lo que falta de las cuotas
            decimal deudaDeCuotas = 0;

            foreach (var c in v.Cuotas)
            {
                if (c.FechaVencimiento < DateTime.Today && c.MontoPagado < c.MontoCuota)
                    cuotasAtrasadas++;

                // Sumamos deuda
                deudaDeCuotas += (c.MontoCuota - c.MontoPagado);
            }

            // Si es Efectivo, saldo 0. Si es Cuotas, es la suma de los saldos de las cuotas.
            decimal saldoRestante = v.TipoVenta == "Efectivo" ? 0 : deudaDeCuotas;

            // Lo pagado es el Total - Lo que se debe. (Esto incluye implícitamente el Anticipo)
            decimal totalPagado = v.TotalVenta - saldoRestante;

            var resultado = new
            {
                Cabecera = new
                {
                    v.Id,
                    Fecha = v.Fecha,
                    ClienteNombre = v.Cliente.Nombre,
                    ClienteDni = v.Cliente.Dni,
                    ClienteTel = v.Cliente.Telefono,
                    ClienteDir = v.Cliente.Direccion,
                    v.TipoVenta,
                    v.TotalVenta
                },
                Finanzas = new
                {
                    TotalPagado = totalPagado, // <--- AHORA SÍ VA A DAR BIEN
                    SaldoRestante = saldoRestante, // <--- AHORA SÍ VA A RESTAR EL ANTICIPO
                    PorcentajePagado = (totalPagado / v.TotalVenta) * 100,
                    EstadoActual = cuotasAtrasadas > 0 ? "Moroso" : (saldoRestante > 0 ? "Pagando" : "Finalizada"),
                    CuotasVencidas = cuotasAtrasadas
                },
                Items = v.Detalles.Select(d => new {
                    d.Producto.Nombre,
                    d.Cantidad,
                    d.PrecioUnitario,
                    Subtotal = d.Cantidad * d.PrecioUnitario
                }),
                PlanCuotas = v.Cuotas.Select(c => new {
                    c.Id,
                    c.NumeroCuota,
                    c.FechaVencimiento,
                    c.MontoCuota,
                    c.MontoPagado,
                    Estado = c.MontoPagado >= c.MontoCuota ? "Pagada" : (c.FechaVencimiento < DateTime.Today ? "Vencida" : "Pendiente")
                }).OrderBy(c => c.NumeroCuota)
            };

            return Ok(resultado);
        }
    }
}