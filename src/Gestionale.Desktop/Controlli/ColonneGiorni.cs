using Avalonia;
using Avalonia.Controls;

namespace Gestionale.Desktop.Controlli;

/// <summary>
/// Dispone i giorni del calendario in colonne affiancate. Con sette giorni sabato e domenica
/// sono più stretti, così i giorni feriali, dove cade quasi tutto il lavoro, hanno più spazio.
/// Intestazione e righe dei tecnici usano lo stesso pannello e restano allineate.
/// </summary>
public sealed class ColonneGiorni : Panel
{
    /// <summary>Larghezza di sabato e domenica rispetto a un giorno feriale.</summary>
    public const double PesoFestivo = 0.55;

    private static double Peso(int indice, int giorni) => giorni == 7 && indice >= 5 ? PesoFestivo : 1;

    private IEnumerable<(Control Figlio, double X, double Larghezza)> Colonne(double larghezza)
    {
        var giorni = Children.Count;
        var totale = Enumerable.Range(0, giorni).Sum(i => Peso(i, giorni));
        var x = 0.0;
        for (var i = 0; i < giorni; i++)
        {
            var l = totale > 0 ? larghezza * Peso(i, giorni) / totale : 0;
            yield return (Children[i], x, l);
            x += l;
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var larghezza = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;
        var altezza = 0.0;
        foreach (var (figlio, _, l) in Colonne(larghezza))
        {
            figlio.Measure(new Size(l, availableSize.Height));
            altezza = Math.Max(altezza, figlio.DesiredSize.Height);
        }

        return new Size(larghezza, altezza);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var (figlio, x, l) in Colonne(finalSize.Width))
        {
            figlio.Arrange(new Rect(x, 0, l, finalSize.Height));
        }

        return finalSize;
    }
}
