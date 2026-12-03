using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Gestionale.Desktop.Servizi;
using Gestionale.Desktop.ViewModels;
using Gestionale.Desktop.Views;

namespace Gestionale.Desktop;

public partial class App : Application
{
    private ClientApi? _api;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>La palette è il primo dizionario unito delle risorse: si sostituisce e le viste si aggiornano da sole.</summary>
    public void ApplicaPalette(Tema.Palette palette) => Resources.MergedDictionaries[0] = palette.Carica();

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _api = new ClientApi(Portachiavi.DelSistema(), TimeProvider.System);
            var archivio = ArchivioImpostazioniSuFile.Predefinito();
            var tema = new PreferenzaTema(archivio, variante => RequestedThemeVariant = variante, ApplicaPalette);
            tema.ApplicaSalvato();
            var principale = new MainViewModel(_api, archivio, tema);

            desktop.MainWindow = new MainWindow { DataContext = principale };
            desktop.Exit += (_, _) => _api.Dispose();
            _ = principale.AvviaAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
