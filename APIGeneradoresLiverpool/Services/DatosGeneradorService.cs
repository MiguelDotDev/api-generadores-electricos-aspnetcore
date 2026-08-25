using APIGeneradoresLiverpool.Data;
using APIGeneradoresLiverpool.Data.Modelos;
using APIGeneradoresLiverpool.Infraestructure;
using APIGeneradoresLiverpool.Models;
using Microsoft.EntityFrameworkCore;

namespace APIGeneradoresLiverpool.Services
{
    public class DatosGeneradorService: IDatosGeneradorService
    {
        private readonly ApplicationDbContext _context;
        public DatosGeneradorService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Create(DatosGeneradorDTO x)
        {
            var transaccion = _context.Database.BeginTransaction();
            try
            {
                _context.DatosGeneradores.Add(new DatosGeneradores
                {
                    GeneradorId = x.Generador_Id,
                    NumArranques = x.NumArranques,
                    Temperatura = x.Temperatura,
                    VoltajeBateria = x.VoltajeBateria,
                    NivelCombustible = x.NivelCombustible,
                    PresionAceite = x.PresionAceite,
                    Frequencia = x.Frequencia,
                    VoltajeAV = x.VoltajeAV,
                    VoltajeVC = x.VoltajeVC,
                    VoltajeCA = x.VoltajeCA,
                    CorrienteA = x.CorrienteA,
                    CorrienteB = x.CorrienteB,
                    CorrienteC = x.CorrienteC,
                    KW = x.KW,
                    KVA = x.KVA,
                    FP = x.FP,
                    Velocidad = x.Velocidad,
                    HoraFechaConsulta = x.HoraFechaConsulta
                });
                var guardar = await _context.SaveChangesAsync();
                if (guardar > 0)
                {
                    await transaccion.CommitAsync();
                    return true;
                }
                await transaccion.RollbackAsync();
                return false;
            }
            catch (Exception ex)
            {
                _ = ex;
                await transaccion.RollbackAsync();
                return false;
            }
        }

        public async Task<DatosGeneradorDTO> ObtenerDatosGenerador(int GenId)
        {
            var resultado = _context.DatosGeneradores
                .Where(datos => datos.GeneradorId == GenId)
                .OrderByDescending(datos => datos.HoraFechaConsulta)
                .Select(datos => new DatosGeneradorDTO
                {
                    Generador_Id = datos.GeneradorId,
                    NumArranques = datos.NumArranques,
                    Temperatura = datos.Temperatura,
                    VoltajeBateria = datos.VoltajeBateria,
                    NivelCombustible = datos.NivelCombustible,
                    PresionAceite = datos.PresionAceite,
                    Frequencia = datos.Frequencia,
                    VoltajeAV = datos.VoltajeAV,
                    VoltajeVC = datos.VoltajeVC,
                    VoltajeCA = datos.VoltajeCA,
                    CorrienteA = datos.CorrienteA,
                    CorrienteB = datos.CorrienteB,
                    CorrienteC = datos.CorrienteC,
                    KW = datos.KW,
                    KVA = datos.KVA,
                    FP = datos.FP,
                    Velocidad = datos.Velocidad,
                    HoraFechaConsulta = datos.HoraFechaConsulta
                })
                .FirstOrDefault();

            return resultado;
        }
    }
}
