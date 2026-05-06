using BianchiLatina.Backend.DTOs;
using BianchiLatina.Backend.Services;
using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.Models;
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
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var ventaCreada = await _service.CrearVenta(dto);

                decimal montoAIngresar = 0;
                if (dto.MetodoPago == "Efectivo") montoAIngresar = ventaCreada.TotalVenta;

                if (montoAIngresar > 0)
                {
                    int cajaDestino = dto.NumeroCaja == 0 ? 1 : dto.NumeroCaja;
                    var movimientoCaja = new MovimientoCaja
                    {
                        FechaHora = DateTime.Now,
                        Tipo = "Ingreso",
                        Concepto = $"Venta #{ventaCreada.Id} - Contado",
                        Monto = montoAIngresar,
                        MedioPago = "Efectivo",
                        Responsable = dto.Responsable ?? "Sistema",
                        NumeroCaja = cajaDestino
                    };
                    _context.MovimientosCaja.Add(movimientoCaja);
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();
                return Ok(new { mensaje = "Venta registrada con éxito", id = ventaCreada.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetVentas()
        {
            // Traemos todo a memoria primero para que EF Core no llore con las fechas
            var ventasDb = await _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Cuotas)
                .OrderByDescending(v => v.Fecha)
                .ToListAsync();

            var ventas = ventasDb.Select(v => {
                decimal saldoRestante = 0;
                bool atrasado = false;

                if (v.TipoVenta != "Efectivo")
                {
                    foreach (var c in v.Cuotas)
                    {
                        decimal recargo = 0;
                        // Si pasaron 7 o más días...
                        if (c.MontoPagado < c.MontoCuota && c.FechaVencimiento.AddDays(7) <= DateTime.Today)
                        {
                            int semanasAtraso = (int)Math.Floor((DateTime.Today - c.FechaVencimiento).TotalDays / 7);
                            recargo = c.MontoCuota * (v.InteresSemanal / 100m) * semanasAtraso;
                        }

                        decimal exigible = c.MontoCuota + recargo;
                        saldoRestante += (exigible - c.MontoPagado);

                        if (c.FechaVencimiento < DateTime.Today && c.MontoPagado < exigible) atrasado = true;
                    }
                }

                return new
                {
                    v.Id,
                    Fecha = v.Fecha,
                    Cliente = v.Cliente != null ? v.Cliente.Nombre : "Cliente Eliminado",
                    Tipo = v.TipoVenta,
                    Total = v.TotalVenta,
                    Saldo = saldoRestante,
                    Estado = v.TipoVenta == "Efectivo" ? "Completado" : (atrasado ? "Atrasado" : "Al día")
                };
            });

            return Ok(ventas);
        }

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
            decimal deudaDeCuotas = 0;

            var planCuotas = v.Cuotas.Select(c => {
                decimal recargo = 0;

                // MÁGIA: Cálculo de atraso en vivo
                if (c.MontoPagado < c.MontoCuota && c.FechaVencimiento.AddDays(7) <= DateTime.Today)
                {
                    int semanasAtraso = (int)Math.Floor((DateTime.Today - c.FechaVencimiento).TotalDays / 7);
                    recargo = c.MontoCuota * (v.InteresSemanal / 100m) * semanasAtraso;
                }

                decimal montoTotalExigible = c.MontoCuota + recargo;

                if (c.FechaVencimiento < DateTime.Today && c.MontoPagado < montoTotalExigible)
                    cuotasAtrasadas++;

                deudaDeCuotas += (montoTotalExigible - c.MontoPagado);

                return new
                {
                    c.Id,
                    c.NumeroCuota,
                    c.FechaVencimiento,
                    MontoBase = c.MontoCuota,
                    Recargo = recargo, // <-- Mandamos el recargo por separado para mostrarlo
                    MontoCuota = montoTotalExigible, // Total con recargo incluido
                    c.MontoPagado,
                    Estado = c.MontoPagado >= montoTotalExigible ? "Pagada" : (c.FechaVencimiento < DateTime.Today ? "Vencida" : "Pendiente")
                };
            }).OrderBy(c => c.NumeroCuota).ToList();

            decimal saldoRestante = v.TipoVenta == "Efectivo" ? 0 : deudaDeCuotas;
            decimal totalPagado = v.Cuotas.Sum(c => c.MontoPagado); // Cuanto pagó realmente

            // Si el total con intereses es mayor al original, el total histórico de la venta sube
            decimal totalOperacionReal = v.TipoVenta == "Efectivo" ? v.TotalVenta : (totalPagado + saldoRestante);

            var resultado = new
            {
                Cabecera = new
                {
                    v.Id,
                    Fecha = v.Fecha,
                    ClienteNombre = v.Cliente != null ? v.Cliente.Nombre : "Consumidor Final",
                    ClienteDni = v.Cliente != null ? v.Cliente.Dni : "-",
                    ClienteDir = v.Cliente != null ? v.Cliente.Direccion : "-",
                    v.TipoVenta,
                    TotalVenta = totalOperacionReal, // Total ajustado
                    v.InteresSemanal // <-- Mandamos el % para el ticket
                },
                Finanzas = new { TotalPagado = totalPagado, SaldoRestante = saldoRestante, CuotasVencidas = cuotasAtrasadas },
                Items = v.Detalles.Select(d => new { d.NombreProducto, d.Cantidad, d.PrecioUnitario, d.Subtotal }),
                PlanCuotas = planCuotas
            };

            return Ok(resultado);
        }
    }
}