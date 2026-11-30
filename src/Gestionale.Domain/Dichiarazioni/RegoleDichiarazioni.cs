namespace Gestionale.Domain.Dichiarazioni;

/// <summary>Motivi per cui un dato della dichiarazione non è accettato; l'API li traduce in messaggi.</summary>
public enum ErroreDichiarazione
{
    ImpiantoMancante,
    AmbitoNonValido,
    TipologiaNonValida,
    TipoGasNonValido,
    UsoEdificioNonValido,
    TestoTroppoLungo,
    PotenzaNonValida,
    DataFineLavoriFutura,
    TipoAllegatoNonValido,
    AllegatoDuplicato,
    DescrizioneAllegatoNonValida,
    DocumentoAllegatoNonValido,
    InterventoNonValido,
    SoggettoNonValido,
    MotivoAnnullamentoMancante,
    DataDepositoNonValida,
}

public static class StatiDichiarazione
{
    public const string Bozza = "bozza";
    public const string Emessa = "emessa";
    public const string Firmata = "firmata";
    public const string Annullata = "annullata";
}

/// <summary>Nuova bozza: impianto, intervento facoltativo, lettera dell'art. 1 e tipologia dei lavori.</summary>
public sealed record DatiNuovaDichiarazione(Guid? ImpiantoId, Guid? InterventoId, string? Ambito, string? Tipologia);

/// <summary>Contenuto modificabile di una bozza; le voci del decreto sono per codice.</summary>
public sealed record DatiDichiarazione(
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
    bool DepositoRichiesto);

/// <summary>Un allegato: tipo del modello, presente sì o no, PDF collegato; i facoltativi hanno una descrizione.</summary>
public sealed record DatiAllegato(string? TipoAllegato, bool Presente, Guid? DocumentoId, string? Descrizione);

/// <summary>
/// Regole di forma della dichiarazione di conformità (ADR 0009). Quello che il
/// decreto chiede per emettere lo controlla il database (norma.verifica_dichiarazione).
/// </summary>
public static class RegoleDichiarazioni
{
    public const string TipoAllegatoFacoltativo = "facoltativo";

    public const int LunghezzaMassimaCampo = 500;

    public const int LunghezzaMassimaTesto = 10_000;

    public const decimal PotenzaMassimaKw = 9_999_999.99m;

    public static IReadOnlySet<string> AmbitiGestiti { get; } = new HashSet<string>(StringComparer.Ordinal) { "c", "e" };

    public static (DatiNuovaDichiarazione Dati, IReadOnlyList<ErroreDichiarazione> Errori) Valida(DatiNuovaDichiarazione dati)
    {
        ArgumentNullException.ThrowIfNull(dati);

        var normalizzati = dati with
        {
            Ambito = Pulisci(dati.Ambito)?.ToLowerInvariant().TrimEnd(')'),
            Tipologia = Pulisci(dati.Tipologia)?.ToLowerInvariant(),
        };

        var errori = new List<ErroreDichiarazione>();
        if (normalizzati.ImpiantoId is null || normalizzati.ImpiantoId == Guid.Empty)
        {
            errori.Add(ErroreDichiarazione.ImpiantoMancante);
        }

        if (normalizzati.Ambito is null || !AmbitiGestiti.Contains(normalizzati.Ambito))
        {
            errori.Add(ErroreDichiarazione.AmbitoNonValido);
        }

        if (normalizzati.Tipologia is null)
        {
            errori.Add(ErroreDichiarazione.TipologiaNonValida);
        }

        return (normalizzati, errori);
    }

    public static (DatiDichiarazione Dati, IReadOnlyList<ErroreDichiarazione> Errori) Valida(DatiDichiarazione dati, DateOnly oggi)
    {
        ArgumentNullException.ThrowIfNull(dati);

        var normalizzati = dati with
        {
            Tipologia = Pulisci(dati.Tipologia)?.ToLowerInvariant(),
            TipologiaSpecifica = Pulisci(dati.TipologiaSpecifica),
            DescrizioneImpianto = Pulisci(dati.DescrizioneImpianto),
            TipoGas = Pulisci(dati.TipoGas)?.ToLowerInvariant(),
            ProprietarioIndirizzo = Pulisci(dati.ProprietarioIndirizzo),
            Scala = Pulisci(dati.Scala),
            Piano = Pulisci(dati.Piano),
            Interno = Pulisci(dati.Interno),
            UsoEdificio = Pulisci(dati.UsoEdificio)?.ToLowerInvariant(),
            UsoSpecifica = Pulisci(dati.UsoSpecifica),
            ProgettoRedattoDa = Pulisci(dati.ProgettoRedattoDa),
            NormeTecniche = Pulisci(dati.NormeTecniche),
            RelazioneMateriali = Pulisci(dati.RelazioneMateriali),
        };

        var errori = new List<ErroreDichiarazione>();
        if (normalizzati.Tipologia is null)
        {
            errori.Add(ErroreDichiarazione.TipologiaNonValida);
        }

        string?[] campi =
        [
            normalizzati.TipologiaSpecifica, normalizzati.ProprietarioIndirizzo, normalizzati.Scala, normalizzati.Piano,
            normalizzati.Interno, normalizzati.UsoSpecifica, normalizzati.ProgettoRedattoDa,
        ];
        string?[] testi = [normalizzati.DescrizioneImpianto, normalizzati.NormeTecniche, normalizzati.RelazioneMateriali];
        if (campi.Any(c => c?.Length > LunghezzaMassimaCampo) || testi.Any(t => t?.Length > LunghezzaMassimaTesto))
        {
            errori.Add(ErroreDichiarazione.TestoTroppoLungo);
        }

        if (normalizzati.PotenzaImpegnabileKw is not null and not (> 0 and <= PotenzaMassimaKw))
        {
            errori.Add(ErroreDichiarazione.PotenzaNonValida);
        }

        if (normalizzati.DataFineLavori > oggi)
        {
            errori.Add(ErroreDichiarazione.DataFineLavoriFutura);
        }

        return (normalizzati, errori);
    }

    public static (IReadOnlyList<DatiAllegato> Dati, IReadOnlyList<ErroreDichiarazione> Errori) Valida(IReadOnlyList<DatiAllegato> allegati)
    {
        ArgumentNullException.ThrowIfNull(allegati);

        var normalizzati = allegati
            .Select(a => a with
            {
                TipoAllegato = Pulisci(a.TipoAllegato)?.ToLowerInvariant(),
                Descrizione = Pulisci(a.Descrizione),
                // Un documento collegato vuol dire che l'allegato c'è.
                Presente = a.Presente || a.DocumentoId is not null,
            })
            .ToList();

        var errori = new List<ErroreDichiarazione>();
        if (normalizzati.Any(a => a.TipoAllegato is null))
        {
            errori.Add(ErroreDichiarazione.TipoAllegatoNonValido);
        }

        // I facoltativi, e solo loro, hanno una descrizione e possono essere più d'uno.
        if (normalizzati.Any(a => a.TipoAllegato is not null && (a.TipoAllegato == TipoAllegatoFacoltativo) != (a.Descrizione is not null))
            || normalizzati.Any(a => a.Descrizione?.Length > LunghezzaMassimaCampo))
        {
            errori.Add(ErroreDichiarazione.DescrizioneAllegatoNonValida);
        }

        if (normalizzati.Where(a => a.TipoAllegato is not null && a.TipoAllegato != TipoAllegatoFacoltativo)
                .GroupBy(a => a.TipoAllegato).Any(g => g.Count() > 1))
        {
            errori.Add(ErroreDichiarazione.AllegatoDuplicato);
        }

        return (normalizzati, errori);
    }

    private static string? Pulisci(string? valore) => string.IsNullOrWhiteSpace(valore) ? null : valore.Trim();
}
