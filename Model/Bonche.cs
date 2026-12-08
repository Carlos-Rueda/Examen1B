namespace Examen1B.Model
{
    public class Bonche
    {
        public int Id { get; set; }
        public int CajaId { get; set; }
        public int VariedadId { get; set; }
        public string Bloque { get; set; } = "";
        public string Cosechador { get; set; } = "";
        public int Tallos { get; set; }
        public int LongitudCm { get; set; }
        public bool Rechazado { get; set; }
        public string? CausaRechazo { get; set; }

        public string VariedadNombre { get; set; } = "";

        public string Descripcion => $"{VariedadNombre} · {LongitudCm} cm · {Tallos} tallos";
        public string Detalle => $"Bloque {Bloque} · {Cosechador}"
                                 + (Rechazado ? $" · RECHAZADO: {CausaRechazo}" : "");
    }
}
