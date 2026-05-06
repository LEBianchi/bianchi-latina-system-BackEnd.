using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BianchiLatina.Backend.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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

        // ==========================================
        //  1. OBTENER MOVIMIENTOS (FILTRADO POR CAJA)
        // ==========================================
        [HttpGet("movimientos")]
        public async Task<IActionResult> GetMovimientos([FromQuery] string periodo = "hoy", [FromQuery] int nroCaja = 1)
        {
            var query = _context.MovimientosCaja.Where(m => m.NumeroCaja == nroCaja);
            var hoy = DateTime.Today;

            if (periodo == "hoy") query = query.Where(m => m.FechaHora >= hoy);
            else if (periodo == "mes") query = query.Where(m => m.FechaHora >= new DateTime(hoy.Year, hoy.Month, 1));

            var movimientos = await query.OrderByDescending(m => m.FechaHora).ToListAsync();

            // Calculamos saldo (Ingreso - Egreso) ignorando mayúsculas
            var saldoTotal = movimientos
                .Where(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase)).Sum(m => m.Monto)
                - movimientos
                .Where(m => m.Tipo.Equals("Egreso", StringComparison.OrdinalIgnoreCase)).Sum(m => m.Monto);

            return Ok(new { movimientos, saldoTotal });
        }

        // ==========================================
        //  2. NUEVO MOVIMIENTO
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> NuevoMovimiento([FromBody] MovimientoCaja mov)
        {
            if (mov.Monto <= 0) return BadRequest("Monto inválido");
            if (mov.NumeroCaja == 0) mov.NumeroCaja = 1;
            mov.FechaHora = DateTime.Now;
            _context.MovimientosCaja.Add(mov);
            await _context.SaveChangesAsync();
            return Ok(mov);
        }

        // ==========================================
        //  3. ESTADO ACTUAL (PARA EL DASHBOARD - UNA SOLA CAJA)
        // ==========================================
        [HttpGet("estado-actual")]
        public async Task<IActionResult> GetEstadoActual([FromQuery] int nroCaja = 1)
        {
            var pendientes = await _context.MovimientosCaja
                .Where(m => m.CierreId == null && m.NumeroCaja == nroCaja)
                .ToListAsync();

            // Lógica robusta de suma (Ingreso - Egreso)
            decimal sistEfectivo = pendientes
                .Where(m => (m.MedioPago == null || m.MedioPago.ToLower().Contains("efectivo")))
                .Sum(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase) ? m.Monto : -m.Monto);

            decimal sistTransf = pendientes
                .Where(m => (m.MedioPago != null && !m.MedioPago.ToLower().Contains("efectivo")))
                .Sum(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase) ? m.Monto : -m.Monto);

            return Ok(new
            {
                saldoSistemaEfectivo = sistEfectivo,
                saldoSistemaTransferencia = sistTransf,
                cantidadMovimientos = pendientes.Count
            });
        }

        // ==========================================
        //  4. ESTADO GLOBAL (PARA EL MODAL DE CIERRE - TODAS LAS CAJAS)
        // ==========================================
        [HttpGet("estado-global")]
        public async Task<IActionResult> GetEstadoGlobal()
        {
            var pendientes = await _context.MovimientosCaja
                .Where(m => m.CierreId == null)
                .ToListAsync();

            // Helper local para sumar
            decimal CalcularSaldo(List<MovimientoCaja> movs, bool esEfectivo)
            {
                var filtrados = esEfectivo
                    ? movs.Where(m => m.MedioPago == null || m.MedioPago.ToLower().Contains("efectivo"))
                    : movs.Where(m => m.MedioPago != null && !m.MedioPago.ToLower().Contains("efectivo"));

                return filtrados.Sum(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase) ? m.Monto : -m.Monto);
            }

            var movsC1 = pendientes.Where(m => m.NumeroCaja == 1).ToList();
            var movsC2 = pendientes.Where(m => m.NumeroCaja == 2).ToList();

            return Ok(new
            {
                caja1 = new { efectivo = CalcularSaldo(movsC1, true), transferencia = CalcularSaldo(movsC1, false) },
                caja2 = new { efectivo = CalcularSaldo(movsC2, true), transferencia = CalcularSaldo(movsC2, false) },
                totalMovimientos = pendientes.Count
            });
        }

        // ==========================================
        //  5. CERRAR TODO (CIERRE GENERAL)
        // ==========================================
        [HttpPost("cerrar")]
        public async Task<IActionResult> CerrarCaja([FromBody] CierreDto dto)
        {
            var pendientes = await _context.MovimientosCaja.Where(m => m.CierreId == null).ToListAsync();
            if (!pendientes.Any()) return BadRequest("No hay movimientos para cerrar.");

            // Recalculamos saldos sistema para guardar la foto exacta
            decimal Calc(int caja, bool efec)
            {
                var movs = pendientes.Where(m => m.NumeroCaja == caja);
                var filtrados = efec
                    ? movs.Where(m => m.MedioPago == null || m.MedioPago.ToLower().Contains("efectivo"))
                    : movs.Where(m => m.MedioPago != null && !m.MedioPago.ToLower().Contains("efectivo"));
                return filtrados.Sum(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase) ? m.Monto : -m.Monto);
            }

            decimal sEf1 = Calc(1, true); decimal sTr1 = Calc(1, false);
            decimal sEf2 = Calc(2, true); decimal sTr2 = Calc(2, false);

            var cierre = new CierreCaja
            {
                FechaCierre = DateTime.Now,
                Responsable = dto.Responsable,
                // Caja 1
                SistemaEfectivoCaja1 = sEf1,
                RealEfectivoCaja1 = dto.RealEfectivoCaja1,
                DiferenciaEfectivoCaja1 = dto.RealEfectivoCaja1 - sEf1,
                SistemaTransfCaja1 = sTr1,
                RealTransfCaja1 = dto.RealTransfCaja1,
                DiferenciaTransfCaja1 = dto.RealTransfCaja1 - sTr1,
                // Caja 2
                SistemaEfectivoCaja2 = sEf2,
                RealEfectivoCaja2 = dto.RealEfectivoCaja2,
                DiferenciaEfectivoCaja2 = dto.RealEfectivoCaja2 - sEf2,
                SistemaTransfCaja2 = sTr2,
                RealTransfCaja2 = dto.RealTransfCaja2,
                DiferenciaTransfCaja2 = dto.RealTransfCaja2 - sTr2,
                // Total
                DiferenciaTotal = (dto.RealEfectivoCaja1 - sEf1) + (dto.RealTransfCaja1 - sTr1) + (dto.RealEfectivoCaja2 - sEf2) + (dto.RealTransfCaja2 - sTr2),
                Observaciones = ""
            };

            _context.CierresCaja.Add(cierre);
            await _context.SaveChangesAsync();

            foreach (var mov in pendientes) mov.CierreId = cierre.Id;
            await _context.SaveChangesAsync();

            GenerarPdfCierre(cierre, pendientes);

            return Ok(cierre);
        }

        // ==========================================
        //  6. DESCARGAR PDF
        // ==========================================
        [HttpGet("pdf/{id}")]
        public IActionResult GetPdfCierre(int id)
        {
            try
            {
                var cierre = _context.CierresCaja.FirstOrDefault(c => c.Id == id);
                if (cierre == null) return NotFound("Cierre no encontrado");

                string rutaBase = AppDomain.CurrentDomain.BaseDirectory;
                string nombreResponsable = cierre.Responsable.Replace(" ", "_").Trim();
                string nombreArchivo = $"Cierre_GLOBAL_{nombreResponsable}_{cierre.FechaCierre:yyyy-MM-dd_HH-mm-ss}.pdf";
                string rutaCompleta = Path.Combine(rutaBase, "Cierres de Caja", nombreArchivo);

                if (!System.IO.File.Exists(rutaCompleta)) return NotFound("PDF no encontrado.");
                var bytes = System.IO.File.ReadAllBytes(rutaCompleta);
                return File(bytes, "application/pdf", nombreArchivo);
            }
            catch (Exception ex) { return BadRequest(ex.Message); }
        }

        // ==========================================
        //  GENERADOR DE PDF (DOBLE TABLA)
        // ==========================================
        private void GenerarPdfCierre(CierreCaja cierre, List<MovimientoCaja> movimientos)
        {
            QuestPDF.Settings.License = LicenseType.Community;
            try
            {
                string rutaBase = AppDomain.CurrentDomain.BaseDirectory;
                string carpetaCierres = Path.Combine(rutaBase, "Cierres de Caja");
                if (!Directory.Exists(carpetaCierres)) Directory.CreateDirectory(carpetaCierres);

                string nombreResponsable = cierre.Responsable.Replace(" ", "_").Trim();
                string nombreArchivo = $"Cierre_GLOBAL_{nombreResponsable}_{cierre.FechaCierre:yyyy-MM-dd_HH-mm-ss}.pdf";
                string rutaCompleta = Path.Combine(carpetaCierres, nombreArchivo);

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(1, Unit.Centimetre);
                        page.PageColor(Colors.White);
                        page.DefaultTextStyle(x => x.FontSize(10));

                        // HEADER
                        page.Header().Column(col => {
                            col.Item().Text($"CIERRE DE TURNO GENERAL").SemiBold().FontSize(18).FontColor(Colors.Blue.Medium);
                            col.Item().Text($"#{cierre.Id} | Fecha: {cierre.FechaCierre:dd/MM/yyyy HH:mm} | Resp: {cierre.Responsable}");
                            col.Item().PaddingVertical(5).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                        });

                        page.Content().PaddingVertical(10).Column(col =>
                        {
                            // --- SECCIÓN CAJA 1 ---
                            col.Item().PaddingBottom(5).Text("CAJA 1: MOSTRADOR (Ventas Grales)").Bold().FontSize(14).FontColor(Colors.Blue.Darken2);

                            col.Item().Table(tabla => {
                                tabla.ColumnsDefinition(c => { c.RelativeColumn(2); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });
                                tabla.Header(h => {
                                    h.Cell().Element(BlockHeader).Text("Concepto");
                                    h.Cell().Element(BlockHeader).AlignRight().Text("Sistema");
                                    h.Cell().Element(BlockHeader).AlignRight().Text("Real");
                                    h.Cell().Element(BlockHeader).AlignRight().Text("Diferencia");
                                });
                                // Efec C1
                                tabla.Cell().Element(BlockCell).Text("Efectivo");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.SistemaEfectivoCaja1:N2}");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.RealEfectivoCaja1:N2}");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.DiferenciaEfectivoCaja1:N2}").FontColor(cierre.DiferenciaEfectivoCaja1 != 0 ? Colors.Red.Medium : Colors.Black);
                                // Transf C1
                                tabla.Cell().Element(BlockCell).Text("Transferencias");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.SistemaTransfCaja1:N2}");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.RealTransfCaja1:N2}");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.DiferenciaTransfCaja1:N2}").FontColor(cierre.DiferenciaTransfCaja1 != 0 ? Colors.Red.Medium : Colors.Black);
                            });

                            col.Item().PaddingVertical(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten3);

                            // --- SECCIÓN CAJA 2 ---
                            col.Item().PaddingBottom(5).Text("CAJA 2: REPUESTOS Y ESPECIAS").Bold().FontSize(14).FontColor(Colors.Purple.Darken2);

                            col.Item().Table(tabla => {
                                tabla.ColumnsDefinition(c => { c.RelativeColumn(2); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });
                                tabla.Header(h => {
                                    h.Cell().Element(BlockHeader).Text("Concepto");
                                    h.Cell().Element(BlockHeader).AlignRight().Text("Sistema");
                                    h.Cell().Element(BlockHeader).AlignRight().Text("Real");
                                    h.Cell().Element(BlockHeader).AlignRight().Text("Diferencia");
                                });
                                // Efec C2
                                tabla.Cell().Element(BlockCell).Text("Efectivo");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.SistemaEfectivoCaja2:N2}");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.RealEfectivoCaja2:N2}");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.DiferenciaEfectivoCaja2:N2}").FontColor(cierre.DiferenciaEfectivoCaja2 != 0 ? Colors.Red.Medium : Colors.Black);
                                // Transf C2
                                tabla.Cell().Element(BlockCell).Text("Transferencias");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.SistemaTransfCaja2:N2}");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.RealTransfCaja2:N2}");
                                tabla.Cell().Element(BlockCell).AlignRight().Text($"${cierre.DiferenciaTransfCaja2:N2}").FontColor(cierre.DiferenciaTransfCaja2 != 0 ? Colors.Red.Medium : Colors.Black);
                            });

                            // Total Global
                            col.Item().PaddingTop(10).AlignRight().Text(text => {
                                text.Span("Diferencia Total Turno: ");
                                text.Span($"${cierre.DiferenciaTotal:N2}").Bold().FontSize(16).FontColor(cierre.DiferenciaTotal == 0 ? Colors.Green.Medium : Colors.Red.Medium);
                            });
                        });

                        page.Footer().AlignCenter().Text(x => { x.CurrentPageNumber(); x.Span(" / "); x.TotalPages(); });
                    });
                }).GeneratePdf(rutaCompleta);
            }
            catch (Exception ex)
            {
                try { System.IO.File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ERROR_PDF.txt"), ex.ToString()); } catch { }
            }
        }

        static IContainer BlockHeader(IContainer container) => container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Background(Colors.Grey.Lighten4).Padding(5).DefaultTextStyle(x => x.SemiBold().FontSize(9));
        static IContainer BlockCell(IContainer container) => container.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
    }
}