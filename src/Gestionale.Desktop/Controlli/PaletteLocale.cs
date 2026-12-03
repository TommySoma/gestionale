using Avalonia;
using Avalonia.Controls;
using Gestionale.Desktop.Tema;

namespace Gestionale.Desktop.Controlli;

/// <summary>
/// Disegna il contenuto con i colori di una palette diversa da quella dell'applicazione:
/// le risorse dinamiche dentro trovano prima quelle della palette indicata. Serve per le anteprime.
/// </summary>
public sealed class PaletteLocale : Decorator
{
    public static readonly StyledProperty<Palette?> PaletteProperty =
        AvaloniaProperty.Register<PaletteLocale, Palette?>(nameof(Palette));

    static PaletteLocale()
    {
        PaletteProperty.Changed.AddClassHandler<PaletteLocale>((controllo, _) => controllo.Aggiorna());
    }

    public Palette? Palette
    {
        get => GetValue(PaletteProperty);
        set => SetValue(PaletteProperty, value);
    }

    private void Aggiorna()
    {
        Resources.MergedDictionaries.Clear();
        if (Palette is { } palette)
        {
            Resources.MergedDictionaries.Add(palette.Carica());
        }
    }
}
