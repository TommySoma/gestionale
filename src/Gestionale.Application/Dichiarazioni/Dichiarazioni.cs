using System.Text.Json;
using Gestionale.Application.Anagrafica;
using Gestionale.Application.Documenti;
using Gestionale.Domain.Dichiarazioni;
using Gestionale.Domain.Documenti;
using Gestionale.Domain.Sicurezza;

namespace Gestionale.Application.Dichiarazioni;

/// <summary>Una voce del decreto (ambito, tipologia, uso, gas o allegato) con le sue regole.</summary>
public sealed class VoceDichiarazione
{
    public string Codice { get; init; } = "";

    public string Descrizione { get; init; } = "";

    /// <summary>Solo per gli ambiti: il programma compila le lettere c) ed e).</summary>
    public bool Gestito { get; init; }

    public bool RichiedeSpecifica { get; init; }

    /// <summary>Per gli ambiti: progetto previsto (art. 5); per le tipologie: lavori che lo richiedono.</summary>
    public bool RichiedeProgetto { get; init; }

    public bool DepositoProposto { get; init; }

    /// <summary>Solo per gli allegati: sempre, progetto, se_ricorre o facoltativo.</summary>
    public string? Obbligo { get; init; }

    public string? Fonte { get; init; }
}

public sealed class CatalogoDichiarazioni
{
    public IReadOnlyList<VoceDichiarazione> Ambiti { get; init; } = [];

    public IReadOnlyList<VoceDichiarazione> Tipologie { get; init; } = [];

    public IReadOnlyList<VoceDichiarazione> UsiEdificio { get; init; } = [];

    public IReadOnlyList<VoceDichiarazione> TipiGas { get; init; } = [];

    public IReadOnlyList<VoceDichiarazione> TipiAllegato { get; init; } = [];
}

public sealed class SintesiDichiarazione
{
    public Guid DichiarazioneConformitaId { get; init; }

    public int? Anno { get; init; }

    public int? Numero { get; init; }

    public Guid ImpiantoId { get; init; }

    public Guid? InterventoId { get; init; }

    public string Ambito { get; init; } = "";

    public string Tipologia { get; init; } = "";

    public string Stato { get; init; } = "";

    public string? Committente { get; init; }

    public string Luogo { get; init; } = "";

    public DateOnly? DataFineLavori { get; init; }

    public DateTime? EmessaIl { get; init; }

    public bool DepositoRichiesto { get; init; }

    public DateOnly? TermineDeposito { get; init; }

    public DateOnly? DepositataIl { get; init; }

    public int Versione { get; init; }
}

public sealed class AllegatoDichiarazione
{
    public Guid DicoAllegatoId { get; init; }

    public string TipoAllegato { get; init; } = "";

    public string DescrizioneTipo { get; init; } = "";

    public string Obbligo { get; init; } = "";

    public bool Presente { get; init; }

    public Guid? DocumentoId { get; init; }

    public string? NomeDocumento { get; init; }

    /// <summary>Solo per gli allegati facoltativi.</summary>
    public string? Descrizione { get; init; }
}

/// <summary>Un controllo prima dell'emissione: i bloccanti impediscono di emettere.</summary>
public sealed class VoceVerifica
{
    public string Codice { get; init; } = "";

    public bool Bloccante { get; init; }

    public string Messaggio { get; init; } = "";
}

public sealed class Dichiarazione
{
    public Guid DichiarazioneConformitaId { get; init; }

    public int? Anno { get; init; }

    public int? Numero { get; init; }

    public Guid ImpiantoId { get; init; }

    public Guid? InterventoId { get; init; }

    public string Ambito { get; init; } = "";

    public string Tipologia { get; init; } = "";

    public string? TipologiaSpecifica { get; init; }

    public string? DescrizioneImpianto { get; init; }

    public string? TipoGas { get; init; }

    public decimal? PotenzaImpegnabileKw { get; init; }

    public Guid? CommittenteClienteId { get; init; }

    /// <summary>Nome del committente: il Tecnico non legge i clienti, la scheda lo mostra da qui.</summary>
    public string? Committente { get; init; }

    public Guid? ProprietarioClienteId { get; init; }

    public string? Proprietario { get; init; }

    public string? ProprietarioIndirizzo { get; init; }

    public string Luogo { get; init; } = "";

    public string? Scala { get; init; }

    public string? Piano { get; init; }

    public string? Interno { get; init; }

    public string? UsoEdificio { get; init; }

    public string? UsoSpecifica { get; init; }

    public bool RispettatoProgetto { get; init; }

    public string? ProgettoRedattoDa { get; init; }

    public bool SeguitaNormaTecnica { get; init; }

    public string? NormeTecniche { get; init; }

    public bool MaterialiIdonei { get; init; }

    public bool ControlloEsitoPositivo { get; init; }

    public string? RelazioneMateriali { get; init; }

    public DateOnly? DataFineLavori { get; init; }

    public Guid? DichiaranteUtenteId { get; init; }

    public Guid? ResponsabileTecnicoId { get; init; }

    public string Stato { get; init; } = "";

    /// <summary>Impresa, committente, luogo e firmatari com'erano all'emissione.</summary>
    public JsonElement? DatiEmissione { get; set; }

    public DateTime? EmessaIl { get; init; }

    public Guid? DocumentoFirmatoId { get; init; }

    public DateTime? FirmataIl { get; init; }

    public bool DepositoRichiesto { get; init; }

    public DateOnly? TermineDeposito { get; init; }

    public DateOnly? DepositataIl { get; init; }

    public string? ProtocolloDeposito { get; init; }

    public DateTime? AnnullataIl { get; init; }

    public string? MotivoAnnullamento { get; init; }

    public int Versione { get; init; }

    public IReadOnlyList<AllegatoDichiarazione> Allegati { get; set; } = [];

    /// <summary>Solo per una bozza: errori bloccanti e avvisi.</summary>
    public IReadOnlyList<VoceVerifica> Verifica { get; set; } = [];
}

public sealed record FiltroDichiarazioni(Guid? ImpiantoId, Guid? InterventoId, string? Stato);

/// <summary>Chi può firmare: il dichiarante è un Titolare, il responsabile tecnico ha quel ruolo.</summary>
public sealed class Firmatario
{
    public Guid UtenteId { get; init; }

    public string Nome { get; init; } = "";

    public bool Titolare { get; init; }

    public bool ResponsabileTecnico { get; init; }
}

/// <summary>
/// Quello che serve per stampare il modello (allegato I del DM 19/05/2010). Dopo
/// l'emissione impresa, soggetti e luogo vengono dai dati bloccati all'emissione;
/// in bozza da quelli correnti.
/// </summary>
public sealed class StampaDichiarazione
{
    public int? Anno { get; init; }

    public int? Numero { get; init; }

    public string Stato { get; init; } = "";

    public DateOnly? DataEmissione { get; init; }

    public string? MotivoAnnullamento { get; init; }

    public string Ambito { get; init; } = "";

    public string DescrizioneAmbito { get; init; } = "";

    public string Tipologia { get; init; } = "";

    public string? TipologiaSpecifica { get; init; }

    public string? DescrizioneImpianto { get; init; }

    public string? TipoGas { get; init; }

    public decimal? PotenzaImpegnabileKw { get; init; }

    public string RagioneSociale { get; init; } = "";

    public string? SettoreAttivita { get; init; }

    public string? IndirizzoImpresa { get; init; }

    public string? CapImpresa { get; init; }

    public string? ComuneImpresa { get; init; }

    public string? ProvinciaImpresa { get; init; }

    public string? TelefonoImpresa { get; init; }

    public string? PartitaIva { get; init; }

    public string? RegistroImpreseCciaa { get; init; }

    public string? RegistroImpreseNumero { get; init; }

    public string? AlboArtigianiProvincia { get; init; }

    public string? AlboArtigianiNumero { get; init; }

    public string? Committente { get; init; }

    public string? Proprietario { get; init; }

    public string? ProprietarioIndirizzo { get; init; }

    public string IndirizzoLuogo { get; init; } = "";

    public string? CivicoLuogo { get; init; }

    public string? CapLuogo { get; init; }

    public string ComuneLuogo { get; init; } = "";

    public string? ProvinciaLuogo { get; init; }

    public string? Scala { get; init; }

    public string? Piano { get; init; }

    public string? Interno { get; init; }

    public string? UsoEdificio { get; init; }

    public string? UsoSpecifica { get; init; }

    public bool RispettatoProgetto { get; init; }

    public string? ProgettoRedattoDa { get; init; }

    public bool SeguitaNormaTecnica { get; init; }

    public string? NormeTecniche { get; init; }

    public bool MaterialiIdonei { get; init; }

    public bool ControlloEsitoPositivo { get; init; }

    public string? RelazioneMateriali { get; init; }

    public DateOnly? DataFineLavori { get; init; }

    public string? Dichiarante { get; init; }

    public string? ResponsabileTecnico { get; init; }

    public IReadOnlyList<AllegatoDichiarazione> Allegati { get; set; } = [];
}

/// <summary>Produce il PDF della dichiarazione sul modello del decreto (ADR 0005, ADR 0009).</summary>
public interface IGeneratoreDichiarazione
{
    byte[] Genera(StampaDichiarazione dichiarazione, CatalogoDichiarazioni catalogo);
}

public sealed record PdfDichiarazione(byte[] Pdf, string NomeFile);

public abstract record EsitoDichiarazione
{
    public sealed record Riuscita(Guid Id, int Versione, int? Numero = null) : EsitoDichiarazione;

    public sealed record NonValida(IReadOnlyList<ErroreDichiarazione> Errori) : EsitoDichiarazione;

    /// <summary>L'emissione non è possibile: i messaggi dei controlli bloccanti.</summary>
    public sealed record Bloccata(IReadOnlyList<string> Messaggi) : EsitoDichiarazione;

    public sealed record DocumentoNonValido(ErroreDocumento Errore) : EsitoDichiarazione;

    public sealed record NonTrovata : EsitoDichiarazione;

    public sealed record VersioneSuperata : EsitoDichiarazione;

    /// <summary>Lo stato della dichiarazione non ammette l'operazione (per esempio una modifica dopo l'emissione).</summary>
    public sealed record StatoNonConsentito : EsitoDichiarazione;
}

/// <summary>Dichiarazioni di conformità; ogni metodo è una transazione sotto Row-Level Security.</summary>
public interface IRepositoryDichiarazioni
{
    Task<CatalogoDichiarazioni> CatalogoAsync(Contesto contesto, CancellationToken ct);

    Task<IReadOnlyList<Firmatario>> FirmatariAsync(Contesto contesto, CancellationToken ct);

    Task<IReadOnlyList<SintesiDichiarazione>> ElencoAsync(Contesto contesto, FiltroDichiarazioni filtro, Guid? soloTecnico, CancellationToken ct);

    /// <summary>Null se non esiste o, con soloTecnico, non è di un suo intervento.</summary>
    Task<Dichiarazione?> DichiarazioneAsync(Contesto contesto, Guid dichiarazioneId, Guid? soloTecnico, CancellationToken ct);

    /// <summary>I dati da stampare; null come per DichiarazioneAsync.</summary>
    Task<StampaDichiarazione?> StampaAsync(Contesto contesto, Guid dichiarazioneId, Guid? soloTecnico, CancellationToken ct);

    Task<EsitoDichiarazione> CreaAsync(Contesto contesto, DatiNuovaDichiarazione dati, CancellationToken ct);

    Task<EsitoDichiarazione> AggiornaAsync(Contesto contesto, Guid dichiarazioneId, int versione, DatiDichiarazione dati, CancellationToken ct);

    Task<EsitoDichiarazione> SalvaAllegatiAsync(Contesto contesto, Guid dichiarazioneId, int versione, IReadOnlyList<DatiAllegato> allegati, CancellationToken ct);

    Task<EsitoDichiarazione> EliminaAsync(Contesto contesto, Guid dichiarazioneId, int versione, CancellationToken ct);

    Task<EsitoDichiarazione> EmettiAsync(Contesto contesto, Guid dichiarazioneId, int versione, CancellationToken ct);

    Task<EsitoDichiarazione> RegistraFirmaAsync(Contesto contesto, Guid dichiarazioneId, int versione, Guid documentoId, CancellationToken ct);

    Task<EsitoDichiarazione> SegnaDepositoAsync(Contesto contesto, Guid dichiarazioneId, int versione, DateOnly data, string? protocollo, CancellationToken ct);

    Task<EsitoDichiarazione> AnnullaAsync(Contesto contesto, Guid dichiarazioneId, int versione, string motivo, CancellationToken ct);
}

/// <summary>
/// Dichiarazioni di conformità (DM 37/08, ADR 0009): bozza precompilata, allegati,
/// emissione con numero, copia firmata caricata, deposito allo sportello unico e
/// annullamento. Con l'ambito "propri" il Tecnico legge quelle dei suoi interventi.
/// </summary>
public sealed class ServizioDichiarazioni(
    IRepositoryDichiarazioni repository, ServizioDocumenti documenti, IGeneratoreDichiarazione generatore, TimeProvider orologio)
{
    public const string EntitaDichiarazione = "dichiarazione_conformita";
    public const string CategoriaFirmata = "dichiarazione_firmata";
    public const string CategoriaDocumento = "documento";
    public const int LunghezzaMassimaMotivo = 500;
    public const int LunghezzaMassimaProtocollo = 100;

    private static readonly TimeZoneInfo s_fuso = TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome");

    public Task<CatalogoDichiarazioni> CatalogoAsync(Contesto contesto, CancellationToken ct) => repository.CatalogoAsync(contesto, ct);

    public Task<IReadOnlyList<Firmatario>> FirmatariAsync(Contesto contesto, CancellationToken ct) => repository.FirmatariAsync(contesto, ct);

    public Task<IReadOnlyList<SintesiDichiarazione>> ElencoAsync(Contesto contesto, AmbitoPermesso ambito, FiltroDichiarazioni filtro, CancellationToken ct) =>
        repository.ElencoAsync(contesto, filtro, SoloTecnico(contesto, ambito), ct);

    public Task<Dichiarazione?> DichiarazioneAsync(Contesto contesto, AmbitoPermesso ambito, Guid dichiarazioneId, CancellationToken ct) =>
        repository.DichiarazioneAsync(contesto, dichiarazioneId, SoloTecnico(contesto, ambito), ct);

    /// <summary>Il PDF da firmare (o, in bozza, da rileggere): null se la dichiarazione non c'è o non si vede.</summary>
    public async Task<PdfDichiarazione?> PdfAsync(Contesto contesto, AmbitoPermesso ambito, Guid dichiarazioneId, CancellationToken ct)
    {
        if (await repository.StampaAsync(contesto, dichiarazioneId, SoloTecnico(contesto, ambito), ct) is not { } stampa)
        {
            return null;
        }

        var nome = stampa.Numero is { } numero
            ? $"dichiarazione-di-conformita-{stampa.Anno}-{numero:D4}.pdf"
            : "bozza-di-dichiarazione-di-conformita.pdf";
        return new PdfDichiarazione(generatore.Genera(stampa, await repository.CatalogoAsync(contesto, ct)), nome);
    }

    public async Task<EsitoDichiarazione> CreaAsync(Contesto contesto, DatiNuovaDichiarazione dati, CancellationToken ct)
    {
        var (normalizzati, errori) = RegoleDichiarazioni.Valida(dati);
        return errori.Count > 0 ? new EsitoDichiarazione.NonValida(errori) : await repository.CreaAsync(contesto, normalizzati, ct);
    }

    public async Task<EsitoDichiarazione> AggiornaAsync(Contesto contesto, Guid dichiarazioneId, int versione, DatiDichiarazione dati, CancellationToken ct)
    {
        var (normalizzati, errori) = RegoleDichiarazioni.Valida(dati, Oggi());
        return errori.Count > 0
            ? new EsitoDichiarazione.NonValida(errori)
            : await repository.AggiornaAsync(contesto, dichiarazioneId, versione, normalizzati, ct);
    }

    public async Task<EsitoDichiarazione> SalvaAllegatiAsync(
        Contesto contesto, Guid dichiarazioneId, int versione, IReadOnlyList<DatiAllegato> allegati, CancellationToken ct)
    {
        var (normalizzati, errori) = RegoleDichiarazioni.Valida(allegati);
        return errori.Count > 0
            ? new EsitoDichiarazione.NonValida(errori)
            : await repository.SalvaAllegatiAsync(contesto, dichiarazioneId, versione, normalizzati, ct);
    }

    public Task<EsitoDichiarazione> EliminaAsync(Contesto contesto, Guid dichiarazioneId, int versione, CancellationToken ct) =>
        repository.EliminaAsync(contesto, dichiarazioneId, versione, ct);

    public Task<EsitoDichiarazione> EmettiAsync(Contesto contesto, Guid dichiarazioneId, int versione, CancellationToken ct) =>
        repository.EmettiAsync(contesto, dichiarazioneId, versione, ct);

    /// <summary>
    /// Carica la copia firmata e registra la firma. Se la firma non si registra
    /// (versione superata, stato cambiato) il file caricato si elimina.
    /// </summary>
    public async Task<EsitoDichiarazione> FirmaAsync(
        Contesto contesto, Guid dichiarazioneId, int versione, string? nome, Stream contenuto, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(contesto);

        if (await repository.DichiarazioneAsync(contesto, dichiarazioneId, null, ct) is not { } dichiarazione)
        {
            return new EsitoDichiarazione.NonTrovata();
        }

        if (dichiarazione.Stato != StatiDichiarazione.Emessa)
        {
            return new EsitoDichiarazione.StatoNonConsentito();
        }

        if (dichiarazione.Versione != versione)
        {
            return new EsitoDichiarazione.VersioneSuperata();
        }

        var caricamento = await documenti.CaricaPdfAsync(contesto, EntitaDichiarazione, dichiarazioneId, CategoriaFirmata, nome, null, contenuto, ct);
        if (caricamento is not EsitoDocumento.Caricato caricato)
        {
            return caricamento is EsitoDocumento.NonValido n
                ? new EsitoDichiarazione.DocumentoNonValido(n.Errore)
                : new EsitoDichiarazione.NonTrovata();
        }

        var esito = await repository.RegistraFirmaAsync(contesto, dichiarazioneId, versione, caricato.Documento.DocumentoId, ct);
        if (esito is not EsitoDichiarazione.Riuscita)
        {
            await documenti.EliminaAsync(contesto, EntitaDichiarazione, dichiarazioneId, caricato.Documento.DocumentoId, caricato.Documento.Versione, ct);
        }

        return esito;
    }

    /// <summary>Un PDF da usare come allegato (progetto, schema...): solo finché la dichiarazione è in bozza.</summary>
    public async Task<EsitoDichiarazione> CaricaDocumentoAsync(
        Contesto contesto, Guid dichiarazioneId, string? nome, string? descrizione, Stream contenuto, CancellationToken ct)
    {
        if (await repository.DichiarazioneAsync(contesto, dichiarazioneId, null, ct) is not { } dichiarazione)
        {
            return new EsitoDichiarazione.NonTrovata();
        }

        if (dichiarazione.Stato != StatiDichiarazione.Bozza)
        {
            return new EsitoDichiarazione.StatoNonConsentito();
        }

        return await documenti.CaricaPdfAsync(contesto, EntitaDichiarazione, dichiarazioneId, CategoriaDocumento, nome, descrizione, contenuto, ct) switch
        {
            EsitoDocumento.Caricato c => new EsitoDichiarazione.Riuscita(c.Documento.DocumentoId, c.Documento.Versione),
            EsitoDocumento.NonValido n => new EsitoDichiarazione.DocumentoNonValido(n.Errore),
            _ => new EsitoDichiarazione.NonTrovata(),
        };
    }

    public async Task<IReadOnlyList<Documento>?> DocumentiAsync(Contesto contesto, AmbitoPermesso ambito, Guid dichiarazioneId, CancellationToken ct) =>
        await DichiarazioneAsync(contesto, ambito, dichiarazioneId, ct) is null
            ? null
            : await documenti.ElencoAsync(contesto, EntitaDichiarazione, dichiarazioneId, ct);

    public async Task<ContenutoDocumento?> ContenutoAsync(
        Contesto contesto, AmbitoPermesso ambito, Guid dichiarazioneId, Guid documentoId, CancellationToken ct) =>
        await DichiarazioneAsync(contesto, ambito, dichiarazioneId, ct) is null
            ? null
            : await documenti.ContenutoAsync(contesto, EntitaDichiarazione, dichiarazioneId, documentoId, ct);

    public async Task<EsitoDichiarazione> SegnaDepositoAsync(
        Contesto contesto, Guid dichiarazioneId, int versione, DateOnly? data, string? protocollo, CancellationToken ct)
    {
        var giorno = data ?? Oggi();
        var testo = string.IsNullOrWhiteSpace(protocollo) ? null : protocollo.Trim();
        return giorno > Oggi() || testo?.Length > LunghezzaMassimaProtocollo
            ? new EsitoDichiarazione.NonValida([ErroreDichiarazione.DataDepositoNonValida])
            : await repository.SegnaDepositoAsync(contesto, dichiarazioneId, versione, giorno, testo, ct);
    }

    public async Task<EsitoDichiarazione> AnnullaAsync(Contesto contesto, Guid dichiarazioneId, int versione, string? motivo, CancellationToken ct)
    {
        var testo = motivo?.Trim();
        return string.IsNullOrEmpty(testo) || testo.Length > LunghezzaMassimaMotivo
            ? new EsitoDichiarazione.NonValida([ErroreDichiarazione.MotivoAnnullamentoMancante])
            : await repository.AnnullaAsync(contesto, dichiarazioneId, versione, testo, ct);
    }

    private DateOnly Oggi() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(orologio.GetUtcNow(), s_fuso).DateTime);

    private static Guid? SoloTecnico(Contesto contesto, AmbitoPermesso ambito) => ambito == AmbitoPermesso.Propri ? contesto.UtenteId : null;
}
