using APIGeneradoresLiverpool.Data.Modelos;

namespace APIGeneradoresLiverpool.Models
{
    public class GeneradorDTO
    {
        public int? Id { get; set; }
        public string? Fotografia { get; set; }
        public int SubestacionId { get; set; }
        public string NombreSAP { get; set; }
        public string Nombre { get; set; }
        public DatosGeneradorDTO? Datos {  get; set; }
    }
}
