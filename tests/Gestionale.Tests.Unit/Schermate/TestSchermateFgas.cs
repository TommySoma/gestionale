using System.Globalization;
using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Servizi;
using Gestionale.Desktop.ViewModels;

namespace Gestionale.Tests.Unit.Schermate;

/// <summary>M4b: registro F-Gas nella scheda impianto e nell'intervento, Banca dati FGAS assistita e certificati.</summary>
public sealed class TestSchermateFgas
{
    private static readonly Permesso[] s_ufficioFgas =
        [.. Schermate.ResponsabileTecnico, new("fgas.lettura", "tutti"), new("fgas.scrittura", "tutti")];

    private static readonly Permesso[] s_tecnicoFgas =
        [.. Schermate.Tecnico, new("fgas.lettura", "propri"), new("fgas.scrittura", "propri")];

    [Fact]
    public Task Registro_nella_scheda_impianto() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriAsync(s_ufficioFgas);
        await shell.ApriImpiantoAsync(DatiFittizi.Climatizzatore);
        var scheda = Assert.IsType<SchedaImpiantoViewModel>(shell.Contenuto);
        Schermate.Attendi();
        var testi = Schermate.Salva(finestra, "49-registro-fgas-impianto");

        var apparecchiatura = Assert.Single(scheda.Fgas);
        Assert.True(apparecchiatura.GasDaVerificare);
        Assert.Contains("3,2 kg", apparecchiatura.Dettaglio, StringComparison.Ordinal);
        Assert.Contains("6,68 t CO₂ eq.", apparecchiatura.Dettaglio, StringComparison.Ordinal);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, Testi.ControlloPerditeOgni, 12), apparecchiatura.Controllo);
        Assert.False(apparecchiatura.PuoEliminare);

        // Dal più recente: la riparazione non ancora comunicata, con il termine passato.
        var riparazione = apparecchiatura.Operazioni[0];
        Assert.True(riparazione.TermineSuperato);
        Assert.True(riparazione.PuoAnnullare);
        var controllo = apparecchiatura.Operazioni[1];
        Assert.False(controllo.PuoAnnullare);
        Assert.Contains(Testi.NessunaPerdita, controllo.Dettaglio, StringComparison.Ordinal);
        Assert.Contains(Testi.AvvisoGasDaVerificare, testi);

        // Lo split non ha ancora un'apparecchiatura: si aggiunge solo su di lui.
        Assert.True(scheda.PuoAggiungereFgas);
        await scheda.AggiungiApparecchiaturaCommand.ExecuteAsync(null);
        var editor = Assert.IsType<EditorApparecchiaturaViewModel>(shell.Dialogo);
        Assert.Equal(DatiFittizi.GeneratoreSplit, Assert.Single(editor.Generatori).Id);
        Schermate.Attendi();
        Schermate.Salva(finestra, "50-apparecchiatura-fgas");

        editor.GasScelto = editor.Gas[0];
        editor.CaricaKg = "0,9";
        editor.EdificioResidenziale = true;
        await editor.SalvaCommand.ExecuteAsync(null);
        Assert.Null(editor.Errore);
        Assert.Contains("\"caricaKg\":0.9", DatiFittizi.UltimaScritturaFgas, StringComparison.Ordinal);
        Assert.Contains("\"edificioResidenziale\":true", DatiFittizi.UltimaScritturaFgas, StringComparison.Ordinal);
    });

    [Fact]
    public Task Carica_non_numerica_non_parte() => Schermate.Esegui(async () =>
    {
        var (shell, _) = await Schermate.ApriAsync(s_ufficioFgas);
        await shell.ApriImpiantoAsync(DatiFittizi.Climatizzatore);
        var scheda = Assert.IsType<SchedaImpiantoViewModel>(shell.Contenuto);
        await scheda.ModificaApparecchiaturaCommand.ExecuteAsync(scheda.Fgas[0]);
        var editor = Assert.IsType<EditorApparecchiaturaViewModel>(shell.Dialogo);
        Assert.False(editor.Nuova);
        Assert.Equal("3,2", editor.CaricaKg);

        editor.CaricaKg = "tre chili";
        await editor.SalvaCommand.ExecuteAsync(null);
        Assert.Equal(Testi.QuantitaNonNumerica, editor.Errore);
    });

    [Fact]
    public Task Operazione_registrata_dall_intervento() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriAsync(s_ufficioFgas);
        await shell.ApriInterventoAsync(DatiFittizi.InterventoFgas);
        var scheda = Assert.IsType<SchedaInterventoViewModel>(shell.Contenuto);
        Assert.True(scheda.HaFgas);
        Assert.True(scheda.PuoRegistrareFgas);
        // Solo le operazioni di questo intervento.
        Assert.Equal(DatiFittizi.OperazioneDaComunicare, Assert.Single(scheda.OperazioniFgas).Dati.InterventoFgasId);

        await scheda.RegistraOperazioneFgasCommand.ExecuteAsync(null);
        var dialogo = Assert.IsType<OperazioneFgasViewModel>(shell.Dialogo);
        Assert.Equal("riparazione", dialogo.Tipo.Codice);
        Assert.Equal(DatiFittizi.ApparecchiaturaPdc, dialogo.Apparecchiatura?.Id);
        Assert.Equal(DatiFittizi.TecnicoMarco, dialogo.Tecnico?.Id);
        Assert.True(dialogo.SceglieTecnico);

        // Il ricontrollo dopo la riparazione: chiede l'esito.
        dialogo.Tipo = dialogo.Tipi.First(t => t.Codice == "controllo_perdite");
        Assert.True(dialogo.ChiedeEsito);
        dialogo.EsitoNessunaPerdita = true;
        Schermate.Attendi();
        Schermate.Salva(finestra, "51-operazione-fgas");

        await dialogo.SalvaCommand.ExecuteAsync(null);
        Assert.Null(dialogo.Errore);
        Assert.Contains("\"tipo\":\"controllo_perdite\"", DatiFittizi.UltimaScritturaFgas, StringComparison.Ordinal);
        Assert.Contains("\"perditaRilevata\":false", DatiFittizi.UltimaScritturaFgas, StringComparison.Ordinal);
        Assert.Contains($"\"interventoId\":\"{DatiFittizi.InterventoFgas}\"", DatiFittizi.UltimaScritturaFgas, StringComparison.Ordinal);
    });

    [Fact]
    public Task Il_tecnico_registra_a_proprio_nome() => Schermate.Esegui(async () =>
    {
        var (tecnico, _) = await Schermate.ApriComeAsync(DatiFittizi.TecnicoMarco, "Marco", "Bianchi", "tecnico", s_tecnicoFgas);
        Assert.False(tecnico.VedeComunicazioniFgas);
        Assert.False(tecnico.GestisceFgas);

        await tecnico.ApriInterventoAsync(DatiFittizi.InterventoFgas);
        var scheda = Assert.IsType<SchedaInterventoViewModel>(tecnico.Contenuto);
        Assert.False(scheda.OperazioniFgas[0].PuoAnnullare);
        await scheda.RegistraOperazioneFgasCommand.ExecuteAsync(null);
        var dialogo = Assert.IsType<OperazioneFgasViewModel>(tecnico.Dialogo);
        Assert.False(dialogo.SceglieTecnico);

        dialogo.Tipo = dialogo.Tipi.First(t => t.Codice == "manutenzione");
        await dialogo.SalvaCommand.ExecuteAsync(null);
        Assert.Contains("\"tecnicoUtenteId\":null", DatiFittizi.UltimaScritturaFgas, StringComparison.Ordinal);
    });

    [Fact]
    public Task Banca_dati_con_i_dati_da_ricopiare() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriAsync(s_ufficioFgas);
        Assert.True(shell.VedeComunicazioniFgas);
        await shell.ApriComunicazioniFgasCommand.ExecuteAsync(null);
        var pagina = Assert.IsType<ComunicazioniFgasViewModel>(shell.Contenuto);
        Schermate.Attendi();
        var testi = Schermate.Salva(finestra, "52-banca-dati-fgas");

        Assert.Equal(2, pagina.Righe.Count);
        // Il termine più vicino prima.
        Assert.Equal("installazione", pagina.Righe[0].Dati.Tipo);
        Assert.All(pagina.Righe, r => Assert.True(r.TermineSuperato));
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, Testi.RiepilogoComunicazioniFgas, 2, 2), pagina.Riepilogo);
        Assert.Contains("FGAS-PROVA-0001", testi);
        Assert.Contains("PER-PROVA-017", testi);

        pagina.SegnaComunicataCommand.Execute(pagina.Righe[1]);
        var dialogo = Assert.IsType<SegnaComunicataViewModel>(shell.Dialogo);
        await dialogo.SalvaCommand.ExecuteAsync(null);
        Assert.Null(dialogo.Errore);
        Assert.Contains("\"comunicatoIl\":\"2027-01-13\"", DatiFittizi.UltimaScritturaFgas, StringComparison.Ordinal);

        pagina.AncheComunicate = true;
        await pagina.CaricaAsync();
        Assert.Contains(pagina.Righe, r => r.Comunicata);
        Assert.True(pagina.Righe[^1].Comunicata);
    });

    [Fact]
    public Task Certificati_nei_dati_aziendali() => Schermate.Esegui(async () =>
    {
        var (shell, finestra) = await Schermate.ApriComeAsync(Guid.NewGuid(), "Mario", "Rossi", "titolare",
            [.. s_ufficioFgas, new("azienda.lettura", "tutti"), new("azienda.scrittura", "tutti")]);
        await shell.ApriDatiAziendaliCommand.ExecuteAsync(null);
        var dati = Assert.IsType<DatiAziendaliViewModel>(shell.Contenuto);
        Assert.Equal(3, dati.Certificati.Count);
        Assert.Equal(Testi.CertificatoDellImpresa, dati.Certificati[0].Titolare);
        var sara = dati.Certificati.Single(c => c.Titolare == "Sara Neri");
        Assert.True(sara.Scaduto);

        await dati.AggiungiCertificatoCommand.ExecuteAsync(null);
        var editor = Assert.IsType<EditorCertificazioneViewModel>(shell.Dialogo);
        Assert.Null(editor.Titolare.Id);
        editor.Titolare = editor.Titolari.First(t => t.Id == DatiFittizi.TecnicoSara);
        editor.Numero = " PER-PROVA-031 ";
        editor.ScadeIl = new DateTime(2036, 12, 31);
        Schermate.Attendi();
        Schermate.Salva(finestra, "53-certificato-fgas");

        await editor.SalvaCommand.ExecuteAsync(null);
        Assert.Null(editor.Errore);
        Assert.Contains($"\"utenteId\":\"{DatiFittizi.TecnicoSara}\"", DatiFittizi.UltimaScritturaFgas, StringComparison.Ordinal);
        Assert.Contains("\"numero\":\"PER-PROVA-031\"", DatiFittizi.UltimaScritturaFgas, StringComparison.Ordinal);
    });
}
