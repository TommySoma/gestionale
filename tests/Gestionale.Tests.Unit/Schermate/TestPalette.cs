using Avalonia.Media;
using Avalonia.Styling;
using Gestionale.Desktop.Tema;

namespace Gestionale.Tests.Unit.Schermate;

/// <summary>
/// Ogni palette definisce tutti i colori, nelle due modalità, con contrasti almeno AA:
/// 4,5:1 per il testo, 3:1 per icone e filetti (WCAG 2.1, 1.4.3 e 1.4.11).
/// </summary>
public sealed class TestPalette
{
    private static readonly string[] s_colori =
    [
        "Accento", "AccentoScuro", "AccentoTenue", "AccentoDisabilitato", "TestoSuAccento", "TitoloRiga",
        "Sfondo", "CellaOggi", "Superficie", "Bordo", "BordoCampo", "Divisore",
        "Testo", "TestoSecondario", "TestoTenue", "Secondario", "SecondarioTenue", "Terziario",
        "SfondoBarra", "TestoBarra", "TestoBarraTenue", "VoceBarraAttiva",
    ];

    private static readonly (string Primo, string Fondo, double Minimo)[] s_coppie =
    [
        ("Testo", "Superficie", 7), ("Testo", "Sfondo", 7), ("Testo", "CellaOggi", 4.5),
        ("TestoSecondario", "Superficie", 4.5), ("TestoTenue", "Superficie", 4.5), ("TestoTenue", "Sfondo", 4.5),
        ("Accento", "Superficie", 4.5), ("Accento", "AccentoTenue", 4.5), ("TitoloRiga", "Superficie", 4.5),
        ("Secondario", "Superficie", 4.5), ("Secondario", "Sfondo", 4.5), ("Secondario", "SecondarioTenue", 4.5),
        ("TestoSuAccento", "Accento", 4.5),
        ("TestoBarra", "SfondoBarra", 4.5), ("TestoBarra", "VoceBarraAttiva", 4.5), ("TestoBarraTenue", "SfondoBarra", 4.5),
        ("Terziario", "SfondoBarra", 3), ("Terziario", "VoceBarraAttiva", 3),
    ];

    public static TheoryData<string> Codici => [.. CatalogoPalette.Tutte.Select(p => p.Codice)];

    [Theory]
    [MemberData(nameof(Codici))]
    public Task La_palette_ha_tutti_i_colori_con_contrasti_sufficienti(string codice) => Schermate.Esegui(() =>
    {
        var risorse = CatalogoPalette.Trova(codice).Carica();
        var problemi = new List<string>();

        foreach (var variante in new[] { ThemeVariant.Light, ThemeVariant.Dark })
        {
            Color Colore(string chiave) => risorse.TryGetResource(chiave, variante, out var valore) && valore is ISolidColorBrush pennello
                ? pennello.Color
                : throw new Xunit.Sdk.XunitException($"{codice}: manca {chiave} nella modalità {variante}.");

            Assert.All(s_colori, chiave => Colore(chiave));
            problemi.AddRange(s_coppie
                .Select(c => (c.Primo, c.Fondo, c.Minimo, Rapporto: Contrasto(Colore(c.Primo), Colore(c.Fondo))))
                .Where(c => c.Rapporto < c.Minimo)
                .Select(c => $"{variante} {c.Primo} su {c.Fondo}: {c.Rapporto:0.00} < {c.Minimo}"));
        }

        // Il pannello delle schermate di accesso e l'accento dei controlli Fluent non dipendono dalla modalità.
        Assert.True(risorse.TryGetResource("SystemAccentColor", null, out var accentoFluent) && accentoFluent is Color);
        Assert.True(risorse.TryGetResource("SfondoMarca", null, out var marca) && marca is ISolidColorBrush);
        Assert.True(risorse.TryGetResource("AccentoSuScuro", null, out var suMarca) && suMarca is ISolidColorBrush);
        Assert.True(risorse.TryGetResource("LogoMarca", null, out var logo) && logo is ISolidColorBrush);
        var rapportoMarca = Contrasto(((ISolidColorBrush)suMarca!).Color, ((ISolidColorBrush)marca!).Color);
        if (rapportoMarca < 4.5)
        {
            problemi.Add($"AccentoSuScuro su SfondoMarca: {rapportoMarca:0.00} < 4.5");
        }

        Assert.Empty(problemi);
        return Task.CompletedTask;
    });

    [Fact]
    public void Il_catalogo_ha_codici_distinti_e_un_codice_sconosciuto_torna_alla_predefinita()
    {
        Assert.Equal(CatalogoPalette.Tutte.Count, CatalogoPalette.Tutte.Select(p => p.Codice).Distinct().Count());
        Assert.Same(CatalogoPalette.BluNotte, CatalogoPalette.Trova("viola"));
        Assert.Same(CatalogoPalette.BluNotte, CatalogoPalette.Trova(null));
        Assert.Equal("grafite", CatalogoPalette.Trova("grafite").Codice);
    }

    private static double Contrasto(Color a, Color b)
    {
        static double Luminanza(Color c)
        {
            static double Canale(byte v)
            {
                var x = v / 255.0;
                return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
            }

            return (0.2126 * Canale(c.R)) + (0.7152 * Canale(c.G)) + (0.0722 * Canale(c.B));
        }

        var (chiara, scura) = (Luminanza(a), Luminanza(b));
        return (Math.Max(chiara, scura) + 0.05) / (Math.Min(chiara, scura) + 0.05);
    }
}
