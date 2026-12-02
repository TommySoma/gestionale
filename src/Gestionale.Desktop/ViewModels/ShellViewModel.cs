using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gestionale.Desktop.Servizi;

namespace Gestionale.Desktop.ViewModels;

/// <summary>
/// Struttura dell'applicazione: barra laterale, barra superiore con l'utente,
/// contenuto al centro e un eventuale dialogo sopra.
/// </summary>
public partial class ShellViewModel(ClientApi api, Profilo profilo, INavigazione navigazione, PreferenzaTema tema) : ViewModelBase
{
    private static readonly Dictionary<string, string> s_nomiRuolo = new(StringComparer.Ordinal)
    {
        ["titolare"] = "Titolare",
        ["amministrativo"] = "Amministrativo",
        ["responsabile_tecnico"] = "Responsabile tecnico",
        ["tecnico"] = "Tecnico",
        ["sola_lettura"] = "Sola lettura",
        ["amministratore_sistema"] = "Amministratore di sistema",
    };

    public Profilo Profilo { get; } = profilo;

    public ClientApi Api { get; } = api;

    public string NomeUtente => $"{Profilo.Nome} {Profilo.Cognome}";

    // Ruoli nell'ordine del piano, dal Titolare alla Sola lettura.
    public string Ruolo => string.Join(", ", s_nomiRuolo.Where(r => Profilo.Ruoli.Contains(r.Key)).Select(r => r.Value));

    public string Iniziali => $"{Profilo.Nome.FirstOrDefault()}{Profilo.Cognome.FirstOrDefault()}".ToUpperInvariant();

    // Gruppi della barra laterale: il titolo compare solo se il ruolo vede almeno una voce.
    public bool VedeGruppoLavoro => VedeInterventi || VedeScadenze || VedeImpianti || VedeClienti;

    public bool VedeGruppoCommerciale => VedePreventivi || VedeListino;

    public bool VedeGruppoNormativa => VedeRapporti || VedeBollini || VedeInvii || VedeDichiarazioni || VedeComunicazioniFgas;

    public bool VedeClienti => Profilo.Ha("clienti.lettura");

    public bool ModificaClienti => Profilo.Ha("clienti.scrittura");

    public bool AnonimizzaClienti => Profilo.Ha("clienti.anonimizzazione");

    public bool VedeImpianti => Profilo.Ha("impianti.lettura");

    // Con l'ambito "propri" (il Tecnico) non si creano impianti nuovi.
    public bool ModificaImpianti => Profilo.Permessi.Any(p => p.Codice == "impianti.scrittura" && p.Ambito == "tutti");

    public bool VedeInterventi => Profilo.Ha("interventi.lettura");

    // Creare, pianificare, riassegnare e annullare spetta a chi ha l'ambito su tutto.
    public bool PianificaInterventi => Profilo.Permessi.Any(p => p.Codice == "interventi.scrittura" && p.Ambito == "tutti");

    // Avviare e chiudere: anche il Tecnico, sui propri interventi.
    public bool ScriveInterventi => Profilo.Ha("interventi.scrittura");

    public bool VedeScadenze => Profilo.Ha("scadenze.lettura");

    // Correggere le date e registrare i richiami spetta all'ufficio (il Tecnico ha solo la lettura).
    public bool GestisceScadenze => Profilo.Ha("scadenze.scrittura");

    /// <summary>Data e ora correnti; nei test si fissa per avere schermate ripetibili.</summary>
    public TimeProvider Orologio { get; init; } = TimeProvider.System;

    /// <summary>La casella di ricerca in cima alla finestra.</summary>
    public RicercaGlobaleViewModel Ricerca => field ??= new(this);

    [ObservableProperty]
    public partial ViewModelBase? Contenuto { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaDialogo), nameof(DialogoLaterale))]
    public partial ViewModelBase? Dialogo { get; set; }

    public bool HaDialogo => Dialogo is not null;

    /// <summary>Il dialogo aperto va nel pannello a destra invece che al centro.</summary>
    public bool DialogoLaterale => Dialogo is DialogoViewModel { Laterale: true };

    [ObservableProperty]
    public partial bool OggiAttivo { get; set; }

    [ObservableProperty]
    public partial bool ClientiAttivo { get; set; }

    [ObservableProperty]
    public partial bool ImpiantiAttivo { get; set; }

    [ObservableProperty]
    public partial bool InterventiAttivo { get; set; }

    [ObservableProperty]
    public partial bool ScadenzeAttivo { get; set; }

    [ObservableProperty]
    public partial bool PreventiviAttivo { get; set; }

    [ObservableProperty]
    public partial bool ListinoAttivo { get; set; }

    [ObservableProperty]
    public partial bool AziendaAttivo { get; set; }

    public bool VedePreventivi => Profilo.Ha("preventivi.lettura");

    public bool GestiscePreventivi => Profilo.Ha("preventivi.scrittura");

    public bool VedeListino => Profilo.Ha("listino.lettura");

    public bool GestisceListino => Profilo.Ha("listino.scrittura");

    public bool VedeAzienda => Profilo.Ha("azienda.lettura");

    public bool GestisceAzienda => Profilo.Ha("azienda.scrittura");

    [RelayCommand]
    public async Task ApriPreventiviAsync()
    {
        Evidenzia(nameof(PreventiviAttivo));
        var preventivi = new PreventiviViewModel(this);
        Contenuto = preventivi;
        await preventivi.CaricaAsync();
    }

    public async Task ApriPreventivoAsync(Guid preventivoId)
    {
        Evidenzia(nameof(PreventiviAttivo));
        var scheda = new SchedaPreventivoViewModel(this, preventivoId);
        Contenuto = scheda;
        await scheda.CaricaAsync();
    }

    [RelayCommand]
    public async Task ApriListinoAsync()
    {
        Evidenzia(nameof(ListinoAttivo));
        var listino = new ListinoViewModel(this);
        Contenuto = listino;
        await listino.CaricaAsync();
    }

    [ObservableProperty]
    public partial bool RapportiAttivo { get; set; }

    [ObservableProperty]
    public partial bool BolliniAttivo { get; set; }

    [ObservableProperty]
    public partial bool InviiAttivo { get; set; }

    public bool VedeRapporti => Profilo.Ha("rapporti_controllo.lettura");

    public bool CompilaRapporti => Profilo.Ha("rapporti_controllo.scrittura");

    /// <summary>Un rapporto nuovo senza intervento lo crea solo chi compila su tutti gli impianti.</summary>
    public bool CreaRapportiLiberi => Profilo.Permessi.Any(p => p.Codice == "rapporti_controllo.scrittura" && p.Ambito == "tutti");

    public bool FirmaRapporti => Profilo.Ha("rapporti_controllo.firma");

    public bool VedeBollini => Profilo.Ha("bollini.lettura");

    public bool GestisceBollini => Profilo.Ha("bollini.scrittura");

    /// <summary>Un invio contiene i rapporti di tutta l'azienda: il Tecnico non lo vede.</summary>
    public bool VedeInvii => Profilo.Permessi.Any(p => p.Codice == "bollini.lettura" && p.Ambito == "tutti");

    /// <summary>L'importazione scrive clienti e impianti di tutta l'azienda: serve scriverli su tutti.</summary>
    public bool ImportaDati => Profilo.Permessi.Any(p => p.Codice == "clienti.scrittura" && p.Ambito == "tutti")
        && Profilo.Permessi.Any(p => p.Codice == "impianti.scrittura" && p.Ambito == "tutti");

    /// <summary>I promemoria ai clienti li invia chi gestisce le scadenze di tutta l'azienda.</summary>
    public bool InviaPromemoria => Profilo.Permessi.Any(p => p.Codice == "scadenze.scrittura" && p.Ambito == "tutti");

    public bool VedeFgas => Profilo.Ha("fgas.lettura");

    /// <summary>Registrare operazioni e dati delle apparecchiature: anche il Tecnico, sui propri impianti.</summary>
    public bool ScriveFgas => Profilo.Ha("fgas.scrittura");

    /// <summary>Annullare, togliere apparecchiature e segnare le comunicazioni spetta all'ufficio.</summary>
    public bool GestisceFgas => Profilo.Permessi.Any(p => p.Codice == "fgas.scrittura" && p.Ambito == "tutti");

    /// <summary>Le comunicazioni alla Banca dati FGAS riguardano tutta l'azienda: il Tecnico non le vede.</summary>
    public bool VedeComunicazioniFgas => Profilo.Permessi.Any(p => p.Codice == "fgas.lettura" && p.Ambito == "tutti");

    [ObservableProperty]
    public partial bool FgasAttivo { get; set; }

    [RelayCommand]
    public async Task ApriComunicazioniFgasAsync()
    {
        Evidenzia(nameof(FgasAttivo));
        var comunicazioni = new ComunicazioniFgasViewModel(this);
        Contenuto = comunicazioni;
        await comunicazioni.CaricaAsync();
    }

    public void ApriImportazione()
    {
        Evidenzia(nameof(ClientiAttivo));
        Contenuto = new ImportazioneViewModel(this);
    }

    [RelayCommand]
    public async Task ApriRapportiAsync()
    {
        Evidenzia(nameof(RapportiAttivo));
        var rapporti = new RapportiViewModel(this);
        Contenuto = rapporti;
        await rapporti.CaricaAsync();
    }

    public async Task ApriRapportoAsync(Guid rapportoId)
    {
        Evidenzia(nameof(RapportiAttivo));
        var scheda = new SchedaRapportoViewModel(this, rapportoId);
        Contenuto = scheda;
        await scheda.CaricaAsync();
    }

    [RelayCommand]
    public async Task ApriBolliniAsync()
    {
        Evidenzia(nameof(BolliniAttivo));
        var bollini = new BolliniViewModel(this);
        Contenuto = bollini;
        await bollini.CaricaAsync();
    }

    [RelayCommand]
    public async Task ApriInviiAsync()
    {
        Evidenzia(nameof(InviiAttivo));
        var invii = new InviiViewModel(this);
        Contenuto = invii;
        await invii.CaricaAsync();
    }

    public async Task ApriInvioAsync(Guid invioId, string? avviso)
    {
        Evidenzia(nameof(InviiAttivo));
        var scheda = new SchedaInvioViewModel(this, invioId, avviso);
        Contenuto = scheda;
        await scheda.CaricaAsync();
    }

    [RelayCommand]
    public async Task ApriDatiAziendaliAsync()
    {
        Evidenzia(nameof(AziendaAttivo));
        var dati = new DatiAziendaliViewModel(this);
        Contenuto = dati;
        await dati.CaricaAsync();
    }

    /// <summary>La pagina iniziale: interventi di oggi, scadenze della settimana, preventivi in attesa.</summary>
    [RelayCommand]
    public async Task ApriOggiAsync()
    {
        Evidenzia(nameof(OggiAttivo));
        var oggi = new OggiViewModel(this);
        Contenuto = oggi;
        await oggi.CaricaAsync();
    }

    // Una sola voce della barra laterale è evidenziata: quella dell'area aperta.
    private void Evidenzia(string area)
    {
        OggiAttivo = area == nameof(OggiAttivo);
        ClientiAttivo = area == nameof(ClientiAttivo);
        ImpiantiAttivo = area == nameof(ImpiantiAttivo);
        InterventiAttivo = area == nameof(InterventiAttivo);
        ScadenzeAttivo = area == nameof(ScadenzeAttivo);
        PreventiviAttivo = area == nameof(PreventiviAttivo);
        ListinoAttivo = area == nameof(ListinoAttivo);
        AziendaAttivo = area == nameof(AziendaAttivo);
        RapportiAttivo = area == nameof(RapportiAttivo);
        BolliniAttivo = area == nameof(BolliniAttivo);
        InviiAttivo = area == nameof(InviiAttivo);
        FgasAttivo = area == nameof(FgasAttivo);
        DichiarazioniAttivo = area == nameof(DichiarazioniAttivo);
    }

    public bool VedeDichiarazioni => Profilo.Ha("dichiarazioni_conformita.lettura");

    /// <summary>Compilare, allegare e segnare il deposito spetta all'ufficio: il Tecnico legge soltanto.</summary>
    public bool CompilaDichiarazioni => Profilo.Permessi.Any(p => p.Codice == "dichiarazioni_conformita.scrittura" && p.Ambito == "tutti");

    public bool FirmaDichiarazioni => Profilo.Ha("dichiarazioni_conformita.firma");

    [ObservableProperty]
    public partial bool DichiarazioniAttivo { get; set; }

    [RelayCommand]
    public async Task ApriDichiarazioniAsync()
    {
        Evidenzia(nameof(DichiarazioniAttivo));
        var dichiarazioni = new DichiarazioniViewModel(this);
        Contenuto = dichiarazioni;
        await dichiarazioni.CaricaAsync();
    }

    public async Task ApriDichiarazioneAsync(Guid dichiarazioneId)
    {
        Evidenzia(nameof(DichiarazioniAttivo));
        var scheda = new SchedaDichiarazioneViewModel(this, dichiarazioneId);
        Contenuto = scheda;
        await scheda.CaricaAsync();
    }

    private CatalogoDichiarazioni? _catalogoDichiarazioni;

    /// <summary>Il catalogo del DM 37/08 cambia solo con una migrazione: si legge una volta per sessione.</summary>
    public async Task<Risposta<CatalogoDichiarazioni>> CatalogoDichiarazioniAsync()
    {
        if (_catalogoDichiarazioni is { } catalogo)
        {
            return new Risposta<CatalogoDichiarazioni>(System.Net.HttpStatusCode.OK, catalogo, null);
        }

        var risposta = await Api.CatalogoDichiarazioniAsync();
        _catalogoDichiarazioni = risposta.Valore;
        return risposta;
    }

    private VociImpianti? _vociImpianti;

    [RelayCommand]
    public async Task ApriClientiAsync()
    {
        Evidenzia(nameof(ClientiAttivo));
        var clienti = new ClientiViewModel(this);
        Contenuto = clienti;
        await clienti.CaricaAsync();
    }

    public async Task ApriClienteAsync(Guid clienteId)
    {
        Evidenzia(nameof(ClientiAttivo));
        var scheda = new SchedaClienteViewModel(this, clienteId);
        Contenuto = scheda;
        await scheda.CaricaAsync();
    }

    [RelayCommand]
    public async Task ApriImpiantiAsync()
    {
        Evidenzia(nameof(ImpiantiAttivo));
        var impianti = new ImpiantiViewModel(this);
        Contenuto = impianti;
        await impianti.CaricaAsync();
    }

    public async Task ApriImpiantoAsync(Guid impiantoId)
    {
        Evidenzia(nameof(ImpiantiAttivo));
        var scheda = new SchedaImpiantoViewModel(this, impiantoId);
        Contenuto = scheda;
        await scheda.CaricaAsync();
    }

    [RelayCommand]
    public async Task ApriScadenzeAsync()
    {
        Evidenzia(nameof(ScadenzeAttivo));
        var scadenze = new ScadenzeViewModel(this);
        Contenuto = scadenze;
        await scadenze.CaricaAsync();
    }

    [RelayCommand]
    public Task ApriInterventiAsync() => ApriCalendarioAsync(null);

    /// <summary>Calendario della settimana che contiene il giorno indicato; senza giorno, oggi.</summary>
    public async Task ApriCalendarioAsync(DateOnly? giorno)
    {
        Evidenzia(nameof(InterventiAttivo));
        var calendario = new CalendarioViewModel(this, giorno ?? FormatoInterventi.Oggi(Orologio));
        Contenuto = calendario;
        await calendario.CaricaAsync();
    }

    /// <summary>Scheda di un intervento; indietro dice dove tornare (di norma il calendario).</summary>
    public async Task ApriInterventoAsync(Guid interventoId, Func<Task>? indietro = null)
    {
        Evidenzia(nameof(InterventiAttivo));
        var scheda = new SchedaInterventoViewModel(this, interventoId, indietro);
        Contenuto = scheda;
        await scheda.CaricaAsync();
    }

    /// <summary>Tecnici da proporre nei dialoghi; se il server non risponde, l'elenco è vuoto e l'intervento resta da assegnare.</summary>
    public async Task<IReadOnlyList<TecnicoAssegnabile>> TecniciPerDialogoAsync() =>
        (await Api.TecniciAsync()).Valore ?? [];

    /// <summary>Tipi e combustibili cambiano solo con una migrazione: basta leggerli una volta per sessione.</summary>
    public async Task<Risposta<VociImpianti>> VociImpiantiAsync()
    {
        if (_vociImpianti is { } voci)
        {
            return new Risposta<VociImpianti>(System.Net.HttpStatusCode.OK, voci, null);
        }

        var risposta = await Api.VociImpiantiAsync();
        _vociImpianti = risposta.Valore;
        return risposta;
    }

    public bool TemaSistema => tema.Corrente == CodiciTema.Sistema;

    public bool TemaChiaro => tema.Corrente == CodiciTema.Chiaro;

    public bool TemaScuro => tema.Corrente == CodiciTema.Scuro;

    [RelayCommand]
    private void ScegliTema(string codice)
    {
        tema.Imposta(codice);
        OnPropertyChanged(nameof(TemaSistema));
        OnPropertyChanged(nameof(TemaChiaro));
        OnPropertyChanged(nameof(TemaScuro));
    }

    public void MostraDialogo(ViewModelBase dialogo) => Dialogo = dialogo;

    public void ChiudiDialogo() => Dialogo = null;

    [RelayCommand]
    private async Task EsciAsync()
    {
        await Api.EsciAsync();
        navigazione.VaiAdAccesso();
    }
}
