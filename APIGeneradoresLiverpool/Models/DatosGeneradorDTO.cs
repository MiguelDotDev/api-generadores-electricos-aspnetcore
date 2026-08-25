using APIGeneradoresLiverpool.Data.Modelos;

namespace APIGeneradoresLiverpool.Models
{
    public class DatosGeneradorDTO
    {
        public int Generador_Id { get; set; }
        public int NumArranques { get; set; }
        public float Temperatura { get; set; }
        public float VoltajeBateria { get; set; }
        public float NivelCombustible { get; set; }
        public float PresionAceite { get; set; }
        public float Frequencia { get; set; }
        public float VoltajeAV { get; set; }
        public float VoltajeVC { get; set; }
        public float VoltajeCA { get; set; }
        public float CorrienteA { get; set; }
        public float CorrienteB { get; set; }
        public float CorrienteC { get; set; }
        public float KW { get; set; }
        public float KVA { get; set; }
        public float FP { get; set; }
        public float Velocidad { get; set; }
        public DateTime HoraFechaConsulta { get; set; }
    }
}
