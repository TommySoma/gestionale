using Avalonia.Markup.Xaml.Styling;
using Gestionale.Desktop.Risorse;

namespace Gestionale.Desktop.Tema;

/// <summary>Una tavolozza di colori: un file in Tema/Palette con la versione chiara e quella scura.</summary>
public sealed record Palette(string Codice, string Nome, string File)
{
    private static readonly Uri s_base = new("avares://Gestionale.Desktop/");

    public Uri Indirizzo => new($"avares://Gestionale.Desktop/Tema/Palette/{File}.axaml");

    /// <summary>Un dizionario nuovo a ogni chiamata: lo stesso non può stare in due posti dell'albero.</summary>
    public ResourceInclude Carica() => new(s_base) { Source = Indirizzo };
}

public static class CatalogoPalette
{
    public static Palette BluNotte { get; } = new("blu-notte", Testi.PaletteBluNotte, "BluNotte");

    public static IReadOnlyList<Palette> Tutte { get; } =
    [
        BluNotte,
        new("petrolio", Testi.PalettePetrolio, "Petrolio"),
        new("grafite", Testi.PaletteGrafite, "Grafite"),
        new("bosco", Testi.PaletteBosco, "Bosco"),
        new("bordeaux", Testi.PaletteBordeaux, "Bordeaux"),
    ];

    /// <summary>Un codice sconosciuto o assente (impostazioni vecchie o rovinate) torna alla predefinita.</summary>
    public static Palette Trova(string? codice) => Tutte.FirstOrDefault(p => p.Codice == codice) ?? BluNotte;
}
