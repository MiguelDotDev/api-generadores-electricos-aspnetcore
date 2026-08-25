using APIGeneradoresLiverpool.Data;
using APIGeneradoresLiverpool.Data.Modelos;
using APIGeneradoresLiverpool.Infraestructure;
using APIGeneradoresLiverpool.Models;
using Microsoft.EntityFrameworkCore;

namespace APIGeneradoresLiverpool.Services
{
    public class GeneradoresService:IGeneradoresService
    {
        private readonly ApplicationDbContext _context;
        public GeneradoresService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Create(GeneradorDTO x)
        {
            var transaccion = _context.Database.BeginTransaction();
            try
            {
                _context.Generadores.Add(new Generadores
                {
                    Fotografia = x.Fotografia,
                    Nombre = x.Nombre,
                    NombreSAP = x.NombreSAP,
                    SubestacionId = x.SubestacionId
                });
                var guardar = await _context.SaveChangesAsync();
                if (guardar > 0) {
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

        public async Task<List<GeneradorDTO>> ObtenerGeneradoresConSubestacionId(int SubestacionId)
        {
            var resultados = (from generadores in _context.Generadores
                              where generadores.SubestacionId == SubestacionId
                              select new GeneradorDTO
                              {
                                  Id = generadores.Id,
                                  Nombre = generadores.Nombre,
                                  NombreSAP = generadores.NombreSAP,
                                  Fotografia = generadores.Fotografia,
                                  SubestacionId = generadores.SubestacionId
                              }).ToList();
            return resultados;
        }
    }
}
