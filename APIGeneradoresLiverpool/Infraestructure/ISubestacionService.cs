using APIGeneradoresLiverpool.Data.Modelos;

namespace APIGeneradoresLiverpool.Infraestructure
{
    public interface ISubestacionService
    {
        Task<List<Subestaciones>> ObtenerSubestaciones();
    }
}
