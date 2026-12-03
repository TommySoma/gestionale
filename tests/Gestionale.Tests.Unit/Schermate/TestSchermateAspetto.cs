using Avalonia.Media;
using Avalonia.Styling;
using Gestionale.Desktop;
using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Tema;
using Gestionale.Desktop.ViewModels;

namespace Gestionale.Tests.Unit.Schermate;

/// <summary>La finestra Aspetto e la pagina Oggi in ogni palette, in chiaro e in scuro.</summary>
public sealed class TestSchermateAspetto
{
    [Fact]
    public Task Finestra_aspetto() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriComeAsync(Guid.NewGuid(), "Paola", "Ferri", "amministrativo", Schermate.Amministrativo);
        await shell.ApriOggiCommand.ExecuteAsync(null);

        shell.ApriAspettoCommand.Execute(null);
        Schermate.Attendi();
        var testi = Schermate.Salva(finestra, "61-aspetto");

        var aspetto = Assert.IsType<AspettoViewModel>(shell.Dialogo);
        Assert.Equal(CatalogoPalette.Tutte.Count, aspetto.Palette.Count);
        Assert.True(Assert.Single(aspetto.Palette, p => p.Scelta).Palette == CatalogoPalette.BluNotte);
        Assert.True(aspetto.ModalitaSistema);
        Assert.Contains(Testi.Aspetto, testi);
        Assert.All(CatalogoPalette.Tutte, p => Assert.Contains(p.Nome, testi));
    });

    [Fact]
    public Task Oggi_in_ogni_palette() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriComeAsync(Guid.NewGuid(), "Paola", "Ferri", "amministrativo", Schermate.Amministrativo);
        await shell.ApriOggiCommand.ExecuteAsync(null);
        shell.ApriAspettoCommand.Execute(null);
        var aspetto = Assert.IsType<AspettoViewModel>(shell.Dialogo);
        var accenti = new HashSet<Color>();

        try
        {
            foreach (var voce in aspetto.Palette)
            {
                // La scelta vale subito; la finestra si chiude per vedere la pagina intera.
                aspetto.ScegliPaletteCommand.Execute(voce);
                Assert.True(voce.Scelta);
                Assert.Single(aspetto.Palette, p => p.Scelta);
                shell.ChiudiDialogo();
                Schermate.Attendi();
                Schermate.Salva(finestra, $"62-palette-{voce.Palette.Codice}");

                Assert.True(Avalonia.Application.Current!.TryGetResource("Accento", ThemeVariant.Light, out var accento));
                accenti.Add(Assert.IsAssignableFrom<ISolidColorBrush>(accento).Color);
            }
        }
        finally
        {
            // Le prove condividono l'applicazione: si torna alla palette predefinita.
            ((App)Avalonia.Application.Current!).ApplicaPalette(CatalogoPalette.BluNotte);
        }

        // Ogni palette ha davvero cambiato i colori dell'applicazione.
        Assert.Equal(CatalogoPalette.Tutte.Count, accenti.Count);
    });
}
