namespace APIGeneradoresLiverpool.Data.Modelos
{
    public class Subestaciones
    {
        public int Id {  get; set; }
        public string Nombre { get; set; }
        public string? Fotografia { get; set; }
        public List<Generadores> Generadores { get; set; } = new List<Generadores>();
    }
}
