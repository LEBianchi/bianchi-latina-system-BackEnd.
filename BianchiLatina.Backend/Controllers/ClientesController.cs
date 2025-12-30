using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.DTOs;
using BianchiLatina.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

        // 1. OBTENER TODOS (Con filtro opcional por nombre o DNI)
        [HttpGet]
        public async Task<IActionResult> GetClientes([FromQuery] string? busqueda)
        {
            var query = _context.Clientes.AsQueryable();

            if (!string.IsNullOrEmpty(busqueda))
            {
                query = query.Where(c => c.Nombre.Contains(busqueda) || c.Dni.Contains(busqueda));
            }

            var lista = await query.OrderBy(c => c.Nombre).ToListAsync();
            return Ok(lista);
        }

        // 2. OBTENER UNO POR DNI (Para buscar rápido en la venta)
        [HttpGet("buscar/{dni}")]
        public async Task<IActionResult> GetPorDni(string dni)
        {
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.Dni == dni);
            if (cliente == null) return NotFound("Cliente no encontrado");
            return Ok(cliente);
        }

        // 3. CREAR CLIENTE (CORREGIDO)
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] NuevoClienteDto dto)
        {
            // Validar que no exista el DNI
            if (await _context.Clientes.AnyAsync(c => c.Dni == dto.Dni))
            {
                return BadRequest(new { mensaje = "Ya existe un cliente con ese DNI." });
            }

            // FORZAMOS LA LECTURA DEL DATO LOCALIDAD
            string localidadFinal = dto.Localidad;

            // Si vino vacío o nulo, recién ahí ponemos Monteros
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
                // ✅ ESTA ERA LA LÍNEA QUE FALTABA:
                Localidad = localidadFinal
            };

            _context.Clientes.Add(nuevoCliente);
            await _context.SaveChangesAsync();

            // Devolvemos el cliente COMPLETO (con ID generado)
            return Ok(nuevoCliente);
        }

        // 4. EDITAR CLIENTE
        // 4. EDITAR CLIENTE (CORREGIDO PARA USAR DTO)
        [HttpPut("{id}")]
        public async Task<IActionResult> Editar(int id, [FromBody] NuevoClienteDto dto)
        {
            // 1. Buscamos al cliente original en la base de datos
            var clienteExistente = await _context.Clientes.FindAsync(id);

            if (clienteExistente == null) return NotFound("Cliente no encontrado");

            // 2. Validar que el DNI no pertenezca a OTRO cliente (excluyendo al actual)
            var existeDni = await _context.Clientes.AnyAsync(c => c.Dni == dto.Dni && c.Id != id);
            if (existeDni)
            {
                return BadRequest(new { mensaje = "Ese DNI ya pertenece a otro cliente." });
            }

            // 3. ACTUALIZAMOS SOLO LOS DATOS (Manual, campo por campo)
            // Esto es mucho más seguro porque no tocamos el ID ni las Ventas
            clienteExistente.Nombre = dto.Nombre;
            clienteExistente.Dni = dto.Dni;
            clienteExistente.Telefono = dto.Telefono;
            clienteExistente.Direccion = dto.Direccion;

            // Lógica de Localidad
            if (string.IsNullOrWhiteSpace(dto.Localidad))
            {
                clienteExistente.Localidad = "Monteros";
            }
            else
            {
                clienteExistente.Localidad = dto.Localidad;
            }

            // 4. Guardamos los cambios
            // No hace falta poner State = Modified, porque EF ya está rastreando a 'clienteExistente'
            await _context.SaveChangesAsync();

            return Ok(clienteExistente);
        }

        // 5. ELIMINAR (Solo si no tiene ventas)
        [HttpDelete("{id}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null) return NotFound();

            // Validar si tiene ventas asociadas
            bool tieneVentas = await _context.Ventas.AnyAsync(v => v.ClienteId == id);
            if (tieneVentas) return BadRequest(new { mensaje = "No se puede eliminar: El cliente tiene historial de compras." });

            _context.Clientes.Remove(cliente);
            await _context.SaveChangesAsync();
            return Ok();
        }

        // 6. ESTADO DE CUENTA (Para el Historial)
        [HttpGet("{id}/estado-cuenta")]
        public async Task<IActionResult> GetEstadoCuenta(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null) return NotFound("Cliente no encontrado");

            // Traemos todas las ventas del cliente con sus cuotas
            var ventas = await _context.Ventas
                .Include(v => v.Cuotas)
                .Where(v => v.ClienteId == id)
                .OrderByDescending(v => v.Fecha)
                .ToListAsync();

            // 1. Calcular Deuda Total (Suma de saldos de cuotas)
            decimal deudaTotal = ventas
                .SelectMany(v => v.Cuotas)
                .Where(c => c.MontoPagado < c.MontoCuota)
                .Sum(c => c.MontoCuota - c.MontoPagado);

            // 2. Calcular Total Comprado (Histórico)
            decimal totalComprado = ventas.Sum(v => v.TotalVenta);

            // 3. Calcular "Comportamiento" (Cuotas Vencidas históricas o actuales)
            int vecesAtrasado = ventas
                .SelectMany(v => v.Cuotas)
                .Count(c => c.Estado == "Vencida" || (c.FechaVencimiento < DateTime.Now && c.MontoPagado < c.MontoCuota));

            // 4. Última compra
            var ultimaCompra = ventas.FirstOrDefault()?.Fecha;

            return Ok(new
            {
                Cliente = cliente.Nombre,
                Dni = cliente.Dni,
                DeudaTotal = deudaTotal,
                TotalGastado = totalComprado,
                CantidadCompras = ventas.Count,
                VecesAtrasado = vecesAtrasado,
                UltimaFecha = ultimaCompra,
                Direccion = cliente.Direccion,
                Localidad = cliente.Localidad,
                // Mandamos las últimas 5 ventas para la tablita rápida
                UltimasVentas = ventas.Take(5).Select(v => new
                {
                    v.Id,
                    Fecha = v.Fecha,
                    Total = v.TotalVenta,
                    Tipo = v.TipoVenta, // Efectivo, Cuotas...
                    Estado = v.Cuotas.Any(c => c.MontoPagado < c.MontoCuota) ? "Pendiente" : "Pagado"
                })
            });
        }

        // 7. LISTA DE DEUDORES (Para la pantalla de Deudores)
        [HttpGet("deudores")]
        public async Task<IActionResult> GetDeudores()
        {
            // 1. Traemos los datos SIN ORDENAR desde la base de datos (SQL)
            // Esto evita el error de SQLite con los decimales
            var listaSinOrdenar = await _context.Clientes
                .Include(c => c.Ventas)
                .ThenInclude(v => v.Cuotas)
                .Where(c => c.Ventas.Any(v => v.Cuotas.Any(cuota => cuota.MontoPagado < cuota.MontoCuota)))
                .Select(c => new
                {
                    c.Id,
                    c.Nombre,
                    c.Telefono,
                    c.Direccion,
                    c.Localidad, // <--- Importante agregar esto también acá si lo querés mostrar en deudores
                    // Calculamos la deuda
                    DeudaTotal = c.Ventas.SelectMany(v => v.Cuotas)
                                         .Where(cuota => cuota.MontoPagado < cuota.MontoCuota)
                                         .Sum(cuota => cuota.MontoCuota - cuota.MontoPagado),
                    // Contamos vencidas
                    CuotasVencidas = c.Ventas.SelectMany(v => v.Cuotas)
                                             .Count(cuota => cuota.FechaVencimiento < DateTime.Now && cuota.MontoPagado < cuota.MontoCuota)
                })
                .ToListAsync(); // <--- ACÁ EJECUTAMOS LA CONSULTA Y TRAEMOS LOS DATOS A MEMORIA

            // 2. Ahora ordenamos en memoria (C# sí sabe ordenar decimales perfecto)
            var deudores = listaSinOrdenar
                .OrderByDescending(x => x.CuotasVencidas) // Primero los más complicados
                .ThenByDescending(x => x.DeudaTotal)      // Después los que deben más plata
                .ToList();

            return Ok(deudores);
        }
    }
}