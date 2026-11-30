using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Gestionale.Api.Endpoint;
using Gestionale.Application.Anagrafica;
using Gestionale.Application.Dichiarazioni;
using Gestionale.Application.Documenti;
using Gestionale.Application.Impianti;
using Npgsql;

namespace Gestionale.Tests.Integration;

/// <summary>
/// Dichiarazione di conformità dall'API al database: bozza su un intervento completato,
/// verifica, iscrizioni e certificato dell'impresa, allegati, emissione numerata, firma,
/// deposito, annullamento e permessi (ADR 0009).
/// </summary>
[Trait("Category", "Integration")]
public sealed class TestDichiarazioni(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string PasswordProva = "dico-di-prova-lunga";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DateOnly Oggi => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome")).DateTime);

    [Fact]
    public async Task Dalla_bozza_al_deposito()
    {
        using var titolare = api.Client(await api.TokenTitolareAsync());
        var tecnicoEmail = await api.CreaUtenteAsync("tecnico.dico@alfa.example", PasswordProva, "tecnico");
        var responsabileEmail = await api.CreaUtenteAsync("rt.dico@alfa.example", PasswordProva, "responsabile_tecnico");
        var (clienteId, impiantoId) = await ImpiantoAsync(titolare);
        var interventoId = await InterventoCompletatoAsync(titolare, impiantoId, await UtenteAsync(tecnicoEmail));

        // Solo le lettere c ed e, e solo su un intervento completato dello stesso impianto.
        Assert.Equal(HttpStatusCode.BadRequest, (await titolare.PostAsJsonAsync("/api/dichiarazioni",
            new { impiantoId, interventoId, ambito = "a", tipologia = "nuovo_impianto" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await titolare.PostAsJsonAsync("/api/dichiarazioni",
            new { impiantoId = Guid.NewGuid(), ambito = "c", tipologia = "nuovo_impianto" }, Ct)).StatusCode);
        var bozza = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PostAsJsonAsync("/api/dichiarazioni",
            new { impiantoId, interventoId, ambito = "c", tipologia = "nuovo_impianto" }, Ct));
        Assert.Null(bozza.Numero);

        var catalogo = (await titolare.GetFromJsonAsync<CatalogoDichiarazioni>("/api/dichiarazioni/catalogo", Ct))!;
        Assert.Equal(["c", "e"], catalogo.Ambiti.Where(a => a.Gestito).Select(a => a.Codice));

        // Chi può firmare: il titolare e il responsabile tecnico, non il tecnico.
        var firmatari = (await titolare.GetFromJsonAsync<List<Firmatario>>("/api/dichiarazioni/firmatari", Ct))!;
        var responsabileId = await UtenteAsync(responsabileEmail);
        var tecnicoId = await UtenteAsync(tecnicoEmail);
        Assert.Contains(firmatari, f => f.ResponsabileTecnico && f.UtenteId == responsabileId);
        Assert.Contains(firmatari, f => f.Titolare);
        Assert.DoesNotContain(firmatari, f => f.UtenteId == tecnicoId);

        // La bozza parte con il cliente dell'impianto come committente, elenca quello che manca e non si emette.
        var letta = await DichiarazioneAsync(titolare, bozza.Id);
        Assert.Contains(letta.Verifica, v => v.Codice == "uso_edificio" && v.Bloccante);
        Assert.DoesNotContain(letta.Verifica, v => v.Codice == "committente");
        var bloccata = await titolare.PostAsJsonAsync($"/api/dichiarazioni/{bozza.Id}/emissione", new { versione = letta.Versione }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, bloccata.StatusCode);
        Assert.Contains("uso dell", await bloccata.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal("bozza-di-dichiarazione-di-conformita.pdf", (await titolare.GetAsync($"/api/dichiarazioni/{bozza.Id}/pdf", Ct)).Content.Headers.ContentDisposition?.FileName);

        // Dati dell'impresa: sede, partita IVA, iscrizione e certificato dei requisiti.
        var azienda = (await titolare.GetFromJsonAsync<Azienda>("/api/azienda", Ct))!;
        var aggiornata = await LeggiAsync<RispostaScrittura>(await titolare.PutAsJsonAsync("/api/azienda", new
        {
            azienda.RagioneSociale,
            partitaIva = azienda.PartitaIva ?? "12345678903",
            azienda.CodiceFiscale,
            indirizzo = azienda.Indirizzo ?? "Via dei Termosifoni 1",
            cap = azienda.Cap ?? "50100",
            comune = azienda.Comune ?? "Firenze",
            provincia = azienda.Provincia ?? "FI",
            azienda.CodiceDittaSiert,
            versione = azienda.Versione,
        }, Ct));
        Assert.Equal(HttpStatusCode.BadRequest, (await titolare.PutAsJsonAsync("/api/azienda/iscrizioni",
            new { registroImpreseNumero = "FI-000000", versione = aggiornata.Versione }, Ct)).StatusCode);
        await LeggiAsync<RispostaScrittura>(await titolare.PutAsJsonAsync("/api/azienda/iscrizioni",
            new { settoreAttivita = "Impianti termici (prova)", registroImpreseCciaa = "Firenze", registroImpreseNumero = "FI-000000", versione = aggiornata.Versione }, Ct));
        Assert.Equal("FI-000000", (await titolare.GetFromJsonAsync<Azienda>("/api/azienda", Ct))!.RegistroImpreseNumero);

        Assert.Equal(HttpStatusCode.BadRequest, (await titolare.PostAsync("/api/azienda/certificati-requisiti",
            Modulo("non un pdf"u8.ToArray(), "visura.txt"), Ct)).StatusCode);
        var certificato = await LeggiAsync<Documento>(await titolare.PostAsync("/api/azienda/certificati-requisiti", Modulo(Pdf(), "visura.pdf"), Ct));
        Assert.Single((await titolare.GetFromJsonAsync<List<Documento>>("/api/azienda/certificati-requisiti", Ct))!);

        // Contenuto della bozza.
        var dati = new
        {
            tipologia = "nuovo_impianto",
            descrizioneImpianto = "Caldaia a condensazione con distribuzione a radiatori (prova)",
            committenteClienteId = clienteId,
            proprietarioClienteId = clienteId,
            usoEdificio = "civile",
            seguitaNormaTecnica = true,
            normeTecniche = "UNI di prova",
            materialiIdonei = true,
            controlloEsitoPositivo = true,
            relazioneMateriali = "Tubazioni in rame e raccorderia a pressare (prova)",
            dataFineLavori = Oggi,
            dichiaranteUtenteId = await UtenteAsync(ApiFixture.EmailTitolare),
            responsabileTecnicoId = await UtenteAsync(responsabileEmail),
            depositoRichiesto = true,
            versione = letta.Versione,
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await titolare.PutAsJsonAsync($"/api/dichiarazioni/{bozza.Id}",
            dati with { dataFineLavori = Oggi.AddDays(1) }, Ct)).StatusCode);
        var salvata = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PutAsJsonAsync($"/api/dichiarazioni/{bozza.Id}", dati, Ct));
        Assert.Equal(HttpStatusCode.Conflict, (await titolare.PutAsJsonAsync($"/api/dichiarazioni/{bozza.Id}", dati, Ct)).StatusCode);

        // Senza progetto né schema un nuovo impianto resta bloccato.
        var schema = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PostAsync(
            $"/api/dichiarazioni/{bozza.Id}/documenti", Modulo(Pdf(), "schema.pdf"), Ct));
        var senzaSchema = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PutAsJsonAsync($"/api/dichiarazioni/{bozza.Id}/allegati", new
        {
            versione = salvata.Versione,
            allegati = new object[]
            {
                new { tipoAllegato = "relazione_materiali", presente = true },
                new { tipoAllegato = "certificato_requisiti", presente = true, documentoId = certificato.DocumentoId },
            },
        }, Ct));
        letta = await DichiarazioneAsync(titolare, bozza.Id);
        Assert.Equal(["allegato_progetto"], letta.Verifica.Where(v => v.Bloccante).Select(v => v.Codice));

        Assert.Equal(HttpStatusCode.BadRequest, (await titolare.PutAsJsonAsync($"/api/dichiarazioni/{bozza.Id}/allegati", new
        {
            versione = senzaSchema.Versione,
            allegati = new object[] { new { tipoAllegato = "schema_impianto", presente = true, descrizione = "non ammessa" } },
        }, Ct)).StatusCode);
        var completa = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PutAsJsonAsync($"/api/dichiarazioni/{bozza.Id}/allegati", new
        {
            versione = senzaSchema.Versione,
            allegati = new object[]
            {
                new { tipoAllegato = "relazione_materiali", presente = true },
                new { tipoAllegato = "certificato_requisiti", presente = true, documentoId = certificato.DocumentoId },
                new { tipoAllegato = "schema_impianto", presente = true, documentoId = schema.Id },
            },
        }, Ct));
        letta = await DichiarazioneAsync(titolare, bozza.Id);
        Assert.DoesNotContain(letta.Verifica, v => v.Bloccante);
        Assert.Equal(3, letta.Allegati.Count(a => a.Presente));

        // Emissione: numero e dati congelati; dopo non si modifica più.
        var emessa = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PostAsJsonAsync(
            $"/api/dichiarazioni/{bozza.Id}/emissione", new { versione = completa.Versione }, Ct));
        Assert.Equal(1, emessa.Numero);
        letta = await DichiarazioneAsync(titolare, bozza.Id);
        Assert.Equal(("emessa", Oggi.Year), (letta.Stato, letta.Anno));
        Assert.NotNull(letta.DatiEmissione);
        var pdf = await titolare.GetAsync($"/api/dichiarazioni/{bozza.Id}/pdf", Ct);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"dichiarazione-di-conformita-{Oggi.Year}-0001.pdf", pdf.Content.Headers.ContentDisposition?.FileName);
        Assert.Equal(HttpStatusCode.Conflict, (await titolare.PutAsJsonAsync($"/api/dichiarazioni/{bozza.Id}",
            dati with { versione = emessa.Versione }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await titolare.DeleteAsync($"/api/dichiarazioni/{bozza.Id}?versione={emessa.Versione}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await titolare.PostAsync($"/api/dichiarazioni/{bozza.Id}/documenti", Modulo(Pdf(), "tardi.pdf"), Ct)).StatusCode);

        // Il certificato allegato a una dichiarazione emessa non si elimina.
        Assert.Equal(HttpStatusCode.Conflict, (await titolare.DeleteAsync(
            $"/api/azienda/certificati-requisiti/{certificato.DocumentoId}?versione={certificato.Versione}", Ct)).StatusCode);

        // Firma con la copia firmata, poi deposito.
        Assert.Equal(HttpStatusCode.BadRequest, (await titolare.PostAsync($"/api/dichiarazioni/{bozza.Id}/firma",
            Modulo("non un pdf"u8.ToArray(), "firmata.txt", versione: emessa.Versione), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await titolare.PostAsync($"/api/dichiarazioni/{bozza.Id}/firma",
            Modulo(Pdf(), "firmata.pdf", versione: emessa.Versione + 1), Ct)).StatusCode);
        var firmata = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PostAsync($"/api/dichiarazioni/{bozza.Id}/firma",
            Modulo(Pdf(), "firmata.pdf", versione: emessa.Versione), Ct));
        letta = await DichiarazioneAsync(titolare, bozza.Id);
        Assert.Equal("firmata", letta.Stato);
        var documenti = (await titolare.GetFromJsonAsync<List<Documento>>($"/api/dichiarazioni/{bozza.Id}/documenti", Ct))!;
        Assert.Equal(2, documenti.Count);
        var copia = await titolare.GetAsync($"/api/dichiarazioni/{bozza.Id}/documenti/{letta.DocumentoFirmatoId}/contenuto", Ct);
        Assert.Equal("application/pdf", copia.Content.Headers.ContentType?.MediaType);

        Assert.Equal(HttpStatusCode.BadRequest, (await titolare.PostAsJsonAsync($"/api/dichiarazioni/{bozza.Id}/deposito",
            new { versione = firmata.Versione, depositataIl = Oggi.AddDays(1) }, Ct)).StatusCode);
        var depositata = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PostAsJsonAsync($"/api/dichiarazioni/{bozza.Id}/deposito",
            new { versione = firmata.Versione, depositataIl = Oggi, protocollo = "PROT-PROVA-1" }, Ct));
        Assert.Equal("PROT-PROVA-1", (await DichiarazioneAsync(titolare, bozza.Id)).ProtocolloDeposito);

        // L'elenco la trova per impianto; l'annullamento vuole il motivo.
        Assert.Single((await titolare.GetFromJsonAsync<List<SintesiDichiarazione>>($"/api/dichiarazioni?impiantoId={impiantoId}", Ct))!);
        Assert.Equal(HttpStatusCode.BadRequest, (await titolare.PostAsJsonAsync($"/api/dichiarazioni/{bozza.Id}/annullamento",
            new { versione = depositata.Versione, motivo = " " }, Ct)).StatusCode);
        await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PostAsJsonAsync($"/api/dichiarazioni/{bozza.Id}/annullamento",
            new { versione = depositata.Versione, motivo = "Dati del committente errati (prova)" }, Ct));
        Assert.Equal("annullata", (await DichiarazioneAsync(titolare, bozza.Id)).Stato);

        // Una nuova bozza si elimina; la numerazione riparte dal successivo all'emissione.
        var seconda = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PostAsJsonAsync("/api/dichiarazioni",
            new { impiantoId, ambito = "e", tipologia = "manutenzione_straordinaria" }, Ct));
        Assert.Equal(HttpStatusCode.NoContent, (await titolare.DeleteAsync($"/api/dichiarazioni/{seconda.Id}?versione={seconda.Versione}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await titolare.GetAsync($"/api/dichiarazioni/{seconda.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task L_ufficio_legge_e_il_tecnico_vede_solo_le_sue()
    {
        using var titolare = api.Client(await api.TokenTitolareAsync());
        var tecnicoEmail = await api.CreaUtenteAsync("tecnico2.dico@alfa.example", PasswordProva, "tecnico");
        var altroEmail = await api.CreaUtenteAsync("tecnico3.dico@alfa.example", PasswordProva, "tecnico");
        var amministrativoEmail = await api.CreaUtenteAsync("amm.dico@alfa.example", PasswordProva, "amministrativo");
        var (_, impiantoId) = await ImpiantoAsync(titolare);
        var interventoId = await InterventoCompletatoAsync(titolare, impiantoId, await UtenteAsync(tecnicoEmail));
        var bozza = await LeggiAsync<RispostaScritturaDichiarazione>(await titolare.PostAsJsonAsync("/api/dichiarazioni",
            new { impiantoId, interventoId, ambito = "c", tipologia = "trasformazione" }, Ct));

        using var amministrativo = api.Client(await api.TokenAsync(amministrativoEmail, PasswordProva));
        Assert.Equal(HttpStatusCode.OK, (await amministrativo.GetAsync($"/api/dichiarazioni/{bozza.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await amministrativo.PostAsJsonAsync("/api/dichiarazioni",
            new { impiantoId, ambito = "c", tipologia = "trasformazione" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await amministrativo.PostAsJsonAsync($"/api/dichiarazioni/{bozza.Id}/emissione",
            new { versione = bozza.Versione }, Ct)).StatusCode);

        using var tecnico = api.Client(await api.TokenAsync(tecnicoEmail, PasswordProva));
        Assert.Equal(HttpStatusCode.OK, (await tecnico.GetAsync($"/api/dichiarazioni/{bozza.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await tecnico.DeleteAsync($"/api/dichiarazioni/{bozza.Id}?versione={bozza.Versione}", Ct)).StatusCode);

        using var altro = api.Client(await api.TokenAsync(altroEmail, PasswordProva));
        Assert.Equal(HttpStatusCode.NotFound, (await altro.GetAsync($"/api/dichiarazioni/{bozza.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await altro.GetAsync($"/api/dichiarazioni/{bozza.Id}/pdf", Ct)).StatusCode);
        Assert.Empty((await altro.GetFromJsonAsync<List<SintesiDichiarazione>>("/api/dichiarazioni", Ct))!);
    }

    private static async Task<Dichiarazione> DichiarazioneAsync(HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<Dichiarazione>($"/api/dichiarazioni/{id}", Ct))!;

    // Un impianto di riscaldamento di un cliente fittizio.
    private static async Task<(Guid Cliente, Guid Impianto)> ImpiantoAsync(HttpClient client)
    {
        var voci = (await client.GetFromJsonAsync<VociImpianti>("/api/impianti/voci", Ct))!;
        var cliente = await LeggiAsync<RispostaScrittura>(await client.PostAsJsonAsync("/api/clienti", new { tipo = "privato", nome = "Fittizio", cognome = "Dico" }, Ct));
        var sede = await LeggiAsync<RispostaScrittura>(await client.PostAsJsonAsync($"/api/clienti/{cliente.Id}/sedi",
            new { indirizzo = "Via del Caldo", civico = "7", cap = "50100", comune = "Firenze", provincia = "FI" }, Ct));
        var impianto = await LeggiAsync<RispostaScritturaImpianto>(await client.PostAsJsonAsync("/api/impianti",
            new { sedeId = sede.Id, tipoImpiantoId = voci.TipiImpianto.First(v => v.Codice == "prova_riscaldamento").Id }, Ct));
        return (cliente.Id, impianto.Id);
    }

    // Un'installazione di ieri, avviata e chiusa con esito risolto.
    private static async Task<Guid> InterventoCompletatoAsync(HttpClient client, Guid impiantoId, Guid tecnicoId)
    {
        var creato = await LeggiAsync<RispostaScritturaIntervento>(await client.PostAsJsonAsync("/api/interventi", new
        {
            impiantoId,
            tipo = "installazione",
            descrizione = "Installazione della caldaia (prova)",
            inizio = DateTimeOffset.UtcNow.AddDays(-1),
            fine = DateTimeOffset.UtcNow.AddDays(-1).AddHours(4),
            tecnicoUtenteId = tecnicoId,
        }, Ct));
        var avviato = await LeggiAsync<RispostaScritturaIntervento>(await client.PostAsJsonAsync(
            $"/api/interventi/{creato.Id}/avvio", new { versione = creato.Versione }, Ct));
        await LeggiAsync<RispostaScritturaIntervento>(await client.PostAsJsonAsync(
            $"/api/interventi/{creato.Id}/chiusura", new { versione = avviato.Versione, esito = "risolto" }, Ct));
        return creato.Id;
    }

    private async Task<Guid> UtenteAsync(string email)
    {
        await using var connessione = new NpgsqlConnection(api.StringaConnessioneOwner);
        await connessione.OpenAsync(Ct);
        await using var comando = new NpgsqlCommand("SELECT utente_id FROM sec.utenti WHERE lower(email) = lower(@email)", connessione);
        comando.Parameters.AddWithValue("email", email);
        return (Guid)(await comando.ExecuteScalarAsync(Ct))!;
    }

    private static MultipartFormDataContent Modulo(byte[] dati, string nome, int? versione = null)
    {
        var file = new ByteArrayContent(dati);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        var modulo = new MultipartFormDataContent { { file, "file", nome } };
        if (versione is { } v)
        {
            modulo.Add(new StringContent(v.ToString(System.Globalization.CultureInfo.InvariantCulture)), "versione");
        }

        return modulo;
    }

    private static byte[] Pdf() => "%PDF-1.7\n% documento di prova\n%%EOF\n"u8.ToArray();

    private static async Task<T> LeggiAsync<T>(HttpResponseMessage risposta)
    {
        Assert.True(risposta.IsSuccessStatusCode, $"{(int)risposta.StatusCode}: {await risposta.Content.ReadAsStringAsync(Ct)}");
        return (await risposta.Content.ReadFromJsonAsync<T>(Ct))!;
    }
}
