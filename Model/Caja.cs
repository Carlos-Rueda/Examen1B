namespace Examen1B.Model
{
    public class Caja
    {
        public int Id { get; set; }
        public string Cliente { get; set; } = "";
        public string TipoCaja { get; set; } = "QB";          // QB | HB
        public string CodigoEtiqueta { get; set; } = "";
        public string Estado { get; set; } = EstadoArmando;   // Armando | Cerrada
        public string? FechaCierre { get; set; }              // NULL mientras se arma
        public string? MotivoReapertura { get; set; }
        public string? FechaReapertura { get; set; }

        public const string EstadoArmando = "Armando";
        public const string EstadoCerrada = "Cerrada";

        public int MaxBonches => TipoCaja == "HB" ? 8 : 4;
        public bool EstaCerrada => Estado == EstadoCerrada;
        public string Resumen => $"{Cliente} · {TipoCaja} · {Estado}";
    }
}
