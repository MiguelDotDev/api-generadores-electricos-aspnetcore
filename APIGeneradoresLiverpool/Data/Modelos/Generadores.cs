namespace APIGeneradoresLiverpool.Data.Modelos
{
    public class Generadores
    {
        public int Id { get; set; }
        public string Fotografia { get; set; }
        public int SubestacionId { get; set; }
        public Subestaciones Subestacion { get; set; }
        public string NombreSAP { get; set; }
        public string Nombre {  get; set; }
        public List<DatosGeneradores> DatosGeneradores { get; set; } = new List<DatosGeneradores>();
    }
}
