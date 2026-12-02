using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Servizi;

namespace Gestionale.Desktop.ViewModels;

/// <summary>Testi e regole di presentazione delle dichiarazioni di conformità (DM 37/08, ADR 0009).</summary>
public static class FormatoDichiarazioni
{
    public const string Bozza = "bozza";
    public const string Emessa = "emessa";
    public const string Firmata = "firmata";
    public const string Annullata = "annullata";
    public const string Facoltativo = "facoltativo";
    public const string Certificato = "certificato_requisiti";

    public static string Stato(string stato) => stato switch
    {
        Bozza => Testi.StatoDicoBozza,
        Emessa => Testi.StatoDicoEmessa,
        Firmata => Testi.StatoDicoFirmata,
        Annullata => Testi.StatoDicoAnnullata,
        _ => stato,
    };

    public static string Numero(int? numero, int? anno) =>
        numero is { } n ? string.Format(CultureInfo.CurrentCulture, Testi.NumeroDichiarazione, n, anno) : Testi.DichiarazioneSenzaNumero;

    /// <summary>Emessa o firmata, con il deposito allo sportello unico richiesto e non ancora segnato (art. 11).</summary>
    public static bool DaDepositare(string stato, bool depositoRichiesto, DateOnly? depositataIl) =>
        stato is Emessa or Firmata && depositoRichiesto && depositataIl is null;

    /// <summary>Il termine dei 30 giorni è a una settimana o superato.</summary>
    public static bool TermineVicino(DateOnly? termine, DateOnly oggi) => termine is { } t && t <= oggi.AddDays(7);

    public static string Obbligo(string obbligo) => obbligo switch
    {
        "sempre" => Testi.ObbligoSempre,
        "progetto" => Testi.ObbligoProgetto,
        "se_ricorre" => Testi.ObbligoSeRicorre,
        _ => Testi.ObbligoFacoltativo,
    };
}

public sealed record RigaElencoDichiarazione(
    Guid Id, string Numero, string Cliente, string Luogo, string Lavori, string FineLavori, string Deposito, bool DepositoVicino, string Stato);

/// <summary>Dichiarazioni di conformità con i filtri per stato; il Tecnico vede quelle dei suoi interventi.</summary>
public partial class DichiarazioniViewModel(ShellViewModel shell) : ViewModelBase
{
    private IReadOnlyList<SintesiDichiarazione> _tutte = [];
    private Dictionary<string, string> _tipologie = [];

    public ObservableCollection<RigaElencoDichiarazione> Righe { get; } = [];

    [ObservableProperty]
    public partial string Filtro { get; set; } = "";

    [ObservableProperty]
    public partial bool Caricamento { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaErrore))]
    public partial string? Errore { get; set; }

    public bool HaErrore => !string.IsNullOrEmpty(Errore);

    public bool Vuoto => !Caricamento && Righe.Count == 0 && !HaErrore;

    public string Conteggio => Righe.Count == 1
        ? Testi.ConteggioUnaDichiarazione
        : string.Format(CultureInfo.CurrentCulture, Testi.ConteggioDichiarazioni, Righe.Count);

    public bool FiltroTutte { get => Filtro == ""; set { if (value) { Filtra(""); } } }

    public bool FiltroBozze { get => Filtro == FormatoDichiarazioni.Bozza; set { if (value) { Filtra(FormatoDichiarazioni.Bozza); } } }

    public bool FiltroEmesse { get => Filtro == FormatoDichiarazioni.Emessa; set { if (value) { Filtra(FormatoDichiarazioni.Emessa); } } }

    public bool FiltroFirmate { get => Filtro == FormatoDichiarazioni.Firmata; set { if (value) { Filtra(FormatoDichiarazioni.Firmata); } } }

    public bool FiltroDaDepositare { get => Filtro == "deposito"; set { if (value) { Filtra("deposito"); } } }

    public bool FiltroAnnullate { get => Filtro == FormatoDichiarazioni.Annullata; set { if (value) { Filtra(FormatoDichiarazioni.Annullata); } } }

    public async Task CaricaAsync()
    {
        Caricamento = true;
        Errore = null;
        try
        {
            var risposta = await shell.Api.DichiarazioniAsync(null, null, null);
            if (risposta.Valore is not { } elenco)
            {
                Errore = risposta.Messaggio;
                return;
            }

            _tipologie = ((await shell.CatalogoDichiarazioniAsync()).Valore?.Tipologie ?? []).ToDictionary(t => t.Codice, t => t.Descrizione);
            _tutte = elenco;
            Mostra();
        }
        finally
        {
            Caricamento = false;
            OnPropertyChanged(nameof(Vuoto));
        }
    }

    [RelayCommand]
    private Task ApriAsync(RigaElencoDichiarazione riga) => shell.ApriDichiarazioneAsync(riga.Id);

    private void Filtra(string filtro)
    {
        if (Filtro == filtro)
        {
            return;
        }

        Filtro = filtro;
        foreach (var nome in new[] { nameof(FiltroTutte), nameof(FiltroBozze), nameof(FiltroEmesse), nameof(FiltroFirmate), nameof(FiltroDaDepositare), nameof(FiltroAnnullate) })
        {
            OnPropertyChanged(nome);
        }

        Mostra();
    }

    // L'elenco arriva intero: i filtri lavorano qui, compreso "da depositare" che non è uno stato.
    private void Mostra()
    {
        var oggi = DateOnly.FromDateTime(shell.Orologio.GetLocalNow().DateTime);
        Righe.Clear();
        foreach (var d in _tutte.Where(d => Filtro switch
        {
            "" => true,
            "deposito" => FormatoDichiarazioni.DaDepositare(d.Stato, d.DepositoRichiesto, d.DepositataIl),
            _ => d.Stato == Filtro,
        }))
        {
            var daDepositare = FormatoDichiarazioni.DaDepositare(d.Stato, d.DepositoRichiesto, d.DepositataIl);
            Righe.Add(new RigaElencoDichiarazione(
                d.DichiarazioneConformitaId,
                FormatoDichiarazioni.Numero(d.Numero, d.Anno),
                d.Committente ?? Testi.NonIndicato,
                d.Luogo,
                $"{d.Ambito}) · {_tipologie.GetValueOrDefault(d.Tipologia, d.Tipologia)}",
                d.DataFineLavori is { } fine ? FormatoImpianti.Data(fine) : "",
                d.DepositataIl is { } depositata
                    ? string.Format(CultureInfo.CurrentCulture, Testi.DepositataIlBreve, FormatoImpianti.Data(depositata))
                    : daDepositare && d.TermineDeposito is { } termine ? string.Format(CultureInfo.CurrentCulture, Testi.DepositoEntroBreve, FormatoImpianti.Data(termine)) : "",
                daDepositare && FormatoDichiarazioni.TermineVicino(d.TermineDeposito, oggi),
                FormatoDichiarazioni.Stato(d.Stato)));
        }

        OnPropertyChanged(nameof(Conteggio));
        OnPropertyChanged(nameof(Vuoto));
    }
}

public sealed record OpzioneFirmatario(Guid Id, string Nome)
{
    public override string ToString() => Nome;
}

public sealed record OpzioneDocumento(Guid? Id, string Nome)
{
    public override string ToString() => Nome;
}

/// <summary>Una riga degli allegati: il tipo del decreto, se c'è e, se serve, il PDF collegato.</summary>
public partial class RigaAllegatoDichiarazione : ObservableObject
{
    public RigaAllegatoDichiarazione(string tipo, string descrizioneTipo, string obbligo, bool presente, IReadOnlyList<OpzioneDocumento> documenti, Guid? documentoId, string? descrizione)
    {
        Tipo = tipo;
        DescrizioneTipo = descrizioneTipo;
        Obbligo = FormatoDichiarazioni.Obbligo(obbligo);
        Documenti = documenti;
        Presente = presente;
        Documento = documenti.FirstOrDefault(d => d.Id == documentoId) ?? documenti[0];
        Descrizione = descrizione ?? "";
    }

    public string Tipo { get; }

    public string DescrizioneTipo { get; }

    public string Obbligo { get; }

    public bool Facoltativo => Tipo == FormatoDichiarazioni.Facoltativo;

    public IReadOnlyList<OpzioneDocumento> Documenti { get; }

    [ObservableProperty]
    public partial bool Presente { get; set; }

    [ObservableProperty]
    public partial OpzioneDocumento Documento { get; set; }

    [ObservableProperty]
    public partial string Descrizione { get; set; }

    public DatiAllegatoDichiarazione Dati() =>
        new(Tipo, Presente || Documento.Id is not null, Documento.Id, Facoltativo ? Descrizione.Trim() : null);
}

/// <summary>
/// Scheda della dichiarazione. In bozza si compila e si collegano gli allegati; la
/// verifica del server dice cosa blocca l'emissione. Dopo l'emissione il contenuto è
/// fermo: restano PDF, copia firmata, deposito e annullamento. La firma e la
/// responsabilità restano all'impresa.
/// </summary>
public partial class SchedaDichiarazioneViewModel(ShellViewModel shell, Guid dichiarazioneId) : ViewModelBase
{
    private Dichiarazione? _dichiarazione;
    private int _versione;

    public ObservableCollection<string> ErroriBloccanti { get; } = [];

    public ObservableCollection<string> Avvisi { get; } = [];

    public ObservableCollection<RigaAllegatoDichiarazione> Allegati { get; } = [];

    public ObservableCollection<CampoScheda> Dati { get; } = [];

    public ObservableCollection<Documento> Documenti { get; } = [];

    public IReadOnlyList<Opzione> Tipologie { get; private set; } = [];

    public IReadOnlyList<Opzione> UsiEdificio { get; private set; } = [];

    public IReadOnlyList<Opzione> TipiGas { get; private set; } = [];

    public IReadOnlyList<OpzioneFirmatario> Dichiaranti { get; private set; } = [];

    public IReadOnlyList<OpzioneFirmatario> Responsabili { get; private set; } = [];

    [ObservableProperty]
    public partial string Titolo { get; set; } = "";

    [ObservableProperty]
    public partial string Stato { get; set; } = "";

    /// <summary>Passi del percorso del documento, vuoto se annullato.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<PassoPercorso> Passi { get; set; } = [];

    [ObservableProperty]
    public partial string? Sottotitolo { get; set; }

    [ObservableProperty]
    public partial string Ambito { get; set; } = "";

    [ObservableProperty]
    public partial bool AmbitoGas { get; set; }

    [ObservableProperty]
    public partial string Committente { get; set; } = "";

    [ObservableProperty]
    public partial string Proprietario { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConSpecificaTipologia))]
    public partial Opzione? Tipologia { get; set; }

    [ObservableProperty]
    public partial string TipologiaSpecifica { get; set; } = "";

    [ObservableProperty]
    public partial string DescrizioneImpianto { get; set; } = "";

    [ObservableProperty]
    public partial Opzione? TipoGas { get; set; }

    [ObservableProperty]
    public partial string Potenza { get; set; } = "";

    [ObservableProperty]
    public partial string ProprietarioIndirizzo { get; set; } = "";

    [ObservableProperty]
    public partial string Scala { get; set; } = "";

    [ObservableProperty]
    public partial string Piano { get; set; } = "";

    [ObservableProperty]
    public partial string Interno { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConSpecificaUso))]
    public partial Opzione? UsoEdificio { get; set; }

    [ObservableProperty]
    public partial string UsoSpecifica { get; set; } = "";

    [ObservableProperty]
    public partial bool RispettatoProgetto { get; set; }

    [ObservableProperty]
    public partial string ProgettoRedattoDa { get; set; } = "";

    [ObservableProperty]
    public partial bool SeguitaNormaTecnica { get; set; }

    [ObservableProperty]
    public partial string NormeTecniche { get; set; } = "";

    [ObservableProperty]
    public partial bool MaterialiIdonei { get; set; }

    [ObservableProperty]
    public partial bool ControlloEsitoPositivo { get; set; }

    [ObservableProperty]
    public partial string RelazioneMateriali { get; set; } = "";

    [ObservableProperty]
    public partial DateTime? DataFineLavori { get; set; }

    [ObservableProperty]
    public partial OpzioneFirmatario? Dichiarante { get; set; }

    [ObservableProperty]
    public partial OpzioneFirmatario? ResponsabileTecnico { get; set; }

    [ObservableProperty]
    public partial bool DepositoRichiesto { get; set; }

    [ObservableProperty]
    public partial string? Deposito { get; set; }

    [ObservableProperty]
    public partial bool DepositoVicino { get; set; }

    [ObservableProperty]
    public partial string? Annullamento { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SolaLettura))]
    public partial bool PuoModificare { get; set; }

    public bool SolaLettura => !PuoModificare;

    [ObservableProperty]
    public partial bool PuoEmettere { get; set; }

    [ObservableProperty]
    public partial bool PuoCaricareFirmata { get; set; }

    [ObservableProperty]
    public partial bool PuoDepositare { get; set; }

    [ObservableProperty]
    public partial bool PuoAnnullare { get; set; }

    [ObservableProperty]
    public partial bool PuoEliminare { get; set; }

    [ObservableProperty]
    public partial bool HaIntervento { get; set; }

    [ObservableProperty]
    public partial bool InCorso { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaErrore))]
    public partial string? Errore { get; set; }

    public bool HaErrore => !string.IsNullOrEmpty(Errore);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaAvviso))]
    public partial string? Avviso { get; set; }

    public bool HaAvviso => !string.IsNullOrEmpty(Avviso);

    public bool HaErroriBloccanti => ErroriBloccanti.Count > 0;

    public bool HaAvvisi => Avvisi.Count > 0;

    public bool PronteEmissione => PuoModificare && ErroriBloccanti.Count == 0;

    public bool SenzaDocumenti => Documenti.Count == 0;

    public bool ConSpecificaTipologia => Tipologia?.Codice == "altro";

    public bool ConSpecificaUso => UsoEdificio?.Codice == "altri_usi";

    public string NomePdf => _dichiarazione is { Numero: { } n } d
        ? $"dichiarazione-di-conformita-{d.Anno}-{n:D4}.pdf"
        : "bozza-di-dichiarazione-di-conformita.pdf";

    public async Task CaricaAsync()
    {
        var risposta = await shell.Api.DichiarazioneAsync(dichiarazioneId);
        if (risposta.Valore is not { } d)
        {
            Errore = risposta.Messaggio;
            return;
        }

        var catalogo = await shell.CatalogoDichiarazioniAsync();
        if (catalogo.Valore is not { } voci)
        {
            Errore = catalogo.Messaggio;
            return;
        }

        _dichiarazione = d;
        _versione = d.Versione;
        var bozza = d.Stato == FormatoDichiarazioni.Bozza;

        Tipologie = [.. voci.Tipologie.Select(v => new Opzione(v.Codice, v.Descrizione))];
        UsiEdificio = [new Opzione("", Testi.NessunValore), .. voci.UsiEdificio.Select(v => new Opzione(v.Codice, v.Descrizione))];
        TipiGas = [new Opzione("", Testi.NessunValore), .. voci.TipiGas.Select(v => new Opzione(v.Codice, v.Descrizione))];
        var firmatari = bozza && shell.CompilaDichiarazioni ? (await shell.Api.FirmatariAsync()).Valore ?? [] : [];
        Dichiaranti = [.. firmatari.Where(f => f.Titolare).Select(f => new OpzioneFirmatario(f.UtenteId, f.Nome))];
        Responsabili = [.. firmatari.Where(f => f.ResponsabileTecnico).Select(f => new OpzioneFirmatario(f.UtenteId, f.Nome))];
        OnPropertyChanged(nameof(Tipologie));
        OnPropertyChanged(nameof(UsiEdificio));
        OnPropertyChanged(nameof(TipiGas));
        OnPropertyChanged(nameof(Dichiaranti));
        OnPropertyChanged(nameof(Responsabili));

        Titolo = d.Numero is null
            ? Testi.TitoloBozzaDichiarazione
            : string.Format(CultureInfo.CurrentCulture, Testi.TitoloDichiarazione, FormatoDichiarazioni.Numero(d.Numero, d.Anno));
        Stato = FormatoDichiarazioni.Stato(d.Stato);
        Passi = Percorso.Dichiarazione(d.Stato, d.DepositoRichiesto, d.DepositataIl);
        Sottotitolo = string.Join(" · ", new[] { d.Committente, d.Luogo }.Where(v => !string.IsNullOrEmpty(v)));
        var ambito = voci.Ambiti.FirstOrDefault(a => a.Codice == d.Ambito);
        Ambito = ambito is null ? d.Ambito : $"{d.Ambito}) {ambito.Descrizione}";
        AmbitoGas = d.Ambito == "e";
        Committente = d.Committente ?? Testi.NonIndicato;
        Proprietario = d.Proprietario ?? Testi.NonIndicato;

        Tipologia = Tipologie.FirstOrDefault(o => o.Codice == d.Tipologia);
        TipologiaSpecifica = d.TipologiaSpecifica ?? "";
        DescrizioneImpianto = d.DescrizioneImpianto ?? "";
        TipoGas = TipiGas.FirstOrDefault(o => o.Codice == (d.TipoGas ?? "")) ?? TipiGas[0];
        Potenza = d.PotenzaImpegnabileKw is { } kw ? kw.ToString("0.##", CultureInfo.CurrentCulture) : "";
        ProprietarioIndirizzo = d.ProprietarioIndirizzo ?? "";
        Scala = d.Scala ?? "";
        Piano = d.Piano ?? "";
        Interno = d.Interno ?? "";
        UsoEdificio = UsiEdificio.FirstOrDefault(o => o.Codice == (d.UsoEdificio ?? "")) ?? UsiEdificio[0];
        UsoSpecifica = d.UsoSpecifica ?? "";
        RispettatoProgetto = d.RispettatoProgetto;
        ProgettoRedattoDa = d.ProgettoRedattoDa ?? "";
        SeguitaNormaTecnica = d.SeguitaNormaTecnica;
        NormeTecniche = d.NormeTecniche ?? "";
        MaterialiIdonei = d.MaterialiIdonei;
        ControlloEsitoPositivo = d.ControlloEsitoPositivo;
        RelazioneMateriali = d.RelazioneMateriali ?? "";
        DataFineLavori = FormatoImpianti.PerSelettore(d.DataFineLavori);
        Dichiarante = Dichiaranti.FirstOrDefault(f => f.Id == d.DichiaranteUtenteId);
        ResponsabileTecnico = Responsabili.FirstOrDefault(f => f.Id == d.ResponsabileTecnicoId);
        DepositoRichiesto = d.DepositoRichiesto;

        var oggi = DateOnly.FromDateTime(shell.Orologio.GetLocalNow().DateTime);
        var daDepositare = FormatoDichiarazioni.DaDepositare(d.Stato, d.DepositoRichiesto, d.DepositataIl);
        Deposito = d.DepositataIl is { } depositata
            ? string.Format(CultureInfo.CurrentCulture, Testi.DepositataIlValore, FormatoImpianti.Data(depositata), d.ProtocolloDeposito ?? Testi.NonIndicato)
            : daDepositare && d.TermineDeposito is { } termine
                ? string.Format(CultureInfo.CurrentCulture, Testi.DepositoEntroValore, FormatoImpianti.Data(termine))
                : null;
        DepositoVicino = daDepositare && FormatoDichiarazioni.TermineVicino(d.TermineDeposito, oggi);
        Annullamento = d.Stato == FormatoDichiarazioni.Annullata
            ? string.Format(CultureInfo.CurrentCulture, Testi.AnnullataIlValore, FormatoInterventi.DataOra(d.AnnullataIl), d.MotivoAnnullamento)
            : null;

        Dati.Clear();
        if (d.EmessaIl is { } emessa)
        {
            Dati.Add(new(Testi.EmessaIl, FormatoInterventi.DataOra(emessa)));
        }

        if (d.FirmataIl is { } firmata)
        {
            Dati.Add(new(Testi.FirmataIl, FormatoInterventi.DataOra(firmata)));
        }

        Documenti.Clear();
        foreach (var documento in (await shell.Api.DocumentiDichiarazioneAsync(dichiarazioneId)).Valore ?? [])
        {
            Documenti.Add(documento);
        }

        await CaricaAllegatiAsync(d, voci);

        ErroriBloccanti.Clear();
        Avvisi.Clear();
        foreach (var v in d.Verifica)
        {
            (v.Bloccante ? ErroriBloccanti : Avvisi).Add(v.Messaggio);
        }

        var compila = shell.CompilaDichiarazioni;
        var firma = shell.FirmaDichiarazioni;
        PuoModificare = compila && bozza;
        PuoEmettere = firma && bozza;
        PuoEliminare = compila && bozza;
        PuoCaricareFirmata = firma && d.Stato == FormatoDichiarazioni.Emessa;
        PuoDepositare = compila && d.Stato == FormatoDichiarazioni.Firmata && daDepositare;
        PuoAnnullare = firma && d.Stato is FormatoDichiarazioni.Emessa or FormatoDichiarazioni.Firmata;
        HaIntervento = d.InterventoId is not null;
        OnPropertyChanged(nameof(HaErroriBloccanti));
        OnPropertyChanged(nameof(HaAvvisi));
        OnPropertyChanged(nameof(PronteEmissione));
        OnPropertyChanged(nameof(SenzaDocumenti));
        OnPropertyChanged(nameof(NomePdf));
    }

    /// <summary>Scarica il PDF; il salvataggio su disco lo fa la vista.</summary>
    public async Task<byte[]?> PdfAsync()
    {
        var risposta = await shell.Api.PdfDichiarazioneAsync(dichiarazioneId);
        Errore = risposta.Valore is null ? risposta.Messaggio : null;
        return risposta.Valore;
    }

    public void SegnalaPdfSalvato(string percorso) =>
        Avviso = string.Format(CultureInfo.CurrentCulture, Testi.PdfDichiarazioneSalvato, percorso);

    public async Task<byte[]?> ContenutoDocumentoAsync(Documento documento)
    {
        ArgumentNullException.ThrowIfNull(documento);

        var risposta = await shell.Api.ContenutoDocumentoDichiarazioneAsync(dichiarazioneId, documento.DocumentoId);
        Errore = risposta.Valore is null ? risposta.Messaggio : null;
        return risposta.Valore;
    }

    /// <summary>Un PDF da usare come allegato (progetto, schema): lo carica la vista dopo la scelta del file.</summary>
    public Task CaricaDocumentoAsync(byte[] dati, string nome) => EseguiAsync(async () =>
    {
        // Prima si salva la bozza, così il caricamento non perde quello che si stava scrivendo.
        if (await SalvaBozzaAsync() is { } errore)
        {
            return errore;
        }

        var risposta = await shell.Api.CaricaDocumentoDichiarazioneAsync(dichiarazioneId, new ModuloFile(dati, nome, null));
        return risposta.Riuscita ? null : risposta.Messaggio;
    }, Testi.DocumentoDichiarazioneCaricato);

    /// <summary>La copia con le firme: la dichiarazione emessa diventa firmata e non cambia più.</summary>
    public Task CaricaFirmataAsync(byte[] dati, string nome) => EseguiAsync(async () =>
    {
        var risposta = await shell.Api.FirmaDichiarazioneAsync(dichiarazioneId, new ModuloFile(dati, nome, null, _versione));
        return risposta.Riuscita ? null : risposta.Messaggio;
    }, Testi.CopiaFirmataCaricata);

    public void SegnalaFileTroppoGrande(string nome) =>
        Errore = string.Format(CultureInfo.CurrentCulture, Testi.DocumentoTroppoGrande, nome);

    [RelayCommand]
    private Task IndietroAsync() => shell.ApriDichiarazioniAsync();

    [RelayCommand]
    private Task ApriImpiantoAsync() => _dichiarazione is { } d ? shell.ApriImpiantoAsync(d.ImpiantoId) : Task.CompletedTask;

    [RelayCommand]
    private Task ApriInterventoAsync() => _dichiarazione?.InterventoId is { } id ? shell.ApriInterventoAsync(id) : Task.CompletedTask;

    [RelayCommand]
    private Task SalvaAsync() => EseguiAsync(SalvaBozzaAsync, Testi.DichiarazioneSalvata);

    /// <summary>Emissione: prima salva, poi chiede il numero. Se mancano dati il server dice quali.</summary>
    [RelayCommand]
    private Task EmettiAsync() => EseguiAsync(async () =>
    {
        if (await SalvaBozzaAsync() is { } errore)
        {
            return errore;
        }

        var risposta = await shell.Api.EmettiDichiarazioneAsync(dichiarazioneId, _versione);
        return risposta.Riuscita ? null : risposta.Messaggio;
    }, Testi.DichiarazioneEmessa);

    [RelayCommand]
    private void AggiungiFacoltativo()
    {
        var documenti = Allegati.FirstOrDefault()?.Documenti ?? [new OpzioneDocumento(null, Testi.NessunDocumentoCollegato)];
        Allegati.Add(new RigaAllegatoDichiarazione(FormatoDichiarazioni.Facoltativo, Testi.AllegatoFacoltativo, FormatoDichiarazioni.Facoltativo, true, documenti, null, null));
    }

    [RelayCommand]
    private void TogliFacoltativo(RigaAllegatoDichiarazione riga)
    {
        if (riga.Facoltativo)
        {
            Allegati.Remove(riga);
        }
    }

    [RelayCommand]
    private void Elimina()
    {
        if (_dichiarazione is not { } d)
        {
            return;
        }

        shell.MostraDialogo(new ConfermaViewModel(
            shell, Testi.TitoloEliminaDichiarazione, Testi.SpiegazioneEliminaDichiarazione, Testi.EliminaBozza,
            async () =>
            {
                var risposta = await shell.Api.EliminaDichiarazioneAsync(d.DichiarazioneConformitaId, _versione);
                if (risposta.Riuscita)
                {
                    _ = shell.ApriDichiarazioniAsync();
                }

                return risposta.Riuscita ? null : risposta.Messaggio;
            }));
    }

    [RelayCommand]
    private void SegnaDeposito()
    {
        if (_dichiarazione is { } d)
        {
            shell.MostraDialogo(new DepositoDichiarazioneViewModel(shell, d.DichiarazioneConformitaId, _versione, () => _ = RicaricaAsync(Testi.DepositoSegnato)));
        }
    }

    [RelayCommand]
    private void Annulla()
    {
        if (_dichiarazione is not { } d)
        {
            return;
        }

        shell.MostraDialogo(new MotivoViewModel(
            shell, Testi.TitoloAnnullaDichiarazione, Testi.SpiegazioneAnnullaDichiarazione, Testi.AnnullaDichiarazione,
            async motivo =>
            {
                var risposta = await shell.Api.AnnullaDichiarazioneAsync(d.DichiarazioneConformitaId, _versione, motivo);
                return risposta.Riuscita ? null : risposta.Messaggio;
            },
            () => _ = CaricaAsync()));
    }

    // Allegati: tutti i tipi non facoltativi del catalogo, anche se la bozza non li ha ancora; poi i facoltativi indicati.
    private async Task CaricaAllegatiAsync(Dichiarazione d, CatalogoDichiarazioni voci)
    {
        var documenti = new List<OpzioneDocumento> { new(null, Testi.NessunDocumentoCollegato) };
        if (d.Stato == FormatoDichiarazioni.Bozza && shell.CompilaDichiarazioni)
        {
            var impianto = (await shell.Api.DocumentiAsync(d.ImpiantoId)).Valore ?? [];
            documenti.AddRange(impianto.Concat(Documenti.Where(x => x.Categoria == "documento"))
                .Where(x => x.TipoMime == "application/pdf")
                .Select(x => new OpzioneDocumento(x.DocumentoId, x.NomeOriginale)));
        }

        // Il certificato dei requisiti è dei dati aziendali: se chi guarda non li legge, si mostra quello già collegato.
        var certificati = shell.VedeAzienda && d.Stato == FormatoDichiarazioni.Bozza
            ? ((await shell.Api.CertificatiRequisitiAsync()).Valore ?? []).Select(x => new OpzioneDocumento(x.DocumentoId, x.NomeOriginale)).ToList()
            : [];
        var collegati = d.Allegati.Where(a => a.DocumentoId is not null && documenti.All(o => o.Id != a.DocumentoId))
            .Select(a => new OpzioneDocumento(a.DocumentoId, a.NomeDocumento ?? Testi.Documento))
            .ToList();

        Allegati.Clear();
        foreach (var tipo in voci.TipiAllegato.Where(t => t.Obbligo != FormatoDichiarazioni.Facoltativo))
        {
            var allegato = d.Allegati.FirstOrDefault(a => a.TipoAllegato == tipo.Codice);
            IReadOnlyList<OpzioneDocumento> opzioni = tipo.Codice == FormatoDichiarazioni.Certificato
                ? [documenti[0], .. certificati, .. collegati.Where(c => certificati.All(x => x.Id != c.Id))]
                : [.. documenti, .. collegati];
            Allegati.Add(new RigaAllegatoDichiarazione(
                tipo.Codice, tipo.Descrizione, tipo.Obbligo ?? "", allegato?.Presente ?? false, opzioni, allegato?.DocumentoId, null));
        }

        foreach (var allegato in d.Allegati.Where(a => a.TipoAllegato == FormatoDichiarazioni.Facoltativo))
        {
            Allegati.Add(new RigaAllegatoDichiarazione(
                allegato.TipoAllegato, Testi.AllegatoFacoltativo, FormatoDichiarazioni.Facoltativo, allegato.Presente, [.. documenti, .. collegati], allegato.DocumentoId, allegato.Descrizione));
        }
    }

    // Salva contenuto e allegati della bozza; restituisce il messaggio d'errore, oppure null.
    private async Task<string?> SalvaBozzaAsync()
    {
        if (_dichiarazione is null || !PuoModificare)
        {
            return null;
        }

        if (Tipologia is not { } tipologia)
        {
            return Testi.ScegliTipologiaLavori;
        }

        if (!FormatoImpianti.ProvaDecimale(Potenza, out var potenza))
        {
            return Testi.PotenzaNonNumerica;
        }

        var dati = new DatiDichiarazione(
            tipologia.Codice,
            ConSpecificaTipologia ? Vuoto(TipologiaSpecifica) : null,
            Vuoto(DescrizioneImpianto),
            AmbitoGas ? Vuoto(TipoGas?.Codice) : null,
            potenza,
            _dichiarazione.CommittenteClienteId,
            _dichiarazione.ProprietarioClienteId,
            Vuoto(ProprietarioIndirizzo),
            Vuoto(Scala),
            Vuoto(Piano),
            Vuoto(Interno),
            Vuoto(UsoEdificio?.Codice),
            ConSpecificaUso ? Vuoto(UsoSpecifica) : null,
            RispettatoProgetto,
            RispettatoProgetto ? Vuoto(ProgettoRedattoDa) : null,
            SeguitaNormaTecnica,
            SeguitaNormaTecnica ? Vuoto(NormeTecniche) : null,
            MaterialiIdonei,
            ControlloEsitoPositivo,
            Vuoto(RelazioneMateriali),
            DataFineLavori is { } fine ? DateOnly.FromDateTime(fine) : null,
            Dichiarante?.Id,
            ResponsabileTecnico?.Id,
            DepositoRichiesto,
            _versione);
        var risposta = await shell.Api.AggiornaDichiarazioneAsync(dichiarazioneId, dati);
        if (risposta.Valore is not { } scritto)
        {
            return risposta.Messaggio;
        }

        _versione = scritto.Versione;
        var allegati = await shell.Api.SalvaAllegatiDichiarazioneAsync(dichiarazioneId, _versione, [.. Allegati.Select(a => a.Dati())]);
        if (allegati.Valore is { } scrittiAllegati)
        {
            _versione = scrittiAllegati.Versione;
        }

        return allegati.Riuscita ? null : allegati.Messaggio;
    }

    private async Task RicaricaAsync(string avviso)
    {
        await CaricaAsync();
        Avviso = avviso;
    }

    private async Task EseguiAsync(Func<Task<string?>> lavoro, string riuscito)
    {
        if (InCorso || _dichiarazione is null)
        {
            return;
        }

        InCorso = true;
        Errore = null;
        Avviso = null;
        try
        {
            var errore = await lavoro();
            await CaricaAsync();
            Errore = errore;
            Avviso = errore is null ? riuscito : null;
        }
        finally
        {
            InCorso = false;
        }
    }

    private static string? Vuoto(string? valore) => string.IsNullOrWhiteSpace(valore) ? null : valore.Trim();
}

/// <summary>Nuova bozza da un impianto o da un intervento chiuso: lettera dell'art. 1 e tipologia dei lavori.</summary>
public partial class NuovaDichiarazioneViewModel : DialogoViewModel
{
    private readonly Guid _impiantoId;
    private readonly Guid? _interventoId;
    private readonly Action<Guid> _creata;
    private Guid _id;

    public NuovaDichiarazioneViewModel(
        ShellViewModel shell, Guid impiantoId, Guid? interventoId, string? tipoIntervento, CatalogoDichiarazioni catalogo, Action<Guid> creata) : base(shell)
    {
        ArgumentNullException.ThrowIfNull(catalogo);

        _impiantoId = impiantoId;
        _interventoId = interventoId;
        _creata = creata;
        Ambiti = [.. catalogo.Ambiti.Where(a => a.Gestito).Select(a => new Opzione(a.Codice, $"{a.Codice}) {a.Descrizione}"))];
        Tipologie = [.. catalogo.Tipologie.Select(t => new Opzione(t.Codice, t.Descrizione))];
        Ambito = Ambiti.FirstOrDefault();

        // Un'installazione è di norma un impianto nuovo; il resto lo sceglie chi compila.
        Tipologia = tipoIntervento == "installazione" ? Tipologie.FirstOrDefault(t => t.Codice == "nuovo_impianto") : null;
    }

    public IReadOnlyList<Opzione> Ambiti { get; }

    public IReadOnlyList<Opzione> Tipologie { get; }

    public bool DaIntervento => _interventoId is not null;

    [ObservableProperty]
    public partial Opzione? Ambito { get; set; }

    [ObservableProperty]
    public partial Opzione? Tipologia { get; set; }

    protected override async Task<string?> EseguiAsync()
    {
        if (Ambito is not { } ambito)
        {
            return Testi.ScegliAmbitoDichiarazione;
        }

        if (Tipologia is not { } tipologia)
        {
            return Testi.ScegliTipologiaLavori;
        }

        var risposta = await Shell.Api.CreaDichiarazioneAsync(new DatiNuovaDichiarazione(_impiantoId, _interventoId, ambito.Codice, tipologia.Codice));
        _id = risposta.Valore?.Id ?? Guid.Empty;
        return risposta.Riuscita ? null : risposta.Messaggio;
    }

    protected override void DopoIlSalvataggio() => _creata(_id);
}

/// <summary>Deposito allo sportello unico per l'edilizia (art. 11): data e protocollo.</summary>
public partial class DepositoDichiarazioneViewModel : DialogoViewModel
{
    private readonly Guid _dichiarazioneId;
    private readonly int _versione;
    private readonly Action _salvato;

    public DepositoDichiarazioneViewModel(ShellViewModel shell, Guid dichiarazioneId, int versione, Action salvato) : base(shell)
    {
        _dichiarazioneId = dichiarazioneId;
        _versione = versione;
        _salvato = salvato;
        DepositataIl = shell.Orologio.GetLocalNow().Date;
    }

    [ObservableProperty]
    public partial DateTime? DepositataIl { get; set; }

    [ObservableProperty]
    public partial string Protocollo { get; set; } = "";

    protected override async Task<string?> EseguiAsync()
    {
        if (DepositataIl is not { } data)
        {
            return Testi.DataDepositoMancante;
        }

        var risposta = await Shell.Api.DepositoDichiarazioneAsync(_dichiarazioneId, _versione, DateOnly.FromDateTime(data), Vuoto(Protocollo));
        return risposta.Riuscita ? null : risposta.Messaggio;
    }

    protected override void DopoIlSalvataggio() => _salvato();
}
