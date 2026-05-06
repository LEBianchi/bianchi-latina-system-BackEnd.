using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.DTOs;
using BianchiLatina.Backend.Models;
using BianchiLatina.Backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BianchiLatina.Backend.Controllers
{
    [ApiController]
    [Route("api/productos")]
    public class ProductosController : ControllerBase
    {
        private readonly ProductoService _service;
        private readonly AppDbContext _context;

        public ProductosController(ProductoService service, AppDbContext context)
        {
            _service = service;
            _context = context;
        }

        // GET: Obtener todos (CORREGIDO PARA TRAER TODO)
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            // Usamos _context directo para proyectar los nombres exactos que quiere el frontend
            var productos = await _context.Productos
                .Select(p => new
                {
                    p.Id,
                    p.Nombre,
                    p.Descripcion,
                    p.Categoria,

                    // ACÁ ESTÁ LA MAGIA: Renombramos para que el front entienda
                    Costo = p.PrecioCosto,      // El front espera 'costo'
                    Precio = p.PrecioVenta,     // El front espera 'precio'
                    Stock = p.StockActual,      // El front espera 'stock'

                    p.Activo
                })
                .ToListAsync();

            return Ok(productos);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var prod = await _service.ObtenerPorId(id);
            if (prod == null) return NotFound();
            return Ok(prod);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CrearEditarProductoDto dto)
        {
            try
            {
                var creado = await _service.Crear(dto);
                return CreatedAtAction(nameof(GetById), new { id = creado.Id }, creado);
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] CrearEditarProductoDto dto)
        {
            try
            {
                await _service.Actualizar(id, dto);
                return Ok(new { mensaje = "Producto actualizado correctamente", id = id });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _service.Eliminar(id);
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // POST: Sumar Stock
        [HttpPost("{id}/sumar-stock")]
        public async Task<IActionResult> SumarStock(int id, [FromBody] int cantidad)
        {
            if (cantidad <= 0) return BadRequest("La cantidad debe ser mayor a 0");

            var producto = await _context.Productos.FindAsync(id);
            if (producto == null) return NotFound("Producto no encontrado");

            // 1. ACTUALIZAR STOCK
            producto.StockActual += cantidad;

            // 2. GENERAR MOVIMIENTO DE CAJA AUTOMÁTICO
            // Calculamos cuánto gastamos en esta compra
            decimal totalGasto = producto.PrecioCosto * cantidad;

            // Solo registramos el gasto si el producto tiene costo cargado y el total es mayor a 0
            if (totalGasto > 0)
            {
                var movimientoCompra = new MovimientoCaja
                {
                    FechaHora = DateTime.Now,
                    Tipo = "Egreso", // Es plata que sale para comprar mercadería
                    Concepto = $"Compra Stock: {producto.Nombre} (x{cantidad})",
                    Monto = totalGasto,
                    Responsable = "Sistema / Compras", // Lo marcamos automático
                    MedioPago = "Efectivo"
                };

                _context.MovimientosCaja.Add(movimientoCompra);
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = totalGasto > 0
                    ? $"Stock sumado y Gasto de ${totalGasto:N0} registrado en Caja."
                    : "Stock sumado (Sin costo registrado).",
                nuevoStock = producto.StockActual,
                nombre = producto.Nombre
            });
        }
    }
}
