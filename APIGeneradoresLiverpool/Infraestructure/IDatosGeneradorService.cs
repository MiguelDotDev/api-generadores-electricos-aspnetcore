using APIGeneradoresLiverpool.Models;

namespace APIGeneradoresLiverpool.Infraestructure
{
    public interface IDatosGeneradorService
    {
        Task<bool> Create(DatosGeneradorDTO x);
        Task<DatosGeneradorDTO> ObtenerDatosGenerador(int GenId);
    }
}
