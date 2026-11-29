using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Servizi;

namespace Gestionale.Desktop.ViewModels;

/// <summary>Un'operazione del registro F-Gas: tipo e data, dettagli, stato della comunicazione alla Banca dati.</summary>
public sealed record RigaOperazioneFgas(
    OperazioneFgas Dati, string Titolo, string Dettaglio, string Comunicazione, bool Annullata, bool TermineSuperato, bool PuoAnnullare)
{
    public bool Attiva => !Annullata;
}

/// <summary>Apparecchiatura F-Gas di un generatore con il suo registro, dal più recente.</summary>
public sealed record RigaApparecchiaturaFgas(
    ApparecchiaturaFgas Dati, string Titolo, string Dettaglio, string Controllo, IReadOnlyList<RigaOperazioneFgas> Operazioni, bool PuoEliminare)
{
    public bool GasDaVerificare => Dati.GasDaVerificare;

    public bool SenzaOperazioni => Operazioni.Count == 0;
}

/// <summary>Formati e righe del registro F-Gas (Reg. UE 2024/573, DPR 146/2018).</summary>
public static class FormatoFgas
{
    private static readonly CultureInfo s_italiano = CultureInfo.GetCultureInfo("it-IT");

    public static IReadOnlyList<string> TipiOperazione { get; } =
        ["controllo_perdite", "manutenzione", "riparazione", "installazione", "recupero", "smantellamento"];

    public static string Tipo(string tipo) => Testi.ResourceManager.GetString("OperazioneFgas_" + tipo, Testi.Culture) ?? tipo;

    public static string Chili(decimal kg) => string.Format(s_italiano, Testi.QuantitaKg, kg.ToString("0.###", s_italiano));

    public static string Co2e(decimal tonnellate) => string.Format(s_italiano, Testi.Co2eTonnellate, tonnellate.ToString("0.##", s_italiano));

    public static string Gwp(decimal gwp) => string.Format(s_italiano, Testi.GwpValore, gwp.ToString("0.###", s_italiano));

    public static string Gas(GasFluorurato gas) =>
        $"{gas.Codice} · {Gwp(gas.Gwp)}{(gas.DaVerificare ? " · " + Testi.DaVerificare : "")}";

    public static string Controllo(int? frequenzaMesi) =>
        frequenzaMesi is { } mesi ? string.Format(s_italiano, Testi.ControlloPerditeOgni, mesi) : Testi.NonSoggettaControlloPerdite;

    /// <summary>Comunicata, da comunicare entro il termine dei 30 giorni, oppure termine superato.</summary>
    public static (string Testo, bool Superato) Comunicazione(DateOnly termine, DateOnly? comunicatoIl, DateOnly oggi) =>
        comunicatoIl is { } data
            ? (string.Format(s_italiano, Testi.ComunicataIl, FormatoImpianti.Data(data)), false)
            : termine < oggi
                ? (string.Format(s_italiano, Testi.TermineComunicazioneSuperato, FormatoImpianti.Data(termine)), true)
                : (string.Format(s_italiano, Testi.DaComunicareEntro, FormatoImpianti.Data(termine)), false);

    public static RigaOperazioneFgas Riga(OperazioneFgas o, DateOnly oggi, bool gestisce)
    {
        ArgumentNullException.ThrowIfNull(o);

        var annullata = o.AnnullatoIl is not null;
        var dettaglio = string.Join(" · ", new[]
        {
            o.PerditaRilevata switch { true => Testi.PerditaRilevata, false => Testi.NessunaPerdita, null => null },
            o.GasAggiuntoKg > 0 ? string.Format(s_italiano, Testi.GasAggiuntoValore, Chili(o.GasAggiuntoKg)) : null,
            o.GasRecuperatoKg > 0 ? string.Format(s_italiano, Testi.GasRecuperatoValore, Chili(o.GasRecuperatoKg)) : null,
            o.GasRiciclato ? string.Format(s_italiano, Testi.GasRiciclatoValore, o.ImpiantoRiciclaggio) : null,
            string.Format(s_italiano, Testi.TecnicoCertificato, o.Tecnico, o.CertificatoTecnico),
        }.Where(v => v is not null));
        var (comunicazione, superato) = annullata
            ? (string.Format(s_italiano, Testi.OperazioneAnnullata, o.MotivoAnnullamento), false)
            : Comunicazione(o.TermineComunicazione, o.ComunicatoIl, oggi);
        return new RigaOperazioneFgas(
            o, $"{Tipo(o.Tipo)} · {FormatoImpianti.Data(o.EseguitoIl)}", dettaglio, comunicazione, annullata, superato,
            gestisce && !annullata && o.ComunicatoIl is null);
    }

    /// <summary>Righe delle apparecchiature; un'apparecchiatura con operazioni nel registro non si toglie.</summary>
    public static IEnumerable<RigaApparecchiaturaFgas> Righe(IEnumerable<ApparecchiaturaFgas> apparecchiature, DateOnly oggi, bool gestisce)
    {
        ArgumentNullException.ThrowIfNull(apparecchiature);

        foreach (var a in apparecchiature)
        {
            var dettaglio = string.Join(" · ", new[]
            {
                Chili(a.CaricaKg),
                Co2e(a.Co2eTonnellate),
                Gwp(a.Gwp),
                a.ErmeticaEtichettata ? Testi.ErmeticaEtichettata : null,
                a.SistemaRilevamento ? Testi.ConSistemaRilevamento : null,
                a.CodiceUnivoco is null ? null : string.Format(s_italiano, Testi.CodiceUnivocoValore, a.CodiceUnivoco),
            }.Where(v => v is not null));
            var operazioni = a.Operazioni.OrderByDescending(o => o.EseguitoIl).Select(o => Riga(o, oggi, gestisce)).ToList();
            yield return new RigaApparecchiaturaFgas(
                a, $"{a.Generatore} · {a.Gas}", dettaglio, Controllo(a.FrequenzaMesi), operazioni, gestisce && a.Operazioni.Count == 0);
        }
    }

    /// <summary>Annullamento con motivo: vale per le operazioni non ancora comunicate.</summary>
    public static void ChiediAnnullamento(ShellViewModel shell, RigaOperazioneFgas riga, Action annullata)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(riga);

        shell.MostraDialogo(new MotivoViewModel(
            shell,
            Testi.TitoloAnnullaOperazioneFgas,
            string.Format(CultureInfo.CurrentCulture, Testi.SpiegazioneAnnullaOperazioneFgas, riga.Titolo),
            Testi.AnnullaOperazione,
            async motivo =>
            {
                var risposta = await shell.Api.AnnullaOperazioneFgasAsync(riga.Dati.InterventoFgasId, riga.Dati.Versione, motivo);
                return risposta.Riuscita ? null : risposta.Messaggio;
            },
            annullata));
    }
}

public sealed record OpzioneGas(Guid Id, string Nome)
{
    public override string ToString() => Nome;
}

/// <summary>
/// Gas e carica di un generatore. Soglie, frequenza del controllo ed esenzioni le
/// calcola il server dai dati del regolamento: qui si raccolgono solo i fatti.
/// </summary>
public partial class EditorApparecchiaturaViewModel : DialogoViewModel
{
    private readonly Guid _impiantoId;
    private readonly ApparecchiaturaFgas? _esistente;
    private readonly Action _salvato;

    public EditorApparecchiaturaViewModel(
        ShellViewModel shell, Guid impiantoId, IReadOnlyList<OpzioneGeneratore> generatori, IReadOnlyList<GasFluorurato> gas,
        ApparecchiaturaFgas? esistente, Action salvato) : base(shell)
    {
        ArgumentNullException.ThrowIfNull(generatori);
        ArgumentNullException.ThrowIfNull(gas);

        _impiantoId = impiantoId;
        _esistente = esistente;
        _salvato = salvato;
        Generatori = esistente is null ? generatori : [new OpzioneGeneratore(esistente.GeneratoreId, esistente.Generatore)];
        Generatore = Generatori.FirstOrDefault();
        Gas = [.. gas.Select(g => new OpzioneGas(g.GasId, FormatoFgas.Gas(g)))];
        GasScelto = Gas.FirstOrDefault(g => g.Id == esistente?.GasId);
        CaricaKg = esistente is null ? "" : FormatoInterventi.Quantita(esistente.CaricaKg);
        CaricaInstallazioneKg = esistente?.CaricaInstallazioneKg is { } installazione ? FormatoInterventi.Quantita(installazione) : "";
        ErmeticaEtichettata = esistente?.ErmeticaEtichettata ?? false;
        EdificioResidenziale = esistente?.EdificioResidenziale ?? false;
        SistemaRilevamento = esistente?.SistemaRilevamento ?? false;
        CodiceUnivoco = esistente?.CodiceUnivoco ?? "";
        FatturaNumero = esistente?.FatturaNumero ?? "";
        FatturaData = FormatoImpianti.PerSelettore(esistente?.FatturaData);
    }

    public string Titolo => _esistente is null ? Testi.TitoloNuovaApparecchiatura : Testi.TitoloModificaApparecchiatura;

    public bool Nuova => _esistente is null;

    public IReadOnlyList<OpzioneGeneratore> Generatori { get; }

    public IReadOnlyList<OpzioneGas> Gas { get; }

    [ObservableProperty]
    public partial OpzioneGeneratore? Generatore { get; set; }

    [ObservableProperty]
    public partial OpzioneGas? GasScelto { get; set; }

    [ObservableProperty]
    public partial string CaricaKg { get; set; }

    [ObservableProperty]
    public partial string CaricaInstallazioneKg { get; set; }

    [ObservableProperty]
    public partial bool ErmeticaEtichettata { get; set; }

    [ObservableProperty]
    public partial bool EdificioResidenziale { get; set; }

    [ObservableProperty]
    public partial bool SistemaRilevamento { get; set; }

    [ObservableProperty]
    public partial string CodiceUnivoco { get; set; }

    [ObservableProperty]
    public partial string FatturaNumero { get; set; }

    [ObservableProperty]
    public partial DateTime? FatturaData { get; set; }

    protected override async Task<string?> EseguiAsync()
    {
        if (Generatore is not { } generatore)
        {
            return Testi.ScegliGeneratoreFgas;
        }

        if (!FormatoImpianti.ProvaDecimale(CaricaKg, out var carica) || !FormatoImpianti.ProvaDecimale(CaricaInstallazioneKg, out var installazione))
        {
            return Testi.QuantitaNonNumerica;
        }

        var dati = new DatiApparecchiatura(
            GasScelto?.Id, carica, installazione, ErmeticaEtichettata, EdificioResidenziale, SistemaRilevamento,
            Vuoto(CodiceUnivoco), Vuoto(FatturaNumero), FormatoImpianti.DaSelettore(FatturaData), _esistente?.Versione);
        var risposta = await Shell.Api.SalvaApparecchiaturaFgasAsync(_impiantoId, generatore.Id, dati);
        return risposta.Riuscita ? null : risposta.Messaggio;
    }

    protected override void DopoIlSalvataggio() => _salvato();
}

public sealed record OpzioneApparecchiatura(Guid Id, Guid GeneratoreId, string Nome)
{
    public override string ToString() => Nome;
}

/// <summary>
/// Un'operazione del registro F-Gas su un'apparecchiatura dell'impianto, legata
/// all'intervento. Il Tecnico registra a proprio nome; l'ufficio sceglie il tecnico,
/// che deve avere un certificato in corso alla data dell'operazione.
/// </summary>
public partial class OperazioneFgasViewModel : DialogoViewModel
{
    private readonly Intervento _intervento;
    private readonly Action _salvato;

    public OperazioneFgasViewModel(
        ShellViewModel shell, Intervento intervento, IReadOnlyList<ApparecchiaturaFgas> apparecchiature, IReadOnlyList<TecnicoAssegnabile> tecnici,
        Action salvato) : base(shell)
    {
        ArgumentNullException.ThrowIfNull(intervento);
        ArgumentNullException.ThrowIfNull(apparecchiature);
        ArgumentNullException.ThrowIfNull(tecnici);

        _intervento = intervento;
        _salvato = salvato;
        Apparecchiature = [.. apparecchiature.Select(a => new OpzioneApparecchiatura(a.ApparecchiaturaFgasId, a.GeneratoreId, $"{a.Generatore} · {a.Gas} · {FormatoFgas.Chili(a.CaricaKg)}"))];
        Apparecchiatura = Apparecchiature.FirstOrDefault(a => a.GeneratoreId == intervento.GeneratoreId) ?? Apparecchiature.FirstOrDefault();
        Tipi = [.. FormatoFgas.TipiOperazione.Select(t => new Opzione(t, FormatoFgas.Tipo(t)))];
        Tipo = Tipi.First(t => t.Codice == TipoProposto(intervento.Tipo));
        Tecnici = [.. tecnici.Select(t => new OpzioneTecnico(t.UtenteId, t.Nome))];
        Tecnico = Tecnici.FirstOrDefault(t => t.Id == intervento.TecnicoUtenteId);

        // La data dell'intervento, se è già passata; il server non accetta date future.
        var oggi = FormatoInterventi.Oggi(shell.Orologio);
        var giorno = intervento.Inizio is { } inizio ? DateOnly.FromDateTime(FormatoInterventi.Locale(inizio)) : oggi;
        EseguitoIl = FormatoImpianti.PerSelettore(giorno > oggi ? oggi : giorno);
    }

    public string Sottotitolo => string.Format(
        CultureInfo.CurrentCulture, Testi.TitoloIntervento, FormatoInterventi.Tipo(_intervento.Tipo), FormatoInterventi.Numero(_intervento.Numero, _intervento.Anno))
        + $" · {_intervento.Cliente}";

    public IReadOnlyList<OpzioneApparecchiatura> Apparecchiature { get; }

    public IReadOnlyList<Opzione> Tipi { get; }

    public IReadOnlyList<OpzioneTecnico> Tecnici { get; }

    /// <summary>Solo l'ufficio sceglie il tecnico; il Tecnico registra a proprio nome.</summary>
    public bool SceglieTecnico => Shell.GestisceFgas;

    [ObservableProperty]
    public partial OpzioneApparecchiatura? Apparecchiatura { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChiedeEsito), nameof(ChiedeMisure))]
    public partial Opzione Tipo { get; set; }

    public bool ChiedeEsito => Tipo.Codice == "controllo_perdite";

    public bool ChiedeMisure => Tipo.Codice == "smantellamento";

    [ObservableProperty]
    public partial DateTime? EseguitoIl { get; set; }

    [ObservableProperty]
    public partial bool EsitoNessunaPerdita { get; set; }

    [ObservableProperty]
    public partial bool EsitoPerdita { get; set; }

    [ObservableProperty]
    public partial string GasAggiuntoKg { get; set; } = "";

    [ObservableProperty]
    public partial string GasRecuperatoKg { get; set; } = "";

    [ObservableProperty]
    public partial bool GasRiciclato { get; set; }

    [ObservableProperty]
    public partial string ImpiantoRiciclaggio { get; set; } = "";

    [ObservableProperty]
    public partial string CertificatoRiciclaggio { get; set; } = "";

    [ObservableProperty]
    public partial string MisureSmaltimento { get; set; } = "";

    [ObservableProperty]
    public partial OpzioneTecnico? Tecnico { get; set; }

    [ObservableProperty]
    public partial string Note { get; set; } = "";

    protected override async Task<string?> EseguiAsync()
    {
        if (Apparecchiatura is not { } apparecchiatura)
        {
            return Testi.ScegliApparecchiatura;
        }

        if (!FormatoImpianti.ProvaDecimale(GasAggiuntoKg, out var aggiunto) || !FormatoImpianti.ProvaDecimale(GasRecuperatoKg, out var recuperato))
        {
            return Testi.QuantitaNonNumerica;
        }

        bool? perdita = !ChiedeEsito ? null : EsitoPerdita ? true : EsitoNessunaPerdita ? false : null;
        var dati = new DatiOperazioneFgas(
            apparecchiatura.Id, _intervento.InterventoId, Tipo.Codice, FormatoImpianti.DaSelettore(EseguitoIl), perdita, aggiunto, recuperato,
            GasRiciclato, GasRiciclato ? Vuoto(ImpiantoRiciclaggio) : null, GasRiciclato ? Vuoto(CertificatoRiciclaggio) : null,
            ChiedeMisure ? Vuoto(MisureSmaltimento) : null, SceglieTecnico ? Tecnico?.Id : null, Vuoto(Note));
        var risposta = await Shell.Api.RegistraOperazioneFgasAsync(dati);
        return risposta.Riuscita ? null : risposta.Messaggio;
    }

    protected override void DopoIlSalvataggio() => _salvato();

    // Il tipo più probabile per il tipo di intervento; chi registra può cambiarlo.
    private static string TipoProposto(string tipoIntervento) => tipoIntervento switch
    {
        "installazione" => "installazione",
        "riparazione" => "riparazione",
        _ => "controllo_perdite",
    };
}

/// <summary>Chi ha inserito l'operazione sul portale della Banca dati la segna, con la data; da allora non si modifica.</summary>
public partial class SegnaComunicataViewModel : DialogoViewModel
{
    private readonly ComunicazioneFgas _comunicazione;
    private readonly Action _salvato;

    public SegnaComunicataViewModel(ShellViewModel shell, ComunicazioneFgas comunicazione, string descrizione, Action salvato) : base(shell)
    {
        ArgumentNullException.ThrowIfNull(comunicazione);

        _comunicazione = comunicazione;
        _salvato = salvato;
        Descrizione = descrizione;
        ComunicatoIl = FormatoImpianti.PerSelettore(FormatoInterventi.Oggi(shell.Orologio));
    }

    public string Descrizione { get; }

    [ObservableProperty]
    public partial DateTime? ComunicatoIl { get; set; }

    protected override async Task<string?> EseguiAsync()
    {
        if (FormatoImpianti.DaSelettore(ComunicatoIl) is not { } data)
        {
            return Testi.ScegliDataComunicazione;
        }

        var risposta = await Shell.Api.SegnaComunicataFgasAsync(_comunicazione.InterventoFgasId, _comunicazione.Versione, data);
        return risposta.Riuscita ? null : risposta.Messaggio;
    }

    protected override void DopoIlSalvataggio() => _salvato();
}

/// <summary>Un'operazione da inserire nella Banca dati, con i dati dell'art. 16 del DPR 146/2018 da ricopiare.</summary>
public sealed record RigaComunicazioneFgas(
    ComunicazioneFgas Dati, string Titolo, string Luogo, string Stato, bool TermineSuperato, bool Comunicata, IReadOnlyList<CampoScheda> Campi);

/// <summary>
/// Comunicazioni assistite alla Banca dati FGAS: non c'è un'API pubblica, quindi il
/// programma prepara i dati e il termine dei 30 giorni, e chi li inserisce sul portale
/// segna l'operazione come comunicata.
/// </summary>
public partial class ComunicazioniFgasViewModel(ShellViewModel shell) : ViewModelBase
{
    public ObservableCollection<RigaComunicazioneFgas> Righe { get; } = [];

    public bool PuoSegnare => shell.GestisceFgas;

    [ObservableProperty]
    public partial bool AncheComunicate { get; set; }

    [ObservableProperty]
    public partial bool Caricato { get; set; }

    [ObservableProperty]
    public partial string Riepilogo { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaErrore))]
    public partial string? Errore { get; set; }

    public bool HaErrore => !string.IsNullOrEmpty(Errore);

    public bool SenzaRighe => Caricato && Righe.Count == 0;

    public string TestoVuoto => AncheComunicate ? Testi.NessunaOperazioneFgas : Testi.NessunaComunicazioneDaFare;

    partial void OnAncheComunicateChanged(bool value) => _ = CaricaAsync();

    public async Task CaricaAsync()
    {
        var risposta = await shell.Api.ComunicazioniFgasAsync(AncheComunicate);
        Errore = risposta.Valore is null ? risposta.Messaggio : null;
        var oggi = FormatoInterventi.Oggi(shell.Orologio);
        Righe.Clear();
        foreach (var c in (risposta.Valore ?? []).OrderBy(c => c.ComunicatoIl is not null).ThenBy(c => c.TermineComunicazione))
        {
            var (stato, superato) = FormatoFgas.Comunicazione(c.TermineComunicazione, c.ComunicatoIl, oggi);
            Righe.Add(new RigaComunicazioneFgas(
                c, $"{FormatoFgas.Tipo(c.Tipo)} · {FormatoImpianti.Data(c.EseguitoIl)}", $"{c.Operatore} · {c.Luogo}", stato, superato,
                c.ComunicatoIl is not null, Campi(c)));
        }

        var daFare = Righe.Count(r => !r.Comunicata);
        var superate = Righe.Count(r => r.TermineSuperato);
        Riepilogo = string.Format(CultureInfo.CurrentCulture, Testi.RiepilogoComunicazioniFgas, daFare, superate);
        Caricato = true;
        OnPropertyChanged(nameof(SenzaRighe));
        OnPropertyChanged(nameof(TestoVuoto));
    }

    [RelayCommand]
    private void SegnaComunicata(RigaComunicazioneFgas riga) =>
        shell.MostraDialogo(new SegnaComunicataViewModel(shell, riga.Dati, $"{riga.Titolo} · {riga.Luogo}", () => _ = CaricaAsync()));

    [RelayCommand]
    private Task ApriImpiantoAsync(RigaComunicazioneFgas riga) => shell.ApriImpiantoAsync(riga.Dati.ImpiantoId);

    public bool PuoAprireImpianto => shell.VedeImpianti;

    // I dati nell'ordine del portale: operatore, luogo, apparecchiatura, gas, chi ha eseguito.
    private static List<CampoScheda> Campi(ComunicazioneFgas c)
    {
        var campi = new List<CampoScheda>
        {
            new(Testi.Operatore, c.Operatore),
            new(Testi.CodiceFiscale, c.CodiceFiscale ?? Testi.NonIndicato),
            new(Testi.PartitaIva, c.PartitaIva ?? Testi.NonIndicato),
            new(Testi.Luogo, c.Luogo),
            new(Testi.Tipologia, c.Tipologia),
            new(Testi.CodiceUnivoco, c.CodiceUnivoco ?? Testi.NonIndicato),
            new(Testi.Matricola, c.Matricola ?? Testi.NonIndicato),
            new(Testi.InstallatoIl, FormatoImpianti.Data(c.InstallatoIl)),
            new(Testi.GasFluorurato, c.Gas),
            new(Testi.CaricaGas, FormatoFgas.Chili(c.CaricaKg)),
            new(Testi.GasAggiunto, FormatoFgas.Chili(c.GasAggiuntoKg)),
            new(Testi.GasRecuperato, FormatoFgas.Chili(c.GasRecuperatoKg)),
            new(Testi.Tecnico, c.Tecnico),
            new(Testi.CertificatoTecnico, c.CertificatoTecnico),
            new(Testi.CertificatoImpresa, c.CertificatoImpresa ?? Testi.NonIndicato),
        };
        if (c.FatturaNumero is { } fattura)
        {
            campi.Add(new(Testi.Fattura, c.FatturaData is { } data ? $"{fattura} · {FormatoImpianti.Data(data)}" : fattura));
        }

        if (c.ImpiantoRiciclaggio is { } riciclaggio)
        {
            campi.Add(new(Testi.ImpiantoRiciclaggio, c.CertificatoRiciclaggio is { } certificato ? $"{riciclaggio} · {certificato}" : riciclaggio));
        }

        if (c.MisureSmaltimento is { } misure)
        {
            campi.Add(new(Testi.MisureSmaltimento, misure));
        }

        if (c.Note is { } note)
        {
            campi.Add(new(Testi.Note, note));
        }

        return campi;
    }
}

/// <summary>Certificato F-Gas dell'impresa o di un tecnico; li gestisce chi modifica i dati aziendali.</summary>
public partial class EditorCertificazioneViewModel : DialogoViewModel
{
    private static readonly OpzioneTecnico s_impresa = new(null, Testi.CertificatoDellImpresa);

    private readonly Certificazione? _esistente;
    private readonly Action _salvato;

    public EditorCertificazioneViewModel(ShellViewModel shell, IReadOnlyList<TecnicoAssegnabile> tecnici, Certificazione? esistente, Action salvato) : base(shell)
    {
        ArgumentNullException.ThrowIfNull(tecnici);

        _esistente = esistente;
        _salvato = salvato;
        Titolari = [s_impresa, .. tecnici.Select(t => new OpzioneTecnico(t.UtenteId, t.Nome))];
        if (esistente?.UtenteId is { } utente && Titolari.All(t => t.Id != utente))
        {
            // Un utente che non è più tra i tecnici assegnabili resta mostrato con il suo nome.
            Titolari = [.. Titolari, new OpzioneTecnico(utente, esistente.Utente ?? Testi.NonIndicato)];
        }

        Titolare = Titolari.First(t => t.Id == esistente?.UtenteId);
        Numero = esistente?.Numero ?? "";
        Ente = esistente?.Ente ?? "";
        RilasciataIl = FormatoImpianti.PerSelettore(esistente?.RilasciataIl);
        ScadeIl = FormatoImpianti.PerSelettore(esistente?.ScadeIl);
    }

    public string Titolo => _esistente is null ? Testi.TitoloNuovoCertificato : Testi.TitoloModificaCertificato;

    public IReadOnlyList<OpzioneTecnico> Titolari { get; }

    [ObservableProperty]
    public partial OpzioneTecnico Titolare { get; set; }

    [ObservableProperty]
    public partial string Numero { get; set; }

    [ObservableProperty]
    public partial string Ente { get; set; }

    [ObservableProperty]
    public partial DateTime? RilasciataIl { get; set; }

    [ObservableProperty]
    public partial DateTime? ScadeIl { get; set; }

    protected override async Task<string?> EseguiAsync()
    {
        var dati = new DatiCertificazione(
            Titolare.Id, Numero.Trim(), Vuoto(Ente),
            FormatoImpianti.DaSelettore(RilasciataIl), FormatoImpianti.DaSelettore(ScadeIl), _esistente?.Versione);
        var risposta = await Shell.Api.SalvaCertificazioneAsync(_esistente?.CertificazioneId, dati);
        return risposta.Riuscita ? null : risposta.Messaggio;
    }

    protected override void DopoIlSalvataggio() => _salvato();
}

/// <summary>Un certificato nei dati aziendali, con la scadenza in evidenza.</summary>
public sealed record RigaCertificazione(Certificazione Dati, string Titolare, string Dettaglio, string Validita, bool Scaduto);
