using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.DTOs;
using BianchiLatina.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace BianchiLatina.Backend.Controllers
{
    [ApiController]
    [Route("api/clientes")]
    public class ClientesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ClientesController(AppDbContext context)
        {
            _context = context;
        }

        // 1. OBTENER TODOS (AHORA CON INTELIGENCIA DE RIESGO Y DEUDAS) 🧠
        [HttpGet]
        public async Task<IActionResult> GetClientes([FromQuery] string? busqueda)
        {
            var clientesQuery = _context.Clientes.AsQueryable();

            if (!string.IsNullOrEmpty(busqueda))
            {
                clientesQuery = clientesQuery.Where(c => c.Nombre.Contains(busqueda) || c.Dni.Contains(busqueda));
            }

            var clientes = await clientesQuery.OrderBy(c => c.Nombre).ToListAsync();
            var clienteIds = clientes.Select(c => c.Id).ToList();

            // Traemos todas las cuotas de estos clientes para hacer la matemática en memoria rápido
            var cuotas = await _context.Set<Cuota>()
                .Include(c => c.Venta)
                .Where(c => clienteIds.Contains(c.Venta.ClienteId))
                .ToListAsync();

            var hoy = DateTime.Today;

            var lista = clientes.Select(c => {
                var cuotasDelCliente = cuotas.Where(cu => cu.Venta.ClienteId == c.Id).ToList();

                // Calculamos Deuda Activa (solo cuotas VENCIDAS e impagas)
                decimal deudaActiva = cuotasDelCliente
                    .Where(cu => cu.MontoPagado < cu.MontoCuota && cu.FechaVencimiento.Date < hoy)
                    .Sum(cu => cu.MontoCuota - cu.MontoPagado);

                // Calculamos el historial de "Mala conducta"
                // 1. Cuotas vencidas hoy no pagadas.
                // 2. Cuotas que se pagaron, pero la fecha de pago fue mayor a la de vencimiento.
                int atrasos = cuotasDelCliente
                    .Count(cu =>
                        (cu.MontoPagado < cu.MontoCuota && cu.FechaVencimiento.Date < hoy) ||
                        (cu.FechaPago.HasValue && cu.FechaPago.Value.Date > cu.FechaVencimiento.Date)
                    );

                return new
                {
                    c.Id,
                    c.Nombre,
                    c.Dni,
                    c.Telefono,
                    c.Direccion,
                    c.Localidad,
                    Deuda = deudaActiva, // <--- Viaja al Front para Bloquear
                    HistorialAtrasos = atrasos // <--- Viaja al Front para Alerta de Riesgo
                };
            });

            return Ok(lista);
        }

        // 2. OBTENER UNO POR DNI
        [HttpGet("buscar/{dni}")]
        public async Task<IActionResult> GetPorDni(string dni)
        {
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.Dni == dni);
            if (cliente == null) return NotFound("Cliente no encontrado");
            return Ok(cliente);
        }

        // 3. CREAR CLIENTE
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] NuevoClienteDto dto)
        {
            if (await _context.Clientes.AnyAsync(c => c.Dni == dto.Dni))
            {
                return BadRequest(new { mensaje = "Ya existe un cliente con ese DNI." });
            }

            string localidadFinal = dto.Localidad;
            if (string.IsNullOrWhiteSpace(localidadFinal))
            {
                localidadFinal = "Monteros";
            }

            var nuevoCliente = new Cliente
            {
                Nombre = dto.Nombre,
                Dni = dto.Dni,
                Telefono = dto.Telefono,
                Direccion = dto.Direccion,
                Localidad = localidadFinal
            };

            _context.Clientes.Add(nuevoCliente);
            await _context.SaveChangesAsync();

            return Ok(nuevoCliente);
        }

        // 4. EDITAR CLIENTE
        [HttpPut("{id}")]
        public async Task<IActionResult> Editar(int id, [FromBody] NuevoClienteDto dto)
        {
            var clienteExistente = await _context.Clientes.FindAsync(id);

            if (clienteExistente == null) return NotFound("Cliente no encontrado");

            var existeDni = await _context.Clientes.AnyAsync(c => c.Dni == dto.Dni && c.Id != id);
            if (existeDni)
            {
                return BadRequest(new { mensaje = "Ese DNI ya pertenece a otro cliente." });
            }

            clienteExistente.Nombre = dto.Nombre;
            clienteExistente.Dni = dto.Dni;
            clienteExistente.Telefono = dto.Telefono;
            clienteExistente.Direccion = dto.Direccion;

            if (string.IsNullOrWhiteSpace(dto.Localidad))
            {
                clienteExistente.Localidad = "Monteros";
            }
            else
            {
                clienteExistente.Localidad = dto.Localidad;
            }

            await _context.SaveChangesAsync();
            return Ok(clienteExistente);
        }

        // 5. ELIMINAR
        [HttpDelete("{id}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null) return NotFound();

            bool tieneVentas = await _context.Ventas.AnyAsync(v => v.ClienteId == id);
            if (tieneVentas) return BadRequest(new { mensaje = "No se puede eliminar: El cliente tiene historial de compras." });

            _context.Clientes.Remove(cliente);
            await _context.SaveChangesAsync();
            return Ok();
        }

        // 6. ESTADO DE CUENTA
        [HttpGet("{id}/estado-cuenta")]
        public async Task<IActionResult> GetEstadoCuenta(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null) return NotFound("Cliente no encontrado");

            var ventas = await _context.Ventas
                .Include(v => v.Cuotas)
                .Where(v => v.ClienteId == id)
                .OrderByDescending(v => v.Fecha)
                .ToListAsync();

            decimal deudaTotal = ventas
                .SelectMany(v => v.Cuotas)
                .Where(c => c.MontoPagado < c.MontoCuota)
                .Sum(c => c.MontoCuota - c.MontoPagado);

            decimal totalComprado = ventas.Sum(v => v.TotalVenta);

            var hoy = DateTime.Today;

            // 👇 ACÁ ESTÁ LA MAGIA ARREGLADA (Historial Implacable)
            int vecesAtrasado = ventas
                .SelectMany(v => v.Cuotas)
                .Count(c =>
                    (c.MontoPagado < c.MontoCuota && c.FechaVencimiento.Date < hoy) || // Atraso actual
                    (c.FechaPago.HasValue && c.FechaPago.Value.Date > c.FechaVencimiento.Date) // Pagado, pero fuera de término
                );
            // --------------------------------------------------------

            var ultimaCompra = ventas.FirstOrDefault()?.Fecha;

            return Ok(new
            {
                Cliente = cliente.Nombre,
                Dni = cliente.Dni,
                DeudaTotal = deudaTotal,
                TotalGastado = totalComprado,
                CantidadCompras = ventas.Count,
                VecesAtrasado = vecesAtrasado, // Ahora este número nunca baja
                UltimaFecha = ultimaCompra,
                Direccion = cliente.Direccion,
                Localidad = cliente.Localidad,
                UltimasVentas = ventas.Take(5).Select(v => new
                {
                    v.Id,
                    Fecha = v.Fecha,
                    Total = v.TotalVenta,
                    Tipo = v.TipoVenta,
                    Estado = v.Cuotas.Any(c => c.MontoPagado < c.MontoCuota) ? "Pendiente" : "Pagado"
                })
            });
        }

        // 7. LISTA DE DEUDORES
        [HttpGet("deudores")]
        public async Task<IActionResult> GetDeudores()
        {
            var hoy = DateTime.Now;

            var cuotasVencidas = await _context.Set<Cuota>()
                .Include(c => c.Venta)
                .ThenInclude(v => v.Cliente)
                .Where(c => c.FechaVencimiento < hoy && c.MontoPagado < c.MontoCuota)
                .ToListAsync();

            var deudores = cuotasVencidas
                .GroupBy(c => c.Venta.Cliente)
                .Select(grupo => new
                {
                    grupo.Key.Id,
                    grupo.Key.Nombre,
                    grupo.Key.Telefono,
                    grupo.Key.Direccion,
                    grupo.Key.Localidad,
                    DeudaTotal = grupo.Sum(x => x.MontoCuota - x.MontoPagado),
                    CuotasVencidas = grupo.Count()
                })
                .OrderByDescending(x => x.CuotasVencidas)
                .ToList();

            return Ok(deudores);
        }
    }
}