using APIGeneradoresLiverpool.Data.Modelos;
using Microsoft.EntityFrameworkCore;

namespace APIGeneradoresLiverpool.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<DatosGeneradores> DatosGeneradores { get; set; }
        public DbSet<Generadores> Generadores { get; set; }
        public DbSet<Subestaciones> Subestaciones { get; set; }
    }
}