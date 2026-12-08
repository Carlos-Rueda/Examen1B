using Examen1B.Data;
using Examen1B.Model;

namespace Examen1B;

public partial class ReporteRechazosPage : ContentPage
{
    private Database database;

    public ReporteRechazosPage()
    {
        InitializeComponent();
        database = new Database("examen.db");

        List<RechazoItem> rechazos = database.ObtenerBonchesRechazados();
        RechazosCollectionView.ItemsSource = rechazos;

        TotalLabel.Text = "Total de bonches rechazados: " + rechazos.Count;

        if (rechazos.Count > 0)
        {
            PorCausaLabel.Text = "Por causa:\n" + string.Join("\n", rechazos
                .GroupBy(r => r.CausaRechazo)
                .OrderByDescending(g => g.Count())
                .Select(g => "   - " + g.Key + ": " + g.Count()));

            PorCosechadorLabel.Text = "Por cosechador:\n" + string.Join("\n", rechazos
                .GroupBy(r => r.Cosechador)
                .OrderByDescending(g => g.Count())
                .Select(g => "   - " + g.Key + ": " + g.Count()));
        }
    }

    private void cmdVolver_Clicked(object? sender, EventArgs e)
    {
        Navigation.PopAsync();
    }
}
