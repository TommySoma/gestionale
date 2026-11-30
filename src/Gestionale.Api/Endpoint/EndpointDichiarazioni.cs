using System.Security.Claims;
using Gestionale.Api.Autenticazione;
using Gestionale.Api.Risorse;
using Gestionale.Application.Anagrafica;
using Gestionale.Application.Dichiarazioni;
using Gestionale.Application.Documenti;
using Gestionale.Domain.Anagrafica;
using Gestionale.Domain.Dichiarazioni;
using Gestionale.Domain.Documenti;
using Gestionale.Domain.Sicurezza;
using Microsoft.AspNetCore.Mvc;

namespace Gestionale.Api.Endpoint;

public sealed record RichiestaNuovaDichiarazione(Guid? ImpiantoId, Guid? InterventoId, string? Ambito, string? Tipologia);

public sealed record RichiestaDichiarazione(
    string? Tipologia,
    string? TipologiaSpecifica,
    string? DescrizioneImpianto,
    string? TipoGas,
    decimal? PotenzaImpegnabileKw,
    Guid? CommittenteClienteId,
    Guid? ProprietarioClienteId,
    string? ProprietarioIndirizzo,
    string? Scala,
    string? Piano,
    string? Interno,
    string? UsoEdificio,
    string? UsoSpecifica,
    bool RispettatoProgetto,
    string? ProgettoRedattoDa,
    bool SeguitaNormaTecnica,
    string? NormeTecniche,
    bool MaterialiIdonei,
    bool ControlloEsitoPositivo,
    string? RelazioneMateriali,
    DateOnly? DataFineLavori,
    Guid? DichiaranteUtenteId,
    Guid? ResponsabileTecnicoId,
    bool DepositoRichiesto,
    int? Versione);

public sealed record RichiestaAllegato(string? TipoAllegato, bool Presente, Guid? DocumentoId, string? Descrizione);

public sealed record RichiestaAllegati(int? Versione, IReadOnlyList<RichiestaAllegato>? Allegati);

public sealed record RichiestaDeposito(int? Versione, DateOnly? DepositataIl, string? Protocollo);

public sealed record RichiestaIscrizioni(
    string? SettoreAttivita,
    string? Telefono,
    string? RegistroImpreseCciaa,
    string? RegistroImpreseNumero,
    string? AlboArtigianiProvincia,
    string? AlboArtigianiNumero,
    int? Versione);

public sealed record RispostaScritturaDichiarazione(Guid Id, int Versione, int? Numero);

/// <summary>
/// Dichiarazioni di conformità (DM 37/08, ADR 0009). Compila chi ha la scrittura;
/// emette, registra la firma e annulla chi ha la firma; il Tecnico legge quelle dei
/// suoi interventi. Qui anche le iscrizioni dell'impresa e il certificato dei
/// requisiti, che il Titolare carica una volta nei dati aziendali.
/// </summary>
internal static class EndpointDichiarazioni
{
    public const string EntitaAzienda = "azienda";
    public const string CategoriaCertificato = "certificato_requisiti";

    // Il limite del file più un margine per le intestazioni multipart.
    private const long LimiteRichiesta = RegoleDocumenti.DimensioneMassima + (256 * 1024);

    public static void Mappa(RouteGroupBuilder api)
    {
        var dichiarazioni = api.MapGroup("/dichiarazioni");
        dichiarazioni.MapGet("/catalogo", CatalogoAsync).RichiedePermesso(CodiciPermesso.DichiarazioniLettura);
        dichiarazioni.MapGet("/firmatari", FirmatariAsync).RichiedePermesso(CodiciPermesso.DichiarazioniScrittura);
        dichiarazioni.MapGet("/", ElencoAsync).RichiedePermesso(CodiciPermesso.DichiarazioniLettura);
        dichiarazioni.MapGet("/{dichiarazioneId:guid}", DichiarazioneAsync).RichiedePermesso(CodiciPermesso.DichiarazioniLettura);
        dichiarazioni.MapGet("/{dichiarazioneId:guid}/pdf", PdfAsync).RichiedePermesso(CodiciPermesso.DichiarazioniLettura);
        dichiarazioni.MapPost("/", CreaAsync).RichiedePermesso(CodiciPermesso.DichiarazioniScrittura);
        dichiarazioni.MapPut("/{dichiarazioneId:guid}", AggiornaAsync).RichiedePermesso(CodiciPermesso.DichiarazioniScrittura);
        dichiarazioni.MapPut("/{dichiarazioneId:guid}/allegati", AllegatiAsync).RichiedePermesso(CodiciPermesso.DichiarazioniScrittura);
        dichiarazioni.MapDelete("/{dichiarazioneId:guid}", EliminaAsync).RichiedePermesso(CodiciPermesso.DichiarazioniScrittura);
        dichiarazioni.MapPost("/{dichiarazioneId:guid}/emissione", EmettiAsync).RichiedePermesso(CodiciPermesso.DichiarazioniFirma);
        dichiarazioni.MapPost("/{dichiarazioneId:guid}/firma", FirmaAsync)
            .RichiedePermesso(CodiciPermesso.DichiarazioniFirma)
            .ConFile();
        dichiarazioni.MapPost("/{dichiarazioneId:guid}/deposito", DepositoAsync).RichiedePermesso(CodiciPermesso.DichiarazioniScrittura);
        dichiarazioni.MapPost("/{dichiarazioneId:guid}/annullamento", AnnullaAsync).RichiedePermesso(CodiciPermesso.DichiarazioniFirma);
        dichiarazioni.MapGet("/{dichiarazioneId:guid}/documenti", DocumentiAsync).RichiedePermesso(CodiciPermesso.DichiarazioniLettura);
        dichiarazioni.MapGet("/{dichiarazioneId:guid}/documenti/{documentoId:guid}/contenuto", ContenutoAsync)
            .RichiedePermesso(CodiciPermesso.DichiarazioniLettura);
        dichiarazioni.MapPost("/{dichiarazioneId:guid}/documenti", CaricaDocumentoAsync)
            .RichiedePermesso(CodiciPermesso.DichiarazioniScrittura)
            .ConFile();

        var azienda = api.MapGroup("/azienda");
        azienda.MapPut("/iscrizioni", IscrizioniAsync).RichiedePermesso(CodiciPermesso.AziendaScrittura);
        azienda.MapGet("/certificati-requisiti", CertificatiAsync).RichiedePermesso(CodiciPermesso.AziendaLettura);
        azienda.MapGet("/certificati-requisiti/{documentoId:guid}/contenuto", ContenutoCertificatoAsync).RichiedePermesso(CodiciPermesso.AziendaLettura);
        azienda.MapPost("/certificati-requisiti", CaricaCertificatoAsync)
            .RichiedePermesso(CodiciPermesso.AziendaScrittura)
            .ConFile();
        azienda.MapDelete("/certificati-requisiti/{documentoId:guid}", EliminaCertificatoAsync).RichiedePermesso(CodiciPermesso.AziendaScrittura);
    }

    private static RouteHandlerBuilder ConFile(this RouteHandlerBuilder builder) =>
        builder
            // L'API usa token Bearer, non cookie: il controllo antiforgery dei form non serve.
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(LimiteRichiesta), new RequestFormLimitsAttribute { MultipartBodyLengthLimit = LimiteRichiesta });

    private static async Task<IResult> FirmatariAsync(ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        Results.Ok(await servizio.FirmatariAsync(Contesto(utente), ct));

    private static async Task<IResult> CatalogoAsync(ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        Results.Ok(await servizio.CatalogoAsync(Contesto(utente), ct));

    private static async Task<IResult> ElencoAsync(
        ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct, Guid? impiantoId = null, Guid? interventoId = null, string? stato = null) =>
        Results.Ok(await servizio.ElencoAsync(Contesto(utente), Ambito(utente, CodiciPermesso.DichiarazioniLettura),
            new FiltroDichiarazioni(impiantoId, interventoId, string.IsNullOrWhiteSpace(stato) ? null : stato.Trim()), ct));

    private static async Task<IResult> DichiarazioneAsync(Guid dichiarazioneId, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        await servizio.DichiarazioneAsync(Contesto(utente), Ambito(utente, CodiciPermesso.DichiarazioniLettura), dichiarazioneId, ct) is { } dichiarazione
            ? Results.Ok(dichiarazione)
            : NonTrovata();

    private static async Task<IResult> PdfAsync(Guid dichiarazioneId, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        await servizio.PdfAsync(Contesto(utente), Ambito(utente, CodiciPermesso.DichiarazioniLettura), dichiarazioneId, ct) is { } pdf
            ? Results.File(pdf.Pdf, "application/pdf", pdf.NomeFile)
            : NonTrovata();

    private static async Task<IResult> CreaAsync(RichiestaNuovaDichiarazione r, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        SoloSuTutto(utente, CodiciPermesso.DichiarazioniScrittura)
        ?? Risposta(await servizio.CreaAsync(Contesto(utente), new DatiNuovaDichiarazione(r.ImpiantoId, r.InterventoId, r.Ambito, r.Tipologia), ct),
            creata: true);

    private static async Task<IResult> AggiornaAsync(
        Guid dichiarazioneId, RichiestaDichiarazione r, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        SoloSuTutto(utente, CodiciPermesso.DichiarazioniScrittura)
        ?? (r.Versione is not { } versione
            ? Problemi.RichiestaNonValida(Messaggi.VersioneMancante)
            : Risposta(await servizio.AggiornaAsync(Contesto(utente), dichiarazioneId, versione, new DatiDichiarazione(
                r.Tipologia, r.TipologiaSpecifica, r.DescrizioneImpianto, r.TipoGas, r.PotenzaImpegnabileKw, r.CommittenteClienteId,
                r.ProprietarioClienteId, r.ProprietarioIndirizzo, r.Scala, r.Piano, r.Interno, r.UsoEdificio, r.UsoSpecifica,
                r.RispettatoProgetto, r.ProgettoRedattoDa, r.SeguitaNormaTecnica, r.NormeTecniche, r.MaterialiIdonei,
                r.ControlloEsitoPositivo, r.RelazioneMateriali, r.DataFineLavori, r.DichiaranteUtenteId, r.ResponsabileTecnicoId,
                r.DepositoRichiesto), ct)));

    private static async Task<IResult> AllegatiAsync(
        Guid dichiarazioneId, RichiestaAllegati r, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        SoloSuTutto(utente, CodiciPermesso.DichiarazioniScrittura)
        ?? (r.Versione is not { } versione
            ? Problemi.RichiestaNonValida(Messaggi.VersioneMancante)
            : Risposta(await servizio.SalvaAllegatiAsync(Contesto(utente), dichiarazioneId, versione,
                [.. (r.Allegati ?? []).Select(a => new DatiAllegato(a.TipoAllegato, a.Presente, a.DocumentoId, a.Descrizione))], ct)));

    private static async Task<IResult> EliminaAsync(
        Guid dichiarazioneId, int? versione, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        SoloSuTutto(utente, CodiciPermesso.DichiarazioniScrittura)
        ?? (versione is not { } v
            ? Problemi.RichiestaNonValida(Messaggi.VersioneMancante)
            : Risposta(await servizio.EliminaAsync(Contesto(utente), dichiarazioneId, v, ct), eliminazione: true));

    private static async Task<IResult> EmettiAsync(
        Guid dichiarazioneId, RichiestaVersione r, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        SoloSuTutto(utente, CodiciPermesso.DichiarazioniFirma)
        ?? (r.Versione is not { } versione
            ? Problemi.RichiestaNonValida(Messaggi.VersioneMancante)
            : Risposta(await servizio.EmettiAsync(Contesto(utente), dichiarazioneId, versione, ct)));

    // Multipart: campo file con il PDF firmato e campo versione.
    private static async Task<IResult> FirmaAsync(
        Guid dichiarazioneId, IFormFile? file, [FromForm] int? versione, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct)
    {
        if (SoloSuTutto(utente, CodiciPermesso.DichiarazioniFirma) is { } vietato)
        {
            return vietato;
        }

        if (file is null)
        {
            return Problemi.RichiestaNonValida(Messaggi.FileMancante);
        }

        if (versione is not { } v)
        {
            return Problemi.RichiestaNonValida(Messaggi.VersioneMancante);
        }

        await using var flusso = file.OpenReadStream();
        return Risposta(await servizio.FirmaAsync(Contesto(utente), dichiarazioneId, v, file.FileName, flusso, ct));
    }

    private static async Task<IResult> DepositoAsync(
        Guid dichiarazioneId, RichiestaDeposito r, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        SoloSuTutto(utente, CodiciPermesso.DichiarazioniScrittura)
        ?? (r.Versione is not { } versione
            ? Problemi.RichiestaNonValida(Messaggi.VersioneMancante)
            : Risposta(await servizio.SegnaDepositoAsync(Contesto(utente), dichiarazioneId, versione, r.DepositataIl, r.Protocollo, ct)));

    private static async Task<IResult> AnnullaAsync(
        Guid dichiarazioneId, RichiestaAnnullamento r, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        SoloSuTutto(utente, CodiciPermesso.DichiarazioniFirma)
        ?? (r.Versione is not { } versione
            ? Problemi.RichiestaNonValida(Messaggi.VersioneMancante)
            : Risposta(await servizio.AnnullaAsync(Contesto(utente), dichiarazioneId, versione, r.Motivo, ct)));

    private static async Task<IResult> DocumentiAsync(Guid dichiarazioneId, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct) =>
        await servizio.DocumentiAsync(Contesto(utente), Ambito(utente, CodiciPermesso.DichiarazioniLettura), dichiarazioneId, ct) is { } elenco
            ? Results.Ok(elenco)
            : NonTrovata();

    private static async Task<IResult> ContenutoAsync(
        Guid dichiarazioneId, Guid documentoId, ClaimsPrincipal utente, ServizioDichiarazioni servizio, HttpContext http, CancellationToken ct) =>
        File(http, await servizio.ContenutoAsync(Contesto(utente), Ambito(utente, CodiciPermesso.DichiarazioniLettura), dichiarazioneId, documentoId, ct));

    private static async Task<IResult> CaricaDocumentoAsync(
        Guid dichiarazioneId, IFormFile? file, [FromForm] string? descrizione, ClaimsPrincipal utente, ServizioDichiarazioni servizio, CancellationToken ct)
    {
        if (SoloSuTutto(utente, CodiciPermesso.DichiarazioniScrittura) is { } vietato)
        {
            return vietato;
        }

        if (file is null)
        {
            return Problemi.RichiestaNonValida(Messaggi.FileMancante);
        }

        await using var flusso = file.OpenReadStream();
        return Risposta(await servizio.CaricaDocumentoAsync(Contesto(utente), dichiarazioneId, file.FileName, descrizione, flusso, ct), creata: true);
    }

    private static async Task<IResult> IscrizioniAsync(RichiestaIscrizioni r, ClaimsPrincipal utente, ServizioClienti servizio, CancellationToken ct)
    {
        if (r.Versione is not { } versione)
        {
            return Problemi.RichiestaNonValida(Messaggi.VersioneMancante);
        }

        return await servizio.AggiornaIscrizioniAsync(Contesto(utente), versione, new DatiIscrizioni(
            r.SettoreAttivita, r.Telefono, r.RegistroImpreseCciaa, r.RegistroImpreseNumero, r.AlboArtigianiProvincia, r.AlboArtigianiNumero), ct) switch
        {
            EsitoScrittura.Riuscita s => Results.Ok(new RispostaScrittura(s.Id, s.Versione)),
            EsitoScrittura.NonValida n => Problemi.RichiestaNonValida(Problemi.Formatta(Messaggi.DatiAnagraficiNonValidi,
                string.Join("; ", n.Errori.Select(e => Testo(e.ToString()))) + ".")),
            EsitoScrittura.VersioneSuperata => Problemi.Conflitto(Messaggi.VersioneSuperata),
            _ => NonTrovata(),
        };
    }

    private static async Task<IResult> CertificatiAsync(ClaimsPrincipal utente, ServizioDocumenti documenti, CancellationToken ct) =>
        Results.Ok(await documenti.ElencoAsync(Contesto(utente), EntitaAzienda, utente.AziendaId(), ct));

    private static async Task<IResult> ContenutoCertificatoAsync(
        Guid documentoId, ClaimsPrincipal utente, ServizioDocumenti documenti, HttpContext http, CancellationToken ct) =>
        File(http, await documenti.ContenutoAsync(Contesto(utente), EntitaAzienda, utente.AziendaId(), documentoId, ct));

    private static async Task<IResult> CaricaCertificatoAsync(
        IFormFile? file, [FromForm] string? descrizione, ClaimsPrincipal utente, ServizioDocumenti documenti, CancellationToken ct)
    {
        if (file is null)
        {
            return Problemi.RichiestaNonValida(Messaggi.FileMancante);
        }

        await using var flusso = file.OpenReadStream();
        return await documenti.CaricaPdfAsync(
            Contesto(utente), EntitaAzienda, utente.AziendaId(), CategoriaCertificato, file.FileName, descrizione, flusso, ct) switch
        {
            EsitoDocumento.Caricato c => Results.Created($"/api/azienda/certificati-requisiti/{c.Documento.DocumentoId}/contenuto", c.Documento),
            EsitoDocumento.NonValido n => Problemi.RichiestaNonValida(Testo("Documento" + n.Errore)),
            _ => NonTrovata(),
        };
    }

    private static async Task<IResult> EliminaCertificatoAsync(
        Guid documentoId, int? versione, ClaimsPrincipal utente, ServizioDocumenti documenti, CancellationToken ct) =>
        versione is not { } v
            ? Problemi.RichiestaNonValida(Messaggi.VersioneMancante)
            : await documenti.EliminaAsync(Contesto(utente), EntitaAzienda, utente.AziendaId(), documentoId, v, ct) switch
            {
                EsitoDocumento.Eliminato => Results.NoContent(),
                EsitoDocumento.VersioneSuperata => Problemi.Conflitto(Messaggi.VersioneSuperata),
                EsitoDocumento.InDichiarazione => Problemi.Conflitto(Messaggi.DocumentoInDichiarazione),
                _ => NonTrovata(),
            };

    private static IResult File(HttpContext http, ContenutoDocumento? contenuto)
    {
        if (contenuto is null)
        {
            return NonTrovata();
        }

        http.Response.Headers.XContentTypeOptions = "nosniff";
        return Results.Stream(contenuto.Flusso, contenuto.TipoMime, contenuto.NomeOriginale);
    }

    private static IResult Risposta(EsitoDichiarazione esito, bool creata = false, bool eliminazione = false) => esito switch
    {
        EsitoDichiarazione.Riuscita _ when eliminazione => Results.NoContent(),
        EsitoDichiarazione.Riuscita r when creata => Results.Created((string?)null, new RispostaScritturaDichiarazione(r.Id, r.Versione, r.Numero)),
        EsitoDichiarazione.Riuscita r => Results.Ok(new RispostaScritturaDichiarazione(r.Id, r.Versione, r.Numero)),
        EsitoDichiarazione.NonValida n => Problemi.RichiestaNonValida(
            Problemi.Formatta(Messaggi.DatiDichiarazioneNonValidi, string.Join("; ", n.Errori.Select(e => Testo("Dichiarazione" + e))) + ".")),
        EsitoDichiarazione.Bloccata b => Problemi.RichiestaNonValida(
            Problemi.Formatta(Messaggi.DichiarazioneConErrori, string.Join("; ", b.Messaggi) + ".")),
        EsitoDichiarazione.DocumentoNonValido d => Problemi.RichiestaNonValida(Testo("Documento" + d.Errore)),
        EsitoDichiarazione.VersioneSuperata => Problemi.Conflitto(Messaggi.VersioneSuperata),
        EsitoDichiarazione.StatoNonConsentito => Problemi.Conflitto(Messaggi.DichiarazioneStatoNonConsentito),
        _ => NonTrovata(),
    };

    // Compilare, emettere e annullare riguardano tutta l'azienda: con l'ambito "propri" non si scrive.
    private static IResult? SoloSuTutto(ClaimsPrincipal utente, string codice) =>
        Ambito(utente, codice) == AmbitoPermesso.Tutti ? null : Problemi.Vietato(Messaggi.DichiarazioneSoloUfficio);

    private static IResult NonTrovata() =>
        Results.Problem(detail: Messaggi.DichiarazioneNonTrovata, statusCode: StatusCodes.Status404NotFound, title: Messaggi.TitoloNonTrovato);

    private static Contesto Contesto(ClaimsPrincipal utente) => new(utente.AziendaId(), utente.UtenteId());

    // La policy garantisce che il permesso ci sia: qui serve solo sapere se vale su tutto o sui propri.
    private static AmbitoPermesso Ambito(ClaimsPrincipal utente, string codice) => utente.AmbitoPermesso(codice) ?? AmbitoPermesso.Propri;

    private static string Testo(string codice) => Messaggi.ResourceManager.GetString(codice, Messaggi.Culture) ?? codice;
}
