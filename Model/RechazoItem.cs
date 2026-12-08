namespace Examen1B.Model
{
    // Fila del reporte de rechazos (resultado de un JOIN, no es una tabla)
    public class RechazoItem
    {
        public int Id { get; set; }
        public string CodigoEtiqueta { get; set; } = "";
        public string Variedad { get; set; } = "";
        public string Bloque { get; set; } = "";
        public string Cosechador { get; set; } = "";
        public int LongitudCm { get; set; }
        public string? CausaRechazo { get; set; }

        public string Titulo => $"{Variedad} · {LongitudCm} cm — {CausaRechazo}";
        public string Subtitulo => $"Caja {CodigoEtiqueta} · Bloque {Bloque} · {Cosechador}";
    }
}
