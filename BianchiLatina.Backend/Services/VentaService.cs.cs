using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.DTOs;
using BianchiLatina.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace BianchiLatina.Backend.Services
{
    public class VentaService
    {
        private readonly AppDbContext _context;

        public VentaService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Venta>> ObtenerTodas()
        {
            return await _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Detalles)
                .Include(v => v.Cuotas)
                .OrderByDescending(v => v.Fecha)
                .ToListAsync();
        }

        public async Task<Venta?> ObtenerPorId(int id)
        {
            return await _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Detalles)
                .Include(v => v.Cuotas)
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task<Venta> CrearVenta(NuevaVentaDto dto)
        {
            // 1. Validar Cliente
            var cliente = await _context.Clientes.FindAsync(dto.ClienteId);
            if (cliente == null) throw new Exception("Cliente no encontrado");

            // 2. Procesar Items y Calcular Total
            decimal totalBruto = 0;
            var detallesEntidad = new List<DetalleVenta>();

            foreach (var itemDto in dto.Items)
            {
                var producto = await _context.Productos.FindAsync(itemDto.ProductoId);
                if (producto == null) throw new Exception($"Producto {itemDto.ProductoId} no existe");

                // Validamos usando StockActual (nombre correcto del modelo)
                if (producto.StockActual < itemDto.Cantidad)
                    throw new Exception($"Stock insuficiente para {producto.Nombre}. Disponibles: {producto.StockActual}");

                // Descontamos Stock
                producto.StockActual -= itemDto.Cantidad;

                // Calculamos subtotal
                decimal subtotal = producto.PrecioVenta * itemDto.Cantidad;
                totalBruto += subtotal;

                // Creamos el detalle (AHORA SÍ FUNCIONA PORQUE AGREGAMOS LAS PROPIEDADES AL MODELO)
                detallesEntidad.Add(new DetalleVenta
                {
                    ProductoId = producto.Id,
                    NombreProducto = producto.Nombre, // <--- Ahora existe en DetalleVenta
                    Cantidad = itemDto.Cantidad,
                    PrecioUnitario = producto.PrecioVenta,
                    Subtotal = subtotal               // <--- Ahora existe en DetalleVenta
                });
            }

            // 3. Aplicar Descuento
            decimal montoDescuento = totalBruto * (dto.PorcentajeDescuento / 100);
            decimal totalFinal = totalBruto - montoDescuento;

            // 4. Crear Cabecera de Venta
            var venta = new Venta
            {
                ClienteId = dto.ClienteId,
                Fecha = DateTime.Now,
                TipoVenta = dto.MetodoPago,
                TotalVenta = totalFinal,
                Responsable = string.IsNullOrEmpty(dto.Responsable) ? "Mostrador" : dto.Responsable,
                InteresSemanal = dto.InteresSemanal, // <--- LÍNEA NUEVA
                Detalles = detallesEntidad,
                Cuotas = new List<Cuota>()
            };

            // 5. Generar Cuotas (Solo si es venta financiada)
            if (dto.MetodoPago == "Cuotas")
            {
                // Ajuste de precio final para cuotas (Interés o precio manual)
                decimal saldoAFinanciar = (dto.MontoCuotaManual * dto.CantidadCuotas);
                venta.TotalVenta = saldoAFinanciar + dto.EntregaInicial;

                DateTime fechaVencimiento = DateTime.Now;

                // Ajustar al día de cobro (simple, +7 días desde hoy)
                fechaVencimiento = fechaVencimiento.AddDays(7);                 

                for (int i = 1; i <= dto.CantidadCuotas; i++)
                {
                    venta.Cuotas.Add(new Cuota
                    {
                        NumeroCuota = i,
                        FechaVencimiento = fechaVencimiento,
                        MontoCuota = dto.MontoCuotaManual,
                        MontoPagado = 0,
                        Estado = "Pendiente" // <--- Ahora existe en Cuota
                    });

                    fechaVencimiento = fechaVencimiento.AddDays(7); // Semanal
                }
            }

            // Guardamos la venta
            _context.Ventas.Add(venta);
            await _context.SaveChangesAsync();

            // 6. REGISTRAR MOVIMIENTO EN CAJA

            // CASO A: Contado (Efectivo, Tarjeta, Transferencia)
            if (dto.MetodoPago != "Cuotas")
            {
                var movimiento = new MovimientoCaja
                {
                    FechaHora = DateTime.Now,
                    Tipo = "Ingreso",
                    Concepto = $"Venta {dto.MetodoPago} #{venta.Id} - {cliente.Nombre}",
                    Monto = venta.TotalVenta,
                    Responsable = venta.Responsable,
                    MedioPago = dto.MetodoPago
                };
                _context.MovimientosCaja.Add(movimiento);
            }
            // CASO B: Entrega inicial de Cuotas
            else if (dto.EntregaInicial > 0)
            {
                var movimiento = new MovimientoCaja
                {
                    FechaHora = DateTime.Now,
                    Tipo = "Ingreso",
                    Concepto = $"Entrega Inicial Venta #{venta.Id} - {cliente.Nombre}",
                    Monto = dto.EntregaInicial,
                    Responsable = venta.Responsable,

                    // 👇 ACÁ ESTÁ EL CAMBIO MAGISTRAL
                    MedioPago = string.IsNullOrEmpty(dto.MedioPagoEntrega) ? "Efectivo" : dto.MedioPagoEntrega
                };
                _context.MovimientosCaja.Add(movimiento);
            }

            await _context.SaveChangesAsync();

            return venta;
        }
    }
}