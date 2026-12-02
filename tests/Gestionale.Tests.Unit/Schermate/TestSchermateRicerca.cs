using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.ViewModels;

namespace Gestionale.Tests.Unit.Schermate;

/// <summary>La ricerca globale in cima alla finestra: clienti, impianti e preventivi insieme, secondo i permessi.</summary>
public sealed class TestSchermateRicerca
{
    [Fact]
    public Task Ricerca_globale_per_l_ufficio() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriComeAsync(Guid.NewGuid(), "Paola", "Ferri", "amministrativo", Schermate.Amministrativo);
        await shell.ApriOggiCommand.ExecuteAsync(null);

        var ricerca = shell.Ricerca;
        Assert.True(ricerca.Attiva);
        Assert.Equal("Cerca clienti, impianti e preventivi…", ricerca.Suggerimento);

        ricerca.Testo = "Rossi";
        await ricerca.CercaAsync();
        Schermate.Attendi();
        var testi = Schermate.Salva(finestra, "60-ricerca-globale");

        Assert.True(ricerca.Aperta);
        Assert.Null(ricerca.Errore);
        Assert.Equal(
            [Testi.NavClienti, Testi.NavImpianti, Testi.NavPreventivi],
            ricerca.Risultati.Where(r => r.PrimoDelGruppo).Select(r => r.Gruppo));
        Assert.Contains("Rossi Mario", testi);
        Assert.Contains(Testi.RicercaTasti, testi);

        // Aprire un risultato porta alla scheda e svuota la casella.
        await ricerca.ApriCommand.ExecuteAsync(ricerca.Risultati.First(r => r.Gruppo == Testi.NavImpianti));
        Assert.IsType<SchedaImpiantoViewModel>(shell.Contenuto);
        Assert.Null(ricerca.Testo);
        Assert.False(ricerca.Aperta);
    });

    [Fact]
    public Task Il_tecnico_cerca_solo_gli_impianti() => Schermate.Esegui(async () =>
    {
        var (shell, _) = await Schermate.ApriComeAsync(DatiFittizi.TecnicoMarco, "Marco", "Bianchi", "tecnico", Schermate.Tecnico);

        var ricerca = shell.Ricerca;
        Assert.Equal("Cerca impianti…", ricerca.Suggerimento);
        ricerca.Testo = "Platani";
        await ricerca.CercaAsync();

        Assert.All(ricerca.Risultati, r => Assert.Equal(Testi.NavImpianti, r.Gruppo));
    });

    [Fact]
    public Task Con_un_carattere_non_cerca() => Schermate.Esegui(async () =>
    {
        var (shell, _) = await Schermate.ApriAsync(Schermate.ResponsabileTecnico);

        var ricerca = shell.Ricerca;
        ricerca.Testo = "R";
        await ricerca.CercaAsync();

        Assert.Empty(ricerca.Risultati);
        Assert.False(ricerca.Aperta);
    });
}
