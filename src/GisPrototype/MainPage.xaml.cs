namespace GisPrototype;

public partial class MainPage : ContentPage
{
    public MainPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            // Estilo 100 % local: sin servidores de teselas ni red.
            using var stream = await FileSystem.OpenAppPackageFileAsync("offline-style.json");
            using var reader = new StreamReader(stream);
            Map.StyleUrl = await reader.ReadToEndAsync();   // acepta JSON inline
            StatusLabel.Text = "Estilo local cargado (offline)";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Error: {ex.Message}";
        }
    }
}
