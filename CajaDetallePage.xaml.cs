using Examen1B.Data;
using Examen1B.Model;

namespace Examen1B;

public partial class CajaDetallePage : ContentPage
{
    private Database database;
    private Caja? caja;
    private List<Bonche> bonches = new List<Bonche>();

    public CajaDetallePage(Caja? caja)
    {
        InitializeComponent();
        database = new Database("examen.db");
        this.caja = caja;

        if (caja != null)
        {
            IdEntry.Text = caja.Id.ToString();
            CodigoEtiquetaEntry.Text = caja.CodigoEtiqueta;
            ClienteEntry.Text = caja.Cliente;
            TipoCajaPicker.SelectedItem = caja.TipoCaja;
        }
        else
        {
            IdEntry.Text = "";
            CodigoEtiquetaEntry.Text = "";
            ClienteEntry.Text = "";
            TipoCajaPicker.SelectedIndex = 0;
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        CargarCaja();
    }

    private void CargarCaja()
    {
        if (caja == null)
        {
            EstadoLabel.Text = "Estado: nueva (créela para poder agregar bonches)";
            bonches = new List<Bonche>();
        }
        else
        {
            caja = database.ObtenerCajaID(caja.Id);
            if (caja == null) return;

            if (caja.EstaCerrada)
                EstadoLabel.Text = "Estado: Cerrada el " + caja.FechaCierre;
            else if (!string.IsNullOrEmpty(caja.MotivoReapertura))
                EstadoLabel.Text = "Estado: Armando (reabierta: " + caja.MotivoReapertura + ")";
            else
                EstadoLabel.Text = "Estado: Armando";

            bonches = database.ObtenerBonchesPorCaja(caja.Id);
        }

        BonchesCollectionView.ItemsSource = bonches;
        ActualizarResumen();
        ActualizarBotones();
    }
    private void ActualizarResumen()
    {
        List<Bonche> validos = bonches.Where(b => !b.Rechazado).ToList();
        int rechazados = bonches.Count - validos.Count;
        int maximo = (TipoCajaPicker.SelectedItem as string) == "HB" ? 8 : 4;
        List<string> variedades = validos.Select(b => b.VariedadNombre).Distinct().ToList();

        BonchesLabel.Text = $"Bonches: {validos.Count} de {maximo}   (rechazados: {rechazados})";
        TallosLabel.Text = $"Total de tallos: {validos.Sum(b => b.Tallos)}";
        VariedadesLabel.Text = $"Variedades distintas: {variedades.Count}  {string.Join(", ", variedades)}";
    }

    private void ActualizarBotones()
    {
        bool esNueva = caja == null;
        bool cerrada = caja != null && caja.EstaCerrada;

        CodigoEtiquetaEntry.IsEnabled = !cerrada;
        ClienteEntry.IsEnabled = !cerrada;
        TipoCajaPicker.IsEnabled = !cerrada;

        cmdCrear.IsVisible = esNueva;
        cmdActualizar.IsVisible = !esNueva && !cerrada;
        cmdBorrar.IsVisible = !esNueva && !cerrada;
        cmdCerrar.IsVisible = !esNueva && !cerrada;
        cmdReabrir.IsVisible = cerrada;
        cmdNuevoBonche.IsVisible = !esNueva && !cerrada;
    }

    private void TipoCajaPicker_SelectedIndexChanged(object? sender, EventArgs e)
    {
        ActualizarResumen();
    }

    private void cmdCrear_Clicked(object? sender, EventArgs e)
    {
        try
        {
            Caja nuevaCaja = database.InsertarCaja(new Caja
            {
                CodigoEtiqueta = CodigoEtiquetaEntry.Text,
                Cliente = ClienteEntry.Text,
                TipoCaja = TipoCajaPicker.SelectedItem as string ?? ""
            });
            caja = nuevaCaja;
            IdEntry.Text = nuevaCaja.Id.ToString();
            CargarCaja();
            DisplayAlertAsync("Éxito", "Caja creada con éxito. Ya puede agregar bonches.", "OK");
        }
        catch (Exception ex)
        {
            DisplayAlertAsync("Error", "Error al crear la caja. " + ex.Message, "OK");
        }
    }

    private void cmdActualizar_Clicked(object? sender, EventArgs e)
    {
        if (caja == null) return;
        try
        {
            bool actualizado = database.ActualizarCaja(new Caja
            {
                Id = caja.Id,
                CodigoEtiqueta = CodigoEtiquetaEntry.Text,
                Cliente = ClienteEntry.Text,
                TipoCaja = TipoCajaPicker.SelectedItem as string ?? ""
            });
            CargarCaja();

            if (actualizado)
                DisplayAlertAsync("Éxito", "Caja actualizada con éxito", "OK");
            else
                DisplayAlertAsync("Información", "No se pudo actualizar la caja", "OK");
        }
        catch (Exception ex)
        {
            DisplayAlertAsync("Error", "Error al actualizar la caja. " + ex.Message, "OK");
        }
    }

    private async void cmdBorrar_Clicked(object? sender, EventArgs e)
    {
        if (caja == null) return;
        bool confirmar = await DisplayAlertAsync("Confirmar", "¿Borrar la caja y todos sus bonches?", "Sí", "No");
        if (!confirmar) return;

        try
        {
            database.EliminarCaja(caja.Id);
            await DisplayAlertAsync("Éxito", "Caja eliminada con éxito", "OK");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", "Error al borrar la caja. " + ex.Message, "OK");
        }
    }

    private void cmdCerrar_Clicked(object? sender, EventArgs e)
    {
        if (caja == null) return;
        try
        {
            database.CerrarCaja(caja.Id);
            CargarCaja();
            DisplayAlertAsync("Éxito", "Caja cerrada. Ya no puede editarse.", "OK");
        }
        catch (Exception ex)
        {
            DisplayAlertAsync("Error", "No se pudo cerrar la caja. " + ex.Message, "OK");
        }
    }

    private async void cmdReabrir_Clicked(object? sender, EventArgs e)
    {
        if (caja == null) return;

        string motivo = await DisplayPromptAsync("Reabrir caja", "Ingrese el motivo de la reapertura:", "Reabrir", "Cancelar");
        if (motivo == null) return;

        try
        {
            database.ReabrirCaja(caja.Id, motivo);
            CargarCaja();
            await DisplayAlertAsync("Éxito", "Caja reabierta", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", "No se pudo reabrir la caja. " + ex.Message, "OK");
        }
    }

    private void cmdNuevoBonche_Clicked(object? sender, EventArgs e)
    {
        if (caja == null) return;
        Navigation.PushAsync(new BonchePage(caja, null));
    }

    private void BonchesCollectionView_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        Bonche? boncheSeleccionado = (Bonche?)e.CurrentSelection.FirstOrDefault();
        if (boncheSeleccionado == null || caja == null) return;

        BonchesCollectionView.SelectedItem = null;
        Navigation.PushAsync(new BonchePage(caja, boncheSeleccionado));
    }

    private void cmdVolver_Clicked(object? sender, EventArgs e)
    {
        Navigation.PopAsync();
    }
}
