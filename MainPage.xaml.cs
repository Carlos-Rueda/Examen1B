using Examen1B.Data;
using Examen1B.Model;

namespace Examen1B
{
    public partial class MainPage : ContentPage
    {
        private Database database;

        public MainPage()
        {
            InitializeComponent();
            database = new Database("examen.db");
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CajasCollectionView.ItemsSource = database.ObtenerCajas();
        }

        private void cmdNuevaCaja_Clicked(object? sender, EventArgs e)
        {
            Navigation.PushAsync(new CajaDetallePage(null));
        }

        private void cmdReporte_Clicked(object? sender, EventArgs e)
        {
            Navigation.PushAsync(new ReporteRechazosPage());
        }

        private void CajasCollectionView_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            Caja? cajaSeleccionada = (Caja?)e.CurrentSelection.FirstOrDefault();
            if (cajaSeleccionada == null) return;

            CajasCollectionView.SelectedItem = null;
            Navigation.PushAsync(new CajaDetallePage(cajaSeleccionada));
        }
    }
}
