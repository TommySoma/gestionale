using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Servizi;
using Gestionale.Desktop.ViewModels;

namespace Gestionale.Tests.Unit.Schermate;

/// <summary>M4b: dichiarazione di conformità (DM 37/08) nel client, dall'elenco al deposito.</summary>
public sealed class TestSchermateDichiarazioni
{
    private static readonly Permesso[] s_ufficio =
    [
        .. Schermate.ResponsabileTecnico,
        new("dichiarazioni_conformita.lettura", "tutti"),
        new("dichiarazioni_conformita.scrittura", "tutti"),
        new("dichiarazioni_conformita.firma", "tutti"),
        new("azienda.lettura", "tutti"),
        new("azienda.scrittura", "tutti"),
    ];

    private static readonly Permesso[] s_tecnico =
        [.. Schermate.Tecnico, new("dichiarazioni_conformita.lettura", "propri")];

    private static bool Scritto(string percorso, string? contiene = null)
    {
        lock (DatiFittizi.ScrittureDico)
        {
            return DatiFittizi.ScrittureDico.Any(s => s.Percorso == percorso
                && (contiene is null || (s.Corpo?.Contains(contiene, StringComparison.Ordinal) ?? false)));
        }
    }

    [Fact]
    public Task Elenco_con_il_deposito_vicino() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriAsync(s_ufficio);
        Assert.True(shell.VedeDichiarazioni && shell.CompilaDichiarazioni && shell.FirmaDichiarazioni);

        await shell.ApriDichiarazioniCommand.ExecuteAsync(null);
        var elenco = Assert.IsType<DichiarazioniViewModel>(shell.Contenuto);
        Schermate.Attendi();
        var testi = Schermate.Salva(finestra, "54-dichiarazioni");

        Assert.Equal(3, elenco.Righe.Count);
        Assert.Contains(Testi.DichiarazioniTitolo, testi);
        var firmata = elenco.Righe.Single(r => r.Id == DatiFittizi.DicoFirmata);
        Assert.Equal("n. 3/2027", firmata.Numero);
        Assert.True(firmata.DepositoVicino);
        Assert.Equal(Testi.DichiarazioneSenzaNumero, elenco.Righe.Single(r => r.Id == DatiFittizi.DicoBozza).Numero);

        // "Da depositare" non è uno stato: esclude la bozza e quella già depositata.
        elenco.FiltroDaDepositare = true;
        Assert.Equal(DatiFittizi.DicoFirmata, Assert.Single(elenco.Righe).Id);
        elenco.FiltroBozze = true;
        Assert.Equal(DatiFittizi.DicoBozza, Assert.Single(elenco.Righe).Id);
    });

    [Fact]
    public Task Bozza_con_i_dati_da_completare_poi_emessa() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriAsync(s_ufficio);
        await shell.ApriDichiarazioneAsync(DatiFittizi.DicoBozza);
        var scheda = Assert.IsType<SchedaDichiarazioneViewModel>(shell.Contenuto);
        Schermate.Attendi();
        var testi = Schermate.Salva(finestra, "55-dichiarazione-bozza");

        Assert.Null(scheda.Errore);
        Assert.True(scheda.PuoModificare && scheda.PuoEmettere && scheda.PuoEliminare);
        Assert.False(scheda.PuoCaricareFirmata || scheda.PuoDepositare || scheda.PuoAnnullare);
        Assert.Equal(3, scheda.ErroriBloccanti.Count);
        Assert.Single(scheda.Avvisi);
        Assert.False(scheda.PronteEmissione);
        Assert.Contains(Testi.PrimaDiEmettere, testi);

        // Tutti gli allegati del decreto, anche quelli che la bozza non ha ancora.
        Assert.Equal(["progetto", "relazione_materiali", "schema_impianto", "certificato_requisiti"], scheda.Allegati.Select(a => a.Tipo));
        var certificato = scheda.Allegati.Single(a => a.Tipo == FormatoDichiarazioni.Certificato);
        Assert.Contains(certificato.Documenti, d => d.Id == DatiFittizi.CertificatoRequisiti);
        Assert.Equal("Paolo Gialli", scheda.Dichiarante?.Nome);
        Assert.Equal("Marco Bianchi", scheda.ResponsabileTecnico?.Nome);

        scheda.UsoEdificio = scheda.UsiEdificio.Single(u => u.Codice == "civile");
        certificato.Documento = certificato.Documenti.Single(d => d.Id == DatiFittizi.CertificatoRequisiti);
        scheda.AggiungiFacoltativoCommand.Execute(null);
        scheda.Allegati[^1].Descrizione = "Libretto dell'impianto";
        await scheda.EmettiCommand.ExecuteAsync(null);

        var percorso = $"/api/dichiarazioni/{DatiFittizi.DicoBozza}";
        Assert.True(Scritto(percorso, "\"usoEdificio\":\"civile\""));
        Assert.True(Scritto(percorso + "/allegati", $"\"documentoId\":\"{DatiFittizi.CertificatoRequisiti}\""));
        Assert.True(Scritto(percorso + "/allegati", "\"descrizione\":\"Libretto dell"));
        Assert.True(Scritto(percorso + "/emissione"));
        Assert.Equal(Testi.DichiarazioneEmessa, scheda.Avviso);
    });

    [Fact]
    public Task Firmata_da_depositare() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriAsync(s_ufficio);
        await shell.ApriDichiarazioneAsync(DatiFittizi.DicoFirmata);
        var scheda = Assert.IsType<SchedaDichiarazioneViewModel>(shell.Contenuto);
        Schermate.Attendi();
        Schermate.Salva(finestra, "56-dichiarazione-firmata");

        Assert.True(scheda.SolaLettura);
        Assert.True(scheda.PuoDepositare && scheda.PuoAnnullare && scheda.DepositoVicino);
        Assert.False(scheda.PuoEmettere || scheda.PuoCaricareFirmata || scheda.PuoEliminare);
        Assert.Equal(2, scheda.Documenti.Count);
        Assert.Equal("dichiarazione-di-conformita-2027-0003.pdf", scheda.NomePdf);
        // Il documento collegato resta visibile anche se non è tra le scelte di una bozza.
        Assert.Equal("certificato-requisiti-prova.pdf", scheda.Allegati.Single(a => a.Tipo == FormatoDichiarazioni.Certificato).Documento.Nome);

        scheda.SegnaDepositoCommand.Execute(null);
        var deposito = Assert.IsType<DepositoDichiarazioneViewModel>(shell.Dialogo);
        Schermate.Attendi();
        Schermate.Salva(finestra, "57-deposito-dichiarazione");
        deposito.Protocollo = "SUE-PROVA-118";
        await deposito.SalvaCommand.ExecuteAsync(null);
        Assert.Null(deposito.Errore);
        Assert.True(Scritto($"/api/dichiarazioni/{DatiFittizi.DicoFirmata}/deposito", "\"depositataIl\":\"2027-01-13\""));
    });

    [Fact]
    public Task Il_tecnico_legge_soltanto() => Schermate.Esegui(async () =>
    {
        var (shell, _) = await Schermate.ApriComeAsync(DatiFittizi.TecnicoMarco, "Marco", "Bianchi", "tecnico", s_tecnico);
        Assert.True(shell.VedeDichiarazioni);
        Assert.False(shell.CompilaDichiarazioni || shell.FirmaDichiarazioni);

        await shell.ApriDichiarazioneAsync(DatiFittizi.DicoBozza);
        var scheda = Assert.IsType<SchedaDichiarazioneViewModel>(shell.Contenuto);
        Assert.False(scheda.PuoModificare || scheda.PuoEmettere || scheda.PuoEliminare);
        Assert.Empty(scheda.Dichiaranti);
    });

    [Fact]
    public Task Dalla_scheda_impianto_e_dall_intervento() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriAsync(s_ufficio);
        await shell.ApriImpiantoAsync(DatiFittizi.Caldaia);
        var impianto = Assert.IsType<SchedaImpiantoViewModel>(shell.Contenuto);
        Assert.Equal(2, impianto.Dichiarazioni.Count);
        Assert.True(impianto.PuoCreareDichiarazioni);

        await impianto.NuovaDichiarazioneCommand.ExecuteAsync(null);
        var nuova = Assert.IsType<NuovaDichiarazioneViewModel>(shell.Dialogo);
        // Solo le lettere gestite: c ed e.
        Assert.Equal(["c", "e"], nuova.Ambiti.Select(a => a.Codice));
        Assert.Null(nuova.Tipologia);
        Schermate.Attendi();
        Schermate.Salva(finestra, "58-nuova-dichiarazione");
        await nuova.SalvaCommand.ExecuteAsync(null);
        Assert.Equal(Testi.ScegliTipologiaLavori, nuova.Errore);

        // L'intervento chiuso ha già la sua bozza: si apre, non se ne crea un'altra.
        await shell.ApriInterventoAsync(DatiFittizi.InterventoChiuso);
        var intervento = Assert.IsType<SchedaInterventoViewModel>(shell.Contenuto);
        Assert.Equal(DatiFittizi.DicoBozza, intervento.DichiarazioneId);
        Assert.False(intervento.PuoCreareDichiarazione);
    });

    [Fact]
    public Task Iscrizioni_e_certificato_nei_dati_aziendali() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriAsync(s_ufficio);
        await shell.ApriDatiAziendaliCommand.ExecuteAsync(null);
        var dati = Assert.IsType<DatiAziendaliViewModel>(shell.Contenuto);
        Assert.Equal("certificato-requisiti-prova.pdf", Assert.Single(dati.CertificatiRequisiti).NomeOriginale);

        dati.SettoreAttivita = "Installazione di impianti termici (prova)";
        dati.RegistroImpreseCciaa = "Firenze";
        dati.RegistroImpreseNumero = "FI-PROVA-000";
        await dati.SalvaCommand.ExecuteAsync(null);
        Assert.Null(dati.Errore);
        Assert.True(Scritto("/api/azienda/iscrizioni", "\"registroImpreseCciaa\":\"Firenze\""));
        Assert.True(Scritto("/api/azienda/iscrizioni", "\"versione\":3"));
        Schermate.Attendi();
        Schermate.Salva(finestra, "59-iscrizioni-e-certificato");
    });
}
