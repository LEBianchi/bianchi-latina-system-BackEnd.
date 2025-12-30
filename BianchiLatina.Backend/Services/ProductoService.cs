using Microsoft.EntityFrameworkCore;
using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.Models;
using BianchiLatina.Backend.DTOs; 

namespace BianchiLatina.Backend.Services
{
    public class ProductoService
    {
        private readonly AppDbContext _context;

        public ProductoService(AppDbContext context)
        {
            _context = context;
        }

        // 1. Obtener Todos (Optimizada con AsNoTracking para lectura rápida)
        public async Task<List<Producto>> ObtenerTodos()
        {
            return await _context.Productos
                .AsNoTracking() // Clave: No rastrea cambios, ocupa menos memoria
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }

        // 2. Obtener Uno
        public async Task<Producto?> ObtenerPorId(int id)
        {
            return await _context.Productos
                .FirstOrDefaultAsync(p => p.Id == id && p.Activo);
        }

        // 3. Crear (Validando que no exista el nombre)
        public async Task<Producto> Crear(CrearEditarProductoDto dto)
        {
            
            bool existe = await _context.Productos
                .AnyAsync(p => p.Nombre.ToLower() == dto.Nombre.ToLower() && p.Activo);

            if (existe) throw new Exception("Ya existe un producto con ese nombre.");

            var nuevo = new Producto
            {
                Nombre = dto.Nombre,
                Descripcion = dto.Descripcion,
                Categoria = dto.Categoria,
                PrecioCosto = dto.PrecioCosto,
                PrecioVenta = dto.PrecioVenta,
                StockActual = dto.StockActual,
                Activo = true
            };

            _context.Productos.Add(nuevo);
            await _context.SaveChangesAsync();
            return nuevo;
        }

        // 4. Editar
        public async Task Actualizar(int id, CrearEditarProductoDto dto)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto == null || !producto.Activo)
                throw new Exception("Producto no encontrado");

            producto.Nombre = dto.Nombre;
            producto.Descripcion = dto.Descripcion;
            producto.Categoria = dto.Categoria;
            producto.PrecioCosto = dto.PrecioCosto;
            producto.PrecioVenta = dto.PrecioVenta;
            producto.StockActual = dto.StockActual;

            await _context.SaveChangesAsync();
        }

        // 5. Borrado Lógico
        public async Task Eliminar(int id)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto != null)
            {
                producto.Activo = false; // Lo apagamos
                await _context.SaveChangesAsync();
            }
        }
    }
}