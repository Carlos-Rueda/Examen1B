using Dapper;
using Examen1B.Model;
using Microsoft.Data.Sqlite;

namespace Examen1B.Data
{
    // Las reglas de negocio lanzan Exception con un mensaje claro;
    // las páginas lo capturan con try/catch y lo muestran con DisplayAlertAsync.
    public class Database
    {
        private SqliteConnection connection;

        public Database(string nombreBdd)
        {
            string rutaBdd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), nombreBdd);

            connection = new SqliteConnection($"Data Source={rutaBdd}");
            connection.Open();
            connection.Execute("PRAGMA foreign_keys = ON;");

            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS Variedad (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Nombre TEXT NOT NULL UNIQUE,
                    Color TEXT NOT NULL,
                    LongitudMinCm INTEGER NOT NULL,
                    LongitudMaxCm INTEGER NOT NULL
                );");

            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS Caja (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Cliente TEXT NOT NULL,
                    TipoCaja TEXT NOT NULL CHECK (TipoCaja IN ('QB','HB')),
                    CodigoEtiqueta TEXT NOT NULL UNIQUE,
                    Estado TEXT NOT NULL DEFAULT 'Armando',
                    FechaCierre TEXT,
                    MotivoReapertura TEXT,
                    FechaReapertura TEXT
                );");

            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS Bonche (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    CajaId INTEGER NOT NULL,
                    VariedadId INTEGER NOT NULL,
                    Bloque TEXT NOT NULL,
                    Cosechador TEXT NOT NULL,
                    Tallos INTEGER NOT NULL,
                    LongitudCm INTEGER NOT NULL,
                    Rechazado INTEGER NOT NULL DEFAULT 0,
                    CausaRechazo TEXT,
                    FOREIGN KEY (CajaId) REFERENCES Caja(Id),
                    FOREIGN KEY (VariedadId) REFERENCES Variedad(Id)
                );");

            // Si la tabla Caja se creó con una versión anterior, le agregamos las columnas nuevas
            AgregarColumnaSiFalta("Caja", "MotivoReapertura", "TEXT");
            AgregarColumnaSiFalta("Caja", "FechaReapertura", "TEXT");

            InsertarVariedadesIniciales();
        }

        private void AgregarColumnaSiFalta(string tabla, string columna, string tipo)
        {
            var columnas = connection.Query<string>($"SELECT name FROM pragma_table_info('{tabla}')");
            if (!columnas.Contains(columna))
                connection.Execute($"ALTER TABLE {tabla} ADD COLUMN {columna} {tipo}");
        }

        private void InsertarVariedadesIniciales()
        {
            if (connection.ExecuteScalar<int>("SELECT COUNT(*) FROM Variedad") > 0) return;

            InsertarVariedad(new Variedad { Nombre = "Freedom", Color = "Rojo", LongitudMinCm = 50, LongitudMaxCm = 90 });
            InsertarVariedad(new Variedad { Nombre = "Explorer", Color = "Rojo", LongitudMinCm = 60, LongitudMaxCm = 100 });
            InsertarVariedad(new Variedad { Nombre = "Mondial", Color = "Blanco", LongitudMinCm = 50, LongitudMaxCm = 80 });
            InsertarVariedad(new Variedad { Nombre = "Pink Floyd", Color = "Rosado", LongitudMinCm = 40, LongitudMaxCm = 70 });
            InsertarVariedad(new Variedad { Nombre = "Vendela", Color = "Crema", LongitudMinCm = 50, LongitudMaxCm = 80 });
        }

        // =====================================================================
        // REGLAS DE NEGOCIO
        // =====================================================================

        // Cada bonche tiene 25 tallos, salvo los de 80 cm o más, que tienen 20.
        public static int CalcularTallos(int longitudCm) => longitudCm >= 80 ? 20 : 25;

        // Bonches que cuentan para el límite de la caja (los rechazados no cuentan).
        private int ContarBonchesValidos(int cajaId, int excluirBoncheId = 0)
        {
            return connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM Bonche WHERE CajaId = @CajaId AND Rechazado = 0 AND Id <> @Excluir",
                new { CajaId = cajaId, Excluir = excluirBoncheId });
        }

        private Caja ObtenerCajaObligatoria(int cajaId)
        {
            return ObtenerCajaID(cajaId) ?? throw new Exception("La caja no existe.");
        }

        // =====================================================================
        // VARIEDAD (catálogo)
        // =====================================================================

        public Variedad InsertarVariedad(Variedad variedad)
        {
            string sql = @"
                INSERT INTO Variedad (Nombre, Color, LongitudMinCm, LongitudMaxCm)
                VALUES (@Nombre, @Color, @LongitudMinCm, @LongitudMaxCm);
                SELECT last_insert_rowid();";
            variedad.Id = connection.ExecuteScalar<int>(sql, variedad);
            return variedad;
        }

        public List<Variedad> ObtenerVariedades()
        {
            return connection.Query<Variedad>("SELECT * FROM Variedad ORDER BY Nombre").AsList();
        }

        public Variedad? ObtenerVariedadID(int variedadId)
        {
            return connection.QueryFirstOrDefault<Variedad>(
                "SELECT * FROM Variedad WHERE Id = @Id", new { Id = variedadId });
        }

        // =====================================================================
        // CAJA (maestro)
        // =====================================================================

        public List<Caja> ObtenerCajas()
        {
            return connection.Query<Caja>("SELECT * FROM Caja ORDER BY Id DESC").AsList();
        }

        public Caja? ObtenerCajaID(int cajaId)
        {
            return connection.QueryFirstOrDefault<Caja>(
                "SELECT * FROM Caja WHERE Id = @Id", new { Id = cajaId });
        }

        private void ValidarCaja(Caja caja)
        {
            caja.Cliente = caja.Cliente?.Trim() ?? "";
            caja.CodigoEtiqueta = caja.CodigoEtiqueta?.Trim() ?? "";

            if (caja.Cliente == "") throw new Exception("El cliente es obligatorio.");
            if (caja.CodigoEtiqueta == "") throw new Exception("El código de etiqueta es obligatorio.");
            if (caja.TipoCaja != "QB" && caja.TipoCaja != "HB")
                throw new Exception("Seleccione el tipo de caja (QB o HB).");

            int repetidas = connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM Caja WHERE CodigoEtiqueta = @CodigoEtiqueta AND Id <> @Id", caja);
            if (repetidas > 0) throw new Exception("Ya existe una caja con ese código de etiqueta.");
        }

        public Caja InsertarCaja(Caja caja)
        {
            ValidarCaja(caja);

            // Toda caja nueva nace "Armando" y sin fecha de cierre
            caja.Estado = Caja.EstadoArmando;
            caja.FechaCierre = null;

            string sql = @"
                INSERT INTO Caja (Cliente, TipoCaja, CodigoEtiqueta, Estado, FechaCierre)
                VALUES (@Cliente, @TipoCaja, @CodigoEtiqueta, @Estado, @FechaCierre);
                SELECT last_insert_rowid();";
            caja.Id = connection.ExecuteScalar<int>(sql, caja);
            return caja;
        }

        // Solo actualiza los datos de la cabecera. El estado se cambia con CerrarCaja / ReabrirCaja.
        public bool ActualizarCaja(Caja caja)
        {
            var actual = ObtenerCajaObligatoria(caja.Id);
            if (actual.EstaCerrada)
                throw new Exception("La caja está cerrada. Reábrala para modificarla.");

            ValidarCaja(caja);

            // Ej.: cambiar HB -> QB cuando ya tiene 6 bonches válidos
            int validos = ContarBonchesValidos(caja.Id);
            if (validos > caja.MaxBonches)
                throw new Exception(
                    $"La caja tiene {validos} bonches válidos y una {caja.TipoCaja} admite máximo {caja.MaxBonches}.");

            string sql = @"
                UPDATE Caja
                SET Cliente = @Cliente,
                    TipoCaja = @TipoCaja,
                    CodigoEtiqueta = @CodigoEtiqueta
                WHERE Id = @Id";
            return connection.Execute(sql, caja) > 0;
        }

        public void CerrarCaja(int cajaId)
        {
            var caja = ObtenerCajaObligatoria(cajaId);
            if (caja.EstaCerrada) throw new Exception("La caja ya está cerrada.");

            // No se permite cerrar una caja vacía ni una con solo bonches rechazados
            if (ContarBonchesValidos(cajaId) == 0)
                throw new Exception(
                    "No se puede cerrar una caja vacía ni una que contenga únicamente bonches rechazados.");

            connection.Execute(
                "UPDATE Caja SET Estado = @Estado, FechaCierre = @Fecha WHERE Id = @Id",
                new { Estado = Caja.EstadoCerrada, Fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Id = cajaId });
        }

        public void ReabrirCaja(int cajaId, string? motivo)
        {
            // Para modificar una caja cerrada se debe reabrir indicando obligatoriamente el motivo
            if (string.IsNullOrWhiteSpace(motivo))
                throw new Exception("Debe indicar el motivo para reabrir la caja.");

            var caja = ObtenerCajaObligatoria(cajaId);
            if (!caja.EstaCerrada) throw new Exception("La caja no está cerrada.");

            connection.Execute(@"
                UPDATE Caja
                SET Estado = @Estado, FechaCierre = NULL,
                    MotivoReapertura = @Motivo, FechaReapertura = @Fecha
                WHERE Id = @Id",
                new
                {
                    Estado = Caja.EstadoArmando,
                    Motivo = motivo.Trim(),
                    Fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                    Id = cajaId
                });
        }

        public bool EliminarCaja(int cajaId)
        {
            var caja = ObtenerCajaObligatoria(cajaId);
            if (caja.EstaCerrada)
                throw new Exception("La caja está cerrada. Reábrala para eliminarla.");

            using var tx = connection.BeginTransaction();
            connection.Execute("DELETE FROM Bonche WHERE CajaId = @Id", new { Id = cajaId }, tx);
            int filas = connection.Execute("DELETE FROM Caja WHERE Id = @Id", new { Id = cajaId }, tx);
            tx.Commit();
            return filas > 0;
        }

        // =====================================================================
        // BONCHE (detalle)
        // =====================================================================

        private const string SelectBonche = @"
            SELECT b.*, v.Nombre AS VariedadNombre
            FROM Bonche b
            INNER JOIN Variedad v ON v.Id = b.VariedadId";

        public List<Bonche> ObtenerBonchesPorCaja(int cajaId)
        {
            return connection.Query<Bonche>(SelectBonche + " WHERE b.CajaId = @CajaId ORDER BY b.Id",
                new { CajaId = cajaId }).AsList();
        }

        public Bonche? ObtenerBoncheID(int boncheId)
        {
            return connection.QueryFirstOrDefault<Bonche>(SelectBonche + " WHERE b.Id = @Id",
                new { Id = boncheId });
        }

        private void ValidarBonche(Bonche bonche)
        {
            var caja = ObtenerCajaObligatoria(bonche.CajaId);
            if (caja.EstaCerrada)
                throw new Exception("La caja está cerrada: no se pueden agregar ni editar bonches.");

            var variedad = ObtenerVariedadID(bonche.VariedadId)
                           ?? throw new Exception("Seleccione una variedad.");

            bonche.Bloque = bonche.Bloque?.Trim() ?? "";
            bonche.Cosechador = bonche.Cosechador?.Trim() ?? "";
            if (bonche.Bloque == "") throw new Exception("El bloque es obligatorio.");
            if (bonche.Cosechador == "") throw new Exception("El cosechador es obligatorio.");

            // La longitud debe estar dentro del rango definido para su variedad
            if (bonche.LongitudCm < variedad.LongitudMinCm || bonche.LongitudCm > variedad.LongitudMaxCm)
                throw new Exception(
                    $"La longitud de {variedad.Nombre} debe estar entre {variedad.LongitudMinCm} y {variedad.LongitudMaxCm} cm.");

            if (bonche.Rechazado && string.IsNullOrWhiteSpace(bonche.CausaRechazo))
                throw new Exception("Indique la causa del rechazo.");
            if (!bonche.Rechazado) bonche.CausaRechazo = null;

            // QB máximo 4, HB máximo 8. Los rechazados no cuentan.
            if (!bonche.Rechazado && ContarBonchesValidos(caja.Id, bonche.Id) >= caja.MaxBonches)
                throw new Exception(
                    $"Una caja {caja.TipoCaja} admite máximo {caja.MaxBonches} bonches (sin contar los rechazados).");

            // Los tallos no se digitan: se calculan
            bonche.Tallos = CalcularTallos(bonche.LongitudCm);
        }

        public Bonche InsertarBonche(Bonche bonche)
        {
            ValidarBonche(bonche);
            string sql = @"
                INSERT INTO Bonche (CajaId, VariedadId, Bloque, Cosechador, Tallos, LongitudCm, Rechazado, CausaRechazo)
                VALUES (@CajaId, @VariedadId, @Bloque, @Cosechador, @Tallos, @LongitudCm, @Rechazado, @CausaRechazo);
                SELECT last_insert_rowid();";
            bonche.Id = connection.ExecuteScalar<int>(sql, bonche);
            return bonche;
        }

        public bool ActualizarBonche(Bonche bonche)
        {
            ValidarBonche(bonche);
            string sql = @"
                UPDATE Bonche
                SET VariedadId = @VariedadId,
                    Bloque = @Bloque,
                    Cosechador = @Cosechador,
                    Tallos = @Tallos,
                    LongitudCm = @LongitudCm,
                    Rechazado = @Rechazado,
                    CausaRechazo = @CausaRechazo
                WHERE Id = @Id";
            return connection.Execute(sql, bonche) > 0;
        }

        public bool EliminarBonche(int boncheId)
        {
            var bonche = ObtenerBoncheID(boncheId) ?? throw new Exception("El bonche no existe.");
            if (ObtenerCajaObligatoria(bonche.CajaId).EstaCerrada)
                throw new Exception("La caja está cerrada: no se pueden eliminar bonches.");

            return connection.Execute("DELETE FROM Bonche WHERE Id = @Id", new { Id = boncheId }) > 0;
        }

        // =====================================================================
        // REPORTE DE RECHAZOS
        // =====================================================================

        public List<RechazoItem> ObtenerBonchesRechazados()
        {
            string sql = @"
                SELECT b.Id, c.CodigoEtiqueta, v.Nombre AS Variedad, b.Bloque,
                       b.Cosechador, b.LongitudCm, b.CausaRechazo
                FROM Bonche b
                INNER JOIN Caja c     ON c.Id = b.CajaId
                INNER JOIN Variedad v ON v.Id = b.VariedadId
                WHERE b.Rechazado = 1
                ORDER BY b.CausaRechazo, v.Nombre";
            return connection.Query<RechazoItem>(sql).AsList();
        }
    }
}
