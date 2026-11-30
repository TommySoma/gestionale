using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Servizi;
using Gestionale.Desktop.ViewModels;

namespace Gestionale.Desktop.Views;

/// <summary>
/// Scheda della dichiarazione di conformità. Qui solo ciò che tocca il sistema
/// operativo: scegliere un PDF da caricare, salvare il PDF generato, aprire un documento.
/// </summary>
public partial class SchedaDichiarazioneView : UserControl
{
    private static readonly FilePickerFileType s_pdf = new(Testi.DocumentoPdf)
    {
        Patterns = ["*.pdf"],
        MimeTypes = ["application/pdf"],
        AppleUniformTypeIdentifiers = ["com.adobe.pdf"],
    };

    public SchedaDichiarazioneView() => InitializeComponent();

    private SchedaDichiarazioneViewModel? Scheda => DataContext as SchedaDichiarazioneViewModel;

    private async void ScaricaPdf_Click(object? sender, RoutedEventArgs e)
    {
        if (Scheda is not { } scheda || TopLevel.GetTopLevel(this)?.StorageProvider is not { } archivio)
        {
            return;
        }

        if (await scheda.PdfAsync() is not { } pdf)
        {
            return;
        }

        var file = await archivio.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Testi.ScaricaPdf,
            SuggestedFileName = scheda.NomePdf,
            DefaultExtension = "pdf",
            FileTypeChoices = [s_pdf],
        });
        if (file is null)
        {
            return;
        }

        await using (var flusso = await file.OpenWriteAsync())
        {
            await flusso.WriteAsync(pdf);
        }

        scheda.SegnalaPdfSalvato(file.TryGetLocalPath() ?? file.Name);
    }

    private async void CaricaDocumento_Click(object? sender, RoutedEventArgs e)
    {
        if (Scheda is { } scheda && await ScegliPdfAsync(Testi.CaricaPdf) is { } file)
        {
            await scheda.CaricaDocumentoAsync(file.Dati, file.Nome);
        }
    }

    private async void CaricaFirmata_Click(object? sender, RoutedEventArgs e)
    {
        if (Scheda is { } scheda && await ScegliPdfAsync(Testi.CaricaCopiaFirmata) is { } file)
        {
            await scheda.CaricaFirmataAsync(file.Dati, file.Nome);
        }
    }

    // Si apre una copia in una cartella temporanea dell'applicazione, con il programma predefinito.
    private async void ApriDocumento_Click(object? sender, RoutedEventArgs e)
    {
        if (Scheda is not { } scheda || (sender as Control)?.DataContext is not Documento documento
            || TopLevel.GetTopLevel(this)?.Launcher is not { } avvio)
        {
            return;
        }

        if (await scheda.ContenutoDocumentoAsync(documento) is not { } dati)
        {
            return;
        }

        var cartella = Path.Combine(Path.GetTempPath(), "Gestionale", documento.DocumentoId.ToString("N"));
        Directory.CreateDirectory(cartella);
        var percorso = Path.Combine(cartella, Path.GetFileName(documento.NomeOriginale));
        await File.WriteAllBytesAsync(percorso, dati);
        await avvio.LaunchFileInfoAsync(new FileInfo(percorso));
    }

    private async Task<(byte[] Dati, string Nome)?> ScegliPdfAsync(string titolo)
    {
        if (Scheda is not { } scheda || TopLevel.GetTopLevel(this)?.StorageProvider is not { } archivio)
        {
            return null;
        }

        var scelti = await archivio.OpenFilePickerAsync(new FilePickerOpenOptions { Title = titolo, FileTypeFilter = [s_pdf] });
        if (scelti.Count == 0)
        {
            return null;
        }

        var file = scelti[0];
        var proprieta = await file.GetBasicPropertiesAsync();
        if (proprieta.Size > (ulong)SchedaImpiantoViewModel.DimensioneMassimaDocumento)
        {
            scheda.SegnalaFileTroppoGrande(file.Name);
            return null;
        }

        await using var flusso = await file.OpenReadAsync();
        using var copia = new MemoryStream();
        await flusso.CopyToAsync(copia);
        return (copia.ToArray(), file.Name);
    }
}
