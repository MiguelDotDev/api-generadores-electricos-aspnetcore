using APIGeneradoresLiverpool.Models;

namespace APIGeneradoresLiverpool.Infraestructure
{
    public interface IGeneradoresService
    {
        Task<bool> Create(GeneradorDTO x);
        Task<List<GeneradorDTO>> ObtenerGeneradoresConSubestacionId(int SubestacionId);
    }
}
