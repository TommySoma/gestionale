using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Servizi;
using Gestionale.Desktop.ViewModels;

namespace Gestionale.Desktop.Views;

/// <summary>Dati aziendali. Qui solo la scelta del PDF del certificato e la sua apertura.</summary>
public partial class DatiAziendaliView : UserControl
{
    private static readonly FilePickerFileType s_pdf = new(Testi.DocumentoPdf)
    {
        Patterns = ["*.pdf"],
        MimeTypes = ["application/pdf"],
        AppleUniformTypeIdentifiers = ["com.adobe.pdf"],
    };

    public DatiAziendaliView() => InitializeComponent();

    private DatiAziendaliViewModel? Dati => DataContext as DatiAziendaliViewModel;

    private async void CaricaCertificatoRequisiti_Click(object? sender, RoutedEventArgs e)
    {
        if (Dati is not { } dati || TopLevel.GetTopLevel(this)?.StorageProvider is not { } archivio)
        {
            return;
        }

        var scelti = await archivio.OpenFilePickerAsync(new FilePickerOpenOptions { Title = Testi.CaricaPdf, FileTypeFilter = [s_pdf] });
        if (scelti.Count == 0)
        {
            return;
        }

        var file = scelti[0];
        var proprieta = await file.GetBasicPropertiesAsync();
        if (proprieta.Size > (ulong)SchedaImpiantoViewModel.DimensioneMassimaDocumento)
        {
            dati.SegnalaFileTroppoGrande(file.Name);
            return;
        }

        await using var flusso = await file.OpenReadAsync();
        using var copia = new MemoryStream();
        await flusso.CopyToAsync(copia);
        await dati.CaricaCertificatoRequisitiAsync(copia.ToArray(), file.Name);
    }

    private async void ApriCertificatoRequisiti_Click(object? sender, RoutedEventArgs e)
    {
        if (Dati is not { } dati || (sender as Control)?.DataContext is not Documento documento
            || TopLevel.GetTopLevel(this)?.Launcher is not { } avvio)
        {
            return;
        }

        if (await dati.ContenutoCertificatoRequisitiAsync(documento) is not { } contenuto)
        {
            return;
        }

        var cartella = Path.Combine(Path.GetTempPath(), "Gestionale", documento.DocumentoId.ToString("N"));
        Directory.CreateDirectory(cartella);
        var percorso = Path.Combine(cartella, Path.GetFileName(documento.NomeOriginale));
        await File.WriteAllBytesAsync(percorso, contenuto);
        await avvio.LaunchFileInfoAsync(new FileInfo(percorso));
    }
}
