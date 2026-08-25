using APIGeneradoresLiverpool.Data;
using APIGeneradoresLiverpool.Data.Modelos;
using APIGeneradoresLiverpool.Infraestructure;
using Microsoft.EntityFrameworkCore;

namespace APIGeneradoresLiverpool.Services
{
    public class SubestacionServices:ISubestacionService
    {
        private readonly ApplicationDbContext _context;
        public SubestacionServices(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Subestaciones>> ObtenerSubestaciones()
        {
            return await _context.Subestaciones.ToListAsync();
        }
    }
}
