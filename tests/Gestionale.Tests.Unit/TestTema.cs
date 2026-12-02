using Avalonia;
using Avalonia.Controls;
using Gestionale.Desktop.Controlli;
using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Tema;

namespace Gestionale.Tests.Unit;

/// <summary>Colori dei distintivi di stato e colonne del calendario.</summary>
public sealed class TestTema
{
    [Fact]
    public void Ogni_stato_ha_il_suo_tono()
    {
        Assert.Equal("inRegola", Distintivo.Classe(Testi.StatoAttivo));
        Assert.Equal("inRegola", Distintivo.Classe(Testi.StatoRapportoFirmato));
        Assert.Equal("accento", Distintivo.Classe(Testi.StatoIntervento_pianificato));
        Assert.Equal("accento", Distintivo.Classe(Testi.StatoDicoEmessa));
        Assert.Equal("inScadenza", Distintivo.Classe(Testi.StatoIntervento_in_corso));
        Assert.Equal("inScadenza", Distintivo.Classe(Testi.StatoPreventivoScaduto));
        Assert.Equal("scaduta", Distintivo.Classe(Testi.StatoPreventivoRifiutato));

        // Bozze, annullati e dismessi restano neutri, come un testo sconosciuto.
        Assert.Null(Distintivo.Classe(Testi.StatoRapportoBozza));
        Assert.Null(Distintivo.Classe(Testi.StatoIntervento_annullato));
        Assert.Null(Distintivo.Classe(Testi.StatoDismesso));
        Assert.Null(Distintivo.Classe("qualcosa d'altro"));
        Assert.Null(Distintivo.Classe(null));
    }

    [Fact]
    public Task Il_distintivo_cambia_colore_con_lo_stato() => Schermate.Schermate.Esegui(() =>
    {
        var bordo = new Border();
        Distintivo.SetStato(bordo, Testi.StatoAttivo);
        Assert.Contains("inRegola", bordo.Classes);

        Distintivo.SetStato(bordo, Testi.StatoDismesso);
        Assert.DoesNotContain("inRegola", bordo.Classes);
        Assert.DoesNotContain("accento", bordo.Classes);
        return Task.CompletedTask;
    });

    [Fact]
    public Task In_settimana_sabato_e_domenica_sono_piu_stretti() => Schermate.Schermate.Esegui(() =>
    {
        var pannello = new ColonneGiorni();
        for (var i = 0; i < 7; i++)
        {
            pannello.Children.Add(new Border());
        }

        pannello.Measure(new Size(1000, 100));
        pannello.Arrange(new Rect(0, 0, 1000, 100));

        var feriale = pannello.Children[0].Bounds.Width;
        var sabato = pannello.Children[5].Bounds.Width;
        Assert.Equal(1000 / (5 + (2 * ColonneGiorni.PesoFestivo)), feriale, tolerance: 1);
        Assert.Equal(feriale * ColonneGiorni.PesoFestivo, sabato, tolerance: 1);
        Assert.Equal(1000, pannello.Children[6].Bounds.Right, tolerance: 1);
        return Task.CompletedTask;
    });

    [Fact]
    public Task Un_giorno_solo_prende_tutta_la_larghezza() => Schermate.Schermate.Esegui(() =>
    {
        var pannello = new ColonneGiorni();
        pannello.Children.Add(new Border());

        pannello.Measure(new Size(800, 100));
        pannello.Arrange(new Rect(0, 0, 800, 100));

        Assert.Equal(800, pannello.Children[0].Bounds.Width, tolerance: 1);
        return Task.CompletedTask;
    });
}
