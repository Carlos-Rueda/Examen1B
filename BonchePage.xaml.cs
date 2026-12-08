using Examen1B.Data;
using Examen1B.Model;

namespace Examen1B;
public partial class BonchePage : ContentPage
{
    private Database database;
    private Caja caja;
    private List<Variedad> variedades;

    public BonchePage(Caja caja, Bonche? bonche)
    {
        InitializeComponent();
        database = new Database("examen.db");
        this.caja = caja;

        variedades = database.ObtenerVariedades();
        VariedadPicker.ItemsSource = variedades.Select(v => v.Nombre + " (" + v.Color + ")").ToList();
        CajaLabel.Text = $"Caja {caja.CodigoEtiqueta} - {caja.TipoCaja} - {caja.Estado}";

        if (bonche != null)
        {
            IdEntry.Text = bonche.Id.ToString();
            VariedadPicker.SelectedIndex = variedades.FindIndex(v => v.Id == bonche.VariedadId);
            BloqueEntry.Text = bonche.Bloque;
            CosechadorEntry.Text = bonche.Cosechador;
            LongitudEntry.Text = bonche.LongitudCm.ToString();
            RechazadoCheckBox.IsChecked = bonche.Rechazado;
            CausaRechazoPicker.SelectedItem = bonche.CausaRechazo;
            cmdCrear.IsVisible = false;
        }
        else
        {
            IdEntry.Text = "";
            BloqueEntry.Text = "";
            CosechadorEntry.Text = "";
            LongitudEntry.Text = "";
            cmdActualizar.IsVisible = false;
            cmdBorrar.IsVisible = false;
        }

        if (caja.EstaCerrada)
        {
            VariedadPicker.IsEnabled = false;
            BloqueEntry.IsEnabled = false;
            CosechadorEntry.IsEnabled = false;
            LongitudEntry.IsEnabled = false;
            RechazadoCheckBox.IsEnabled = false;
            CausaRechazoPicker.IsEnabled = false;
            cmdCrear.IsVisible = false;
            cmdActualizar.IsVisible = false;
            cmdBorrar.IsVisible = false;
        }

        ActualizarCalculos();
    }

    private Bonche LeerPantalla()
    {
        int longitud;
        if (!int.TryParse(LongitudEntry.Text, out longitud))
            throw new Exception("Ingrese la longitud en centímetros (número entero).");

        Variedad? variedad = VariedadPicker.SelectedIndex >= 0 ? variedades[VariedadPicker.SelectedIndex] : null;

        return new Bonche
        {
            Id = string.IsNullOrEmpty(IdEntry.Text) ? 0 : Convert.ToInt32(IdEntry.Text),
            CajaId = caja.Id,
            VariedadId = variedad != null ? variedad.Id : 0,
            Bloque = BloqueEntry.Text,
            Cosechador = CosechadorEntry.Text,
            LongitudCm = longitud,
            Rechazado = RechazadoCheckBox.IsChecked,
            CausaRechazo = CausaRechazoPicker.SelectedItem as string
        };
    }

    private void ActualizarCalculos()
    {
        Variedad? variedad = VariedadPicker.SelectedIndex >= 0 ? variedades[VariedadPicker.SelectedIndex] : null;
        int longitud;
        bool hayLongitud = int.TryParse(LongitudEntry.Text, out longitud);

        if (variedad == null)
        {
            RangoLabel.Text = "";
        }
        else
        {
            bool fueraDeRango = hayLongitud && (longitud < variedad.LongitudMinCm || longitud > variedad.LongitudMaxCm);
            RangoLabel.Text = "Rango permitido: " + variedad.Rango + (fueraDeRango ? "  (FUERA DE RANGO)" : "");
            RangoLabel.TextColor = fueraDeRango ? Colors.Red : Colors.Gray;
        }

        TallosLabel.Text = hayLongitud ? "Tallos: " + Database.CalcularTallos(longitud) : "Tallos: -";
    }

    private void VariedadPicker_SelectedIndexChanged(object? sender, EventArgs e)
    {
        ActualizarCalculos();
    }

    private void LongitudEntry_TextChanged(object? sender, TextChangedEventArgs e)
    {
        ActualizarCalculos();
    }

    private void RechazadoCheckBox_CheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        CausaRechazoLabel.IsVisible = e.Value;
        CausaRechazoPicker.IsVisible = e.Value;
        if (!e.Value) CausaRechazoPicker.SelectedIndex = -1;
    }

    private async void cmdCrear_Clicked(object? sender, EventArgs e)
    {
        try
        {
            database.InsertarBonche(LeerPantalla());
            await DisplayAlertAsync("Éxito", "Bonche creado con éxito", "OK");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", "Error al crear el bonche. " + ex.Message, "OK");
        }
    }

    private async void cmdActualizar_Clicked(object? sender, EventArgs e)
    {
        try
        {
            bool actualizado = database.ActualizarBonche(LeerPantalla());
            if (actualizado)
            {
                await DisplayAlertAsync("Éxito", "Bonche actualizado con éxito", "OK");
                await Navigation.PopAsync();
            }
            else
                await DisplayAlertAsync("Información", "No se pudo actualizar el bonche", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", "Error al actualizar el bonche. " + ex.Message, "OK");
        }
    }

    private async void cmdBorrar_Clicked(object? sender, EventArgs e)
    {
        try
        {
            bool eliminado = database.EliminarBonche(Convert.ToInt32(IdEntry.Text));
            if (eliminado)
            {
                await DisplayAlertAsync("Éxito", "Bonche eliminado con éxito", "OK");
                await Navigation.PopAsync();
            }
            else
                await DisplayAlertAsync("Información", "No se pudo eliminar el bonche", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", "Error al borrar el bonche. " + ex.Message, "OK");
        }
    }

    private void cmdVolver_Clicked(object? sender, EventArgs e)
    {
        Navigation.PopAsync();
    }
}
