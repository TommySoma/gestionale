using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Servizi;

namespace Gestionale.Desktop.ViewModels;

/// <summary>
/// Dati dell'impresa stampati sui documenti e codice ditta del catasto, che entra
/// in ogni riga del file di import SIERT. La regione si legge soltanto.
/// </summary>
public partial class DatiAziendaliViewModel(ShellViewModel shell) : ViewModelBase
{
    private int _versione;

    public bool PuoModificare => shell.GestisceAzienda;

    public bool SolaLettura => !PuoModificare;

    [ObservableProperty]
    public partial string RagioneSociale { get; set; } = "";

    [ObservableProperty]
    public partial string PartitaIva { get; set; } = "";

    [ObservableProperty]
    public partial string CodiceFiscale { get; set; } = "";

    [ObservableProperty]
    public partial string Indirizzo { get; set; } = "";

    [ObservableProperty]
    public partial string Cap { get; set; } = "";

    [ObservableProperty]
    public partial string Comune { get; set; } = "";

    [ObservableProperty]
    public partial string Provincia { get; set; } = "";

    [ObservableProperty]
    public partial string Regione { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SenzaCodiceDitta))]
    public partial string CodiceDitta { get; set; } = "";

    public bool SenzaCodiceDitta => string.IsNullOrWhiteSpace(CodiceDitta);

    // Iscrizioni dell'impresa stampate sulla dichiarazione di conformità (DM 37/08, allegato I).

    [ObservableProperty]
    public partial string SettoreAttivita { get; set; } = "";

    [ObservableProperty]
    public partial string Telefono { get; set; } = "";

    [ObservableProperty]
    public partial string RegistroImpreseCciaa { get; set; } = "";

    [ObservableProperty]
    public partial string RegistroImpreseNumero { get; set; } = "";

    [ObservableProperty]
    public partial string AlboArtigianiProvincia { get; set; } = "";

    [ObservableProperty]
    public partial string AlboArtigianiNumero { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaErrore))]
    public partial string? Errore { get; set; }

    public bool HaErrore => !string.IsNullOrEmpty(Errore);

    [ObservableProperty]
    public partial bool Salvati { get; set; }

    [ObservableProperty]
    public partial bool InCorso { get; set; }

    public async Task CaricaAsync()
    {
        var risposta = await shell.Api.AziendaAsync();
        if (risposta.Valore is not { } azienda)
        {
            Errore = risposta.Messaggio;
            return;
        }

        Mostra(azienda);
        await CaricaPostaAsync();
        await CaricaCertificatiAsync();
        await CaricaCertificatiRequisitiAsync();
    }

    // --- Certificati F-Gas (ADR 0008) ---------------------------------------

    public System.Collections.ObjectModel.ObservableCollection<RigaCertificazione> Certificati { get; } = [];

    public bool VedeCertificati => shell.VedeFgas;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SenzaCertificati))]
    public partial bool CertificatiCaricati { get; set; }

    public bool SenzaCertificati => CertificatiCaricati && Certificati.Count == 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaErroreCertificati))]
    public partial string? ErroreCertificati { get; set; }

    public bool HaErroreCertificati => !string.IsNullOrEmpty(ErroreCertificati);

    private async Task CaricaCertificatiAsync()
    {
        Certificati.Clear();
        if (!VedeCertificati)
        {
            return;
        }

        var risposta = await shell.Api.CertificazioniAsync();
        ErroreCertificati = risposta.Valore is null ? risposta.Messaggio : null;
        var oggi = FormatoInterventi.Oggi(shell.Orologio);
        // Prima quello dell'impresa, poi i tecnici in ordine di nome.
        foreach (var c in (risposta.Valore ?? []).OrderBy(c => c.UtenteId is not null).ThenBy(c => c.Utente, StringComparer.CurrentCulture))
        {
            var scaduto = c.ScadeIl is { } scade && scade < oggi;
            var validita = c.ScadeIl is { } data
                ? string.Format(CultureInfo.CurrentCulture, scaduto ? Testi.CertificatoScadutoIl : Testi.CertificatoValidoFinoAl, FormatoImpianti.Data(data))
                : Testi.CertificatoSenzaScadenza;
            var dettaglio = string.Join(" · ", new[]
            {
                string.Format(CultureInfo.CurrentCulture, Testi.NumeroCertificato, c.Numero),
                c.Ente,
                c.RilasciataIl is { } rilascio ? string.Format(CultureInfo.CurrentCulture, Testi.RilasciatoIlValore, FormatoImpianti.Data(rilascio)) : null,
            }.Where(v => v is not null));
            Certificati.Add(new RigaCertificazione(c, c.UtenteId is null ? Testi.CertificatoDellImpresa : c.Utente ?? Testi.NonIndicato, dettaglio, validita, scaduto));
        }

        CertificatiCaricati = true;
        OnPropertyChanged(nameof(SenzaCertificati));
    }

    [RelayCommand]
    private Task AggiungiCertificatoAsync() => ApriCertificatoAsync(null);

    [RelayCommand]
    private Task ModificaCertificatoAsync(RigaCertificazione riga) => ApriCertificatoAsync(riga.Dati);

    private async Task ApriCertificatoAsync(Certificazione? esistente)
    {
        var tecnici = await shell.TecniciPerDialogoAsync();
        shell.MostraDialogo(new EditorCertificazioneViewModel(shell, tecnici, esistente, () => _ = CaricaCertificatiAsync()));
    }

    [RelayCommand]
    private void EliminaCertificato(RigaCertificazione riga) =>
        shell.MostraDialogo(new ConfermaViewModel(
            shell,
            Testi.ConfermaEliminaCertificatoTitolo,
            string.Format(CultureInfo.CurrentCulture, Testi.ConfermaEliminaCertificato, riga.Dati.Numero, riga.Titolare),
            Testi.Elimina,
            async () =>
            {
                var risposta = await shell.Api.EliminaCertificazioneAsync(riga.Dati.CertificazioneId, riga.Dati.Versione);
                if (!risposta.Riuscita)
                {
                    return risposta.Messaggio;
                }

                await CaricaCertificatiAsync();
                return null;
            }));

    // --- Certificato dei requisiti tecnico-professionali (DM 37/08, art. 7) ---

    public System.Collections.ObjectModel.ObservableCollection<Documento> CertificatiRequisiti { get; } = [];

    public bool SenzaCertificatiRequisiti => CertificatiRequisiti.Count == 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaErroreRequisiti))]
    public partial string? ErroreRequisiti { get; set; }

    public bool HaErroreRequisiti => !string.IsNullOrEmpty(ErroreRequisiti);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaAvvisoRequisiti))]
    public partial string? AvvisoRequisiti { get; set; }

    public bool HaAvvisoRequisiti => !string.IsNullOrEmpty(AvvisoRequisiti);

    private async Task CaricaCertificatiRequisitiAsync()
    {
        CertificatiRequisiti.Clear();
        var risposta = await shell.Api.CertificatiRequisitiAsync();
        ErroreRequisiti = risposta.Valore is null ? risposta.Messaggio : null;
        foreach (var documento in risposta.Valore ?? [])
        {
            CertificatiRequisiti.Add(documento);
        }

        OnPropertyChanged(nameof(SenzaCertificatiRequisiti));
    }

    /// <summary>Il PDF del certificato: si carica una volta e si collega a ogni dichiarazione.</summary>
    public async Task CaricaCertificatoRequisitiAsync(byte[] dati, string nome)
    {
        ErroreRequisiti = null;
        AvvisoRequisiti = null;
        var risposta = await shell.Api.CaricaCertificatoAsync(new ModuloFile(dati, nome, null));
        await CaricaCertificatiRequisitiAsync();
        ErroreRequisiti = risposta.Riuscita ? null : risposta.Messaggio;
        AvvisoRequisiti = risposta.Riuscita ? Testi.CertificatoRequisitiCaricato : null;
    }

    public async Task<byte[]?> ContenutoCertificatoRequisitiAsync(Documento documento)
    {
        ArgumentNullException.ThrowIfNull(documento);

        var risposta = await shell.Api.ContenutoCertificatoAsync(documento.DocumentoId);
        ErroreRequisiti = risposta.Valore is null ? risposta.Messaggio : null;
        return risposta.Valore;
    }

    public void SegnalaFileTroppoGrande(string nome) =>
        ErroreRequisiti = string.Format(CultureInfo.CurrentCulture, Testi.DocumentoTroppoGrande, nome);

    // Un certificato collegato a una dichiarazione emessa non si elimina: il server lo dice.
    [RelayCommand]
    private void EliminaCertificatoRequisiti(Documento documento) =>
        shell.MostraDialogo(new ConfermaViewModel(
            shell,
            Testi.TitoloEliminaCertificatoRequisiti,
            string.Format(CultureInfo.CurrentCulture, Testi.ConfermaEliminaCertificatoRequisiti, documento.NomeOriginale),
            Testi.Elimina,
            async () =>
            {
                var risposta = await shell.Api.EliminaCertificatoAsync(documento.DocumentoId, documento.Versione);
                if (!risposta.Riuscita)
                {
                    return risposta.Messaggio;
                }

                await CaricaCertificatiRequisitiAsync();
                return null;
            }));

    [RelayCommand]
    private async Task SalvaAsync()
    {
        if (InCorso || !PuoModificare)
        {
            return;
        }

        Errore = null;
        Salvati = false;
        if (!FormatoCommerciale.ProvaIntero(CodiceDitta, out var codiceDitta))
        {
            Errore = Testi.CodiceDittaNumerico;
            return;
        }

        InCorso = true;
        try
        {
            var risposta = await shell.Api.AggiornaAziendaAsync(new DatiAzienda(
                RagioneSociale.Trim(), Vuoto(PartitaIva), Vuoto(CodiceFiscale), Vuoto(Indirizzo), Vuoto(Cap), Vuoto(Comune),
                Vuoto(Provincia), codiceDitta, _versione));
            if (risposta.Valore is not { } scritto)
            {
                Errore = risposta.Messaggio;
                return;
            }

            // Le iscrizioni hanno un permesso e una validazione loro, sulla stessa versione dell'impresa.
            var iscrizioni = await shell.Api.AggiornaIscrizioniAsync(new DatiIscrizioni(
                Vuoto(SettoreAttivita), Vuoto(Telefono), Vuoto(RegistroImpreseCciaa), Vuoto(RegistroImpreseNumero),
                Vuoto(AlboArtigianiProvincia), Vuoto(AlboArtigianiNumero), scritto.Versione));
            await CaricaAsync();
            Errore = iscrizioni.Riuscita ? Errore : iscrizioni.Messaggio;
            Salvati = Errore is null;
        }
        finally
        {
            InCorso = false;
        }
    }

    // --- Posta in uscita, per i promemoria email ---------------------------

    private int? _versionePosta;

    public IReadOnlyList<Opzione> Sicurezze { get; } =
    [
        new("starttls", Testi.SicurezzaStartTls),
        new("ssl", Testi.SicurezzaSsl),
        new("nessuna", Testi.SicurezzaNessuna),
    ];

    [ObservableProperty]
    public partial string HostPosta { get; set; } = "";

    [ObservableProperty]
    public partial string PortaPosta { get; set; } = "587";

    [ObservableProperty]
    public partial Opzione? SicurezzaPosta { get; set; }

    [ObservableProperty]
    public partial string UtentePosta { get; set; } = "";

    [ObservableProperty]
    public partial string PasswordPosta { get; set; } = "";

    [ObservableProperty]
    public partial string MittenteEmail { get; set; } = "";

    [ObservableProperty]
    public partial string MittenteNome { get; set; } = "";

    [ObservableProperty]
    public partial string SuggerimentoPassword { get; set; } = "";

    [ObservableProperty]
    public partial bool PostaConfigurata { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaErrorePosta))]
    public partial string? ErrorePosta { get; set; }

    public bool HaErrorePosta => !string.IsNullOrEmpty(ErrorePosta);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaAvvisoPosta))]
    public partial string? AvvisoPosta { get; set; }

    public bool HaAvvisoPosta => !string.IsNullOrEmpty(AvvisoPosta);

    private async Task CaricaPostaAsync()
    {
        var risposta = await shell.Api.ParametriPostaAsync();
        if (!risposta.Riuscita)
        {
            ErrorePosta = risposta.Messaggio;
            return;
        }

        var p = risposta.Valore;
        _versionePosta = p?.Versione;
        PostaConfigurata = p is not null;
        HostPosta = p?.Host ?? "";
        PortaPosta = (p?.Porta ?? 587).ToString(CultureInfo.InvariantCulture);
        SicurezzaPosta = Sicurezze.FirstOrDefault(s => s.Codice == p?.Sicurezza) ?? Sicurezze[0];
        UtentePosta = p?.Utente ?? "";
        PasswordPosta = "";
        SuggerimentoPassword = p?.ConPassword == true ? Testi.PasswordSalvata : Testi.PasswordNonSalvata;
        MittenteEmail = p?.MittenteEmail ?? "";
        MittenteNome = p?.MittenteNome ?? "";
    }

    [RelayCommand]
    private async Task SalvaPostaAsync()
    {
        ErrorePosta = null;
        AvvisoPosta = null;
        if (!int.TryParse(PortaPosta.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var porta))
        {
            ErrorePosta = Testi.PortaNonNumerica;
            return;
        }

        var risposta = await shell.Api.SalvaPostaAsync(new DatiPosta(
            HostPosta.Trim(), porta, SicurezzaPosta?.Codice ?? "starttls", Vuoto(UtentePosta), string.IsNullOrEmpty(PasswordPosta) ? null : PasswordPosta,
            MittenteEmail.Trim(), Vuoto(MittenteNome), _versionePosta));
        if (!risposta.Riuscita)
        {
            ErrorePosta = risposta.Messaggio;
            return;
        }

        await CaricaPostaAsync();
        AvvisoPosta = Testi.PostaSalvata;
    }

    /// <summary>Un'email di prova all'utente collegato, con i parametri salvati.</summary>
    [RelayCommand]
    private async Task ProvaPostaAsync()
    {
        ErrorePosta = null;
        AvvisoPosta = null;
        var risposta = await shell.Api.ProvaPostaAsync();
        if (risposta.Riuscita)
        {
            AvvisoPosta = string.Format(CultureInfo.CurrentCulture, Testi.ProvaPostaInviata, shell.Profilo.Email);
        }
        else
        {
            ErrorePosta = risposta.Messaggio;
        }
    }

    private void Mostra(Azienda azienda)
    {
        _versione = azienda.Versione;
        RagioneSociale = azienda.RagioneSociale;
        PartitaIva = azienda.PartitaIva ?? "";
        CodiceFiscale = azienda.CodiceFiscale ?? "";
        Indirizzo = azienda.Indirizzo ?? "";
        Cap = azienda.Cap ?? "";
        Comune = azienda.Comune ?? "";
        Provincia = azienda.Provincia ?? "";
        Regione = CultureInfo.GetCultureInfo("it-IT").TextInfo.ToTitleCase(azienda.Regione);
        CodiceDitta = azienda.CodiceDittaSiert?.ToString(CultureInfo.InvariantCulture) ?? "";
        SettoreAttivita = azienda.SettoreAttivita ?? "";
        Telefono = azienda.Telefono ?? "";
        RegistroImpreseCciaa = azienda.RegistroImpreseCciaa ?? "";
        RegistroImpreseNumero = azienda.RegistroImpreseNumero ?? "";
        AlboArtigianiProvincia = azienda.AlboArtigianiProvincia ?? "";
        AlboArtigianiNumero = azienda.AlboArtigianiNumero ?? "";
    }

    private static string? Vuoto(string testo) => string.IsNullOrWhiteSpace(testo) ? null : testo.Trim();
}
