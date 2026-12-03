using Avalonia.Styling;
using Gestionale.Desktop.Tema;

namespace Gestionale.Desktop.Servizi;

/// <summary>Codici del tema salvati nelle impostazioni.</summary>
public static class CodiciTema
{
    public const string Sistema = "sistema";
    public const string Chiaro = "chiaro";
    public const string Scuro = "scuro";

    public static ThemeVariant Variante(string? codice) => codice switch
    {
        Chiaro => ThemeVariant.Light,
        Scuro => ThemeVariant.Dark,
        _ => ThemeVariant.Default,
    };

    public static string Normalizza(string? codice) => codice is Chiaro or Scuro ? codice : Sistema;
}

/// <summary>
/// Aspetto dell'interfaccia: la modalità (come il sistema operativo, chiara o scura) e la palette.
/// Le scelte restano nelle impostazioni del computer e valgono subito.
/// </summary>
public sealed class PreferenzaTema(IArchivioImpostazioni archivio, Action<ThemeVariant> applica, Action<Palette>? applicaPalette = null)
{
    public string Corrente => CodiciTema.Normalizza(archivio.Carica().Tema);

    public Palette Palette => CatalogoPalette.Trova(archivio.Carica().Palette);

    /// <summary>All'avvio: applica le scelte salvate.</summary>
    public void ApplicaSalvato()
    {
        applica(CodiciTema.Variante(Corrente));
        applicaPalette?.Invoke(Palette);
    }

    public void Imposta(string codice)
    {
        var normalizzato = CodiciTema.Normalizza(codice);
        var impostazioni = archivio.Carica();
        impostazioni.Tema = normalizzato;
        archivio.Salva(impostazioni);
        applica(CodiciTema.Variante(normalizzato));
    }

    public void ImpostaPalette(string codice)
    {
        var palette = CatalogoPalette.Trova(codice);
        var impostazioni = archivio.Carica();
        impostazioni.Palette = palette.Codice;
        archivio.Salva(impostazioni);
        applicaPalette?.Invoke(palette);
    }
}
