using System.Globalization;
using Gestionale.Application.Anagrafica;
using Gestionale.Application.Autenticazione;
using Gestionale.Application.Commerciale;
using Gestionale.Application.Dichiarazioni;
using Gestionale.Application.Documenti;
using Gestionale.Application.Fgas;
using Gestionale.Application.Impianti;
using Gestionale.Application.Interventi;
using Gestionale.Application.Promemoria;
using Gestionale.Application.Rapporti;
using Gestionale.Application.Scadenze;
using Gestionale.Domain.Anagrafica;
using Gestionale.Domain.Commerciale;
using Gestionale.Domain.Dichiarazioni;
using Gestionale.Domain.Fgas;
using Gestionale.Domain.Impianti;
using Gestionale.Domain.Interventi;
using Gestionale.Domain.Promemoria;
using Gestionale.Domain.Rapporti;
using Gestionale.Domain.Scadenze;
using Gestionale.Domain.Sicurezza;
using Gestionale.Infrastructure.Accessi;
using Gestionale.Infrastructure.Anagrafica;
using Gestionale.Infrastructure.Commerciale;
using Gestionale.Infrastructure.Database;
using Gestionale.Infrastructure.Dichiarazioni;
using Gestionale.Infrastructure.Documenti;
using Gestionale.Infrastructure.Fgas;
using Gestionale.Infrastructure.Impianti;
using Gestionale.Infrastructure.Interventi;
using Gestionale.Infrastructure.Promemoria;
using Gestionale.Infrastructure.Rapporti;
using Gestionale.Infrastructure.Scadenze;
using Gestionale.Infrastructure.Sicurezza;
using Npgsql;
using OtpNet;

namespace Gestionale.Demo;

public enum EsitoCaricamento
{
    Caricato,
    GiaInizializzato,
}

/// <summary>
/// Carica l'azienda fittizia della demo (ADR 0011) passando dai servizi dell'applicazione:
/// valgono le stesse validazioni, la numerazione, i trigger e l'audit dell'uso normale.
/// Le date partono dal giorno del caricamento, così la pagina Oggi ha sempre qualcosa da mostrare.
/// </summary>
public static class CaricatoreDemo
{
    private static readonly TimeZoneInfo s_fuso = TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome");

    public static async Task<EsitoCaricamento> CaricaAsync(
        string stringaConnessione, byte[] chiaveMfa, TimeProvider orologio, TextWriter log, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(log);

        await using var sorgente = NpgsqlDataSource.Create(stringaConnessione);
        var caricamento = new Caricamento(new Database(sorgente), chiaveMfa, orologio, log, ct);
        return await caricamento.EseguiAsync();
    }

    private sealed class Caricamento
    {
        private readonly RepositoryAccessi _accessi;
        private readonly ServizioClienti _clienti;
        private readonly ServizioImpianti _impianti;
        private readonly ServizioInterventi _interventi;
        private readonly ServizioScadenze _scadenze;
        private readonly ServizioListino _listino;
        private readonly ServizioPreventivi _preventivi;
        private readonly ServizioBollini _bollini;
        private readonly ServizioFgas _fgas;
        private readonly ServizioDichiarazioni _dichiarazioni;
        private readonly ServizioPromemoria _promemoria;
        private readonly ICifratoreSegreti _cifratore;
        private readonly HasherArgon2id _hasher = new(new ParametriArgon2());
        private readonly ElencoPasswordNote _passwordNote = new();
        private readonly TimeProvider _orologio;
        private readonly TextWriter _log;
        private readonly CancellationToken _ct;
        private readonly DateOnly _oggi;

        private Contesto _ufficio = null!;
        private VociImpianti _voci = null!;
        private readonly Dictionary<string, Guid> _utenti = new(StringComparer.Ordinal);
        private readonly List<ImpiantoDemo> _elencoImpianti = [];
        private readonly Dictionary<string, Guid> _vociListino = new(StringComparer.Ordinal);
        private readonly HashSet<(Guid Tecnico, DateOnly Giorno, int Ora)> _occupati = [];

        public Caricamento(Database db, byte[] chiaveMfa, TimeProvider orologio, TextWriter log, CancellationToken ct)
        {
            _accessi = new RepositoryAccessi(db);
            var impianti = new RepositoryImpianti(db);
            _clienti = new ServizioClienti(new RepositoryClienti(db));
            _impianti = new ServizioImpianti(impianti);
            _interventi = new ServizioInterventi(new RepositoryInterventi(db), new GeneratoreRapportino());
            _scadenze = new ServizioScadenze(new RepositoryScadenze(db), orologio);
            _listino = new ServizioListino(new RepositoryListino(db));
            _preventivi = new ServizioPreventivi(new RepositoryPreventivi(db), new GeneratorePreventivo());
            _bollini = new ServizioBollini(new RepositoryBollini(db), orologio);
            _fgas = new ServizioFgas(new RepositoryFgas(db), orologio);
            // Nessun documento caricato: l'archivio punta a una cartella temporanea che resta vuota.
            var documenti = new ServizioDocumenti(
                new RepositoryDocumenti(db), new ArchivioDocumentiSuDisco(Path.Combine(Path.GetTempPath(), "gestionale-demo")), impianti);
            _dichiarazioni = new ServizioDichiarazioni(new RepositoryDichiarazioni(db), documenti, new GeneratoreDichiarazione(), orologio);
            _cifratore = new CifratoreAesGcm(chiaveMfa);
            _promemoria = new ServizioPromemoria(
                new RepositoryPromemoria(db), new PostinoSmtp(), new ComponitorePromemoria(), _cifratore, orologio);
            _orologio = orologio;
            _log = log;
            _ct = ct;
            _oggi = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(orologio.GetUtcNow(), s_fuso).DateTime);
        }

        public async Task<EsitoCaricamento> EseguiAsync()
        {
            if (!await _accessi.InstallazioneDaInizializzareAsync(_ct))
            {
                return EsitoCaricamento.GiaInizializzato;
            }

            await AziendaEUtentiAsync();
            await CertificatiFgasAsync();
            await ClientiEImpiantiAsync();
            await ListinoAsync();
            await InterventiAsync();
            await ScadenzeAsync();
            await PreventiviAsync();
            await BolliniAsync();
            await DichiarazioneAsync();
            return EsitoCaricamento.Caricato;
        }

        // --- Azienda e utenti ---------------------------------------------------

        private async Task AziendaEUtentiAsync()
        {
            Scrivi("Azienda e utenti");

            var aziendaId = await _accessi.InizializzaAsync(
                new DatiInstallazione(
                    "Termoidraulica Valdarno Srl (demo)", PartitaIva("0482105051"), "toscana",
                    CredenzialiDemo.EmailTitolare, "Giulia", "Bianchi", HashPassword(CredenzialiDemo.EmailTitolare),
                    null, null, null, null),
                _ct);

            var accesso = await _accessi.DatiAccessoAsync(CredenzialiDemo.EmailTitolare, _ct)
                ?? throw new InvalidOperationException("Titolare non trovato dopo l'installazione.");
            var titolare = accesso.UtenteId;
            _ufficio = new Contesto(aziendaId, titolare);
            _utenti[CredenzialiDemo.EmailTitolare] = titolare;

            // Secondo fattore del Titolare già attivo, con il segreto pubblicato nel README.
            await _accessi.SalvaSegretoMfaAsync(aziendaId, titolare, _cifratore.Cifra(Base32Encoding.ToBytes(CredenzialiDemo.SegretoTotpTitolare)), _ct);
            await _accessi.AttivaMfaAsync(aziendaId, titolare, [], _ct);

            (string Email, string Nome, string Cognome, string Ruolo)[] utenti =
            [
                (CredenzialiDemo.EmailAmministrativo, "Sara", "Conti", "amministrativo"),
                (CredenzialiDemo.EmailResponsabileTecnico, "Luca", "Ferri", "responsabile_tecnico"),
                (CredenzialiDemo.EmailTecnico, "Marco", "Neri", "tecnico"),
                (CredenzialiDemo.EmailSecondoTecnico, "Paolo", "Galli", "tecnico"),
                (CredenzialiDemo.EmailSolaLettura, "Anna", "Ricci", "sola_lettura"),
            ];
            foreach (var (email, nome, cognome, ruolo) in utenti)
            {
                _utenti[email] = await _accessi.CreaUtenteAsync(
                    aziendaId, titolare, new NuovoUtente(email, nome, cognome, [ruolo]), HashPassword(email), _ct)
                    ?? throw new InvalidOperationException($"Utente {email} non creato.");
            }

            var azienda = await _clienti.AziendaAsync(_ufficio, _ct);
            var esito = Richiedi(await _clienti.AggiornaAziendaAsync(
                _ufficio, azienda.Versione,
                new DatiAzienda(
                    "Termoidraulica Valdarno Srl (demo)", PartitaIva("0482105051"), null,
                    "Via dell'Artigianato", "52025", "Montevarchi", "AR", 990001),
                _ct));
            Richiedi(await _clienti.AggiornaIscrizioniAsync(
                _ufficio, VersioneDi(esito),
                new DatiIscrizioni("Installazione e manutenzione di impianti termici", "055 000 0000", "Arezzo-Siena", "AR-000000", "Arezzo", "00000"),
                _ct));

            // Il finto server di posta della demo (Mailpit nel compose): i promemoria funzionano subito.
            var posta = await _promemoria.SalvaParametriAsync(
                _ufficio, null,
                new DatiPosta("posta", 1025, SicurezzePosta.Nessuna, null, null, CredenzialiDemo.EmailAmministrativo, "Termoidraulica Valdarno (demo)"),
                _ct);
            if (posta is not EsitoPromemoria.Salvato)
            {
                throw new InvalidOperationException($"Dati demo non caricati: parametri della posta non salvati ({posta}).");
            }
        }

        private string HashPassword(string email)
        {
            var errori = PoliticaPassword.Valida(CredenzialiDemo.Password, email, _passwordNote.Contiene);
            return errori.Count == 0
                ? _hasher.Calcola(CredenzialiDemo.Password)
                : throw new InvalidOperationException("La password demo non rispetta la politica delle password.");
        }

        private async Task CertificatiFgasAsync()
        {
            Scrivi("Certificati F-Gas");

            // Senza certificato un tecnico non può lavorare su apparecchiature F-Gas.
            var rilascio = _oggi.AddYears(-3);
            var numero = 1;
            foreach (var email in new[] { CredenzialiDemo.EmailResponsabileTecnico, CredenzialiDemo.EmailTecnico, CredenzialiDemo.EmailSecondoTecnico })
            {
                Richiedi(await _fgas.SalvaCertificazioneAsync(
                    _ufficio, null, null,
                    new DatiCertificato(_utenti[email], $"DEMO-P-{numero++:000}", "Organismo di certificazione (demo)", rilascio, rilascio.AddYears(10)),
                    _ct));
            }

            Richiedi(await _fgas.SalvaCertificazioneAsync(
                _ufficio, null, null,
                new DatiCertificato(null, "DEMO-I-001", "Organismo di certificazione (demo)", rilascio, rilascio.AddYears(10)),
                _ct));
        }

        // --- Clienti e impianti -------------------------------------------------

        private sealed record ImpiantoDemo(
            Guid ImpiantoId, Guid GeneratoreId, Guid ClienteId, Guid SedeId, string Genere, string Tecnico, Guid? ApparecchiaturaId);

        private async Task ClientiEImpiantiAsync()
        {
            Scrivi("Clienti e impianti");

            _voci = await _impianti.VociAsync(_ufficio, _ct);
            var gas = (await _fgas.GasAsync(_ufficio, _ct)).First(g => g.Codice == "R32").GasId;

            var clienti = new (DatiCliente Cliente, DatiSede Sede, string Telefono, string? Email, string Genere, decimal Potenza, string Tecnico, decimal? CaricaKg)[]
            {
                (Privato("Elena", "Rossi"), Sede("Via dei Mille", "12", "52025", "Montevarchi", "AR", "051025"),
                    "333 000 0001", "elena.rossi@esempio.example", "caldaia", 24m, CredenzialiDemo.EmailTecnico, null),
                (Privato("Carlo", "Bruni"), Sede("Via Garibaldi", "40", "52100", "Arezzo", "AR", "051002"),
                    "333 000 0002", "carlo.bruni@esempio.example", "pompa_di_calore", 9m, CredenzialiDemo.EmailSecondoTecnico, 1.8m),
                (Condominio("Condominio Le Querce"), Sede("Viale Michelangelo", "3", "52100", "Arezzo", "AR", "051002"),
                    "0575 000 003", "amministrazione.querce@esempio.example", "caldaia", 120m, CredenzialiDemo.EmailTecnico, null),
                (Azienda("Forno Il Chicco Snc (demo)", "0611405051"), Sede("Piazza Varchi", "7", "52025", "Montevarchi", "AR", "051025"),
                    "055 000 0004", "info@forno-demo.example", "climatizzatore", 14m, CredenzialiDemo.EmailSecondoTecnico, 8.5m),
                (Privato("Laura", "Moretti"), Sede("Via Roma", "88", "52027", "San Giovanni Valdarno", "AR", "051033"),
                    "333 000 0005", null, "caldaia", 28m, CredenzialiDemo.EmailTecnico, null),
                (Privato("Giorgio", "Fabbri"), Sede("Via del Puglia", "15", "50063", "Figline e Incisa Valdarno", "FI", "048052"),
                    "333 000 0006", "giorgio.fabbri@esempio.example", "climatizzatore", 3.5m, CredenzialiDemo.EmailSecondoTecnico, 0.9m),
                (Azienda("Studio Tecnico Lenzi (demo)", "0733105048"), Sede("Via dei Servi", "21", "50122", "Firenze", "FI", "048017"),
                    "055 000 0007", "studio.lenzi@esempio.example", "pompa_di_calore", 16m, CredenzialiDemo.EmailSecondoTecnico, 3.2m),
                (Condominio("Condominio Via Petrarca 8"), Sede("Via Petrarca", "8", "52025", "Montevarchi", "AR", "051025"),
                    "055 000 0008", "petrarca8@esempio.example", "caldaia", 80m, CredenzialiDemo.EmailTecnico, null),
            };

            var promemoria = (await _clienti.FinalitaAsync(_ufficio, _ct)).First(f => f.Codice == "promemoria_scadenze").Codice;
            var numero = 0;
            foreach (var (cliente, sede, telefono, email, genere, potenza, tecnico, carica) in clienti)
            {
                numero++;
                var clienteId = IdDi(Richiedi(await _clienti.CreaAsync(_ufficio, cliente, _ct)));
                var sedeId = IdDi(Richiedi(await _clienti.CreaSedeAsync(_ufficio, clienteId, sede, _ct)));
                Richiedi(await _clienti.CreaContattoAsync(
                    _ufficio, clienteId, new DatiContatto(telefono.StartsWith('3') ? "cellulare" : "telefono", telefono, null, true), _ct));
                if (email is not null)
                {
                    Richiedi(await _clienti.CreaContattoAsync(_ufficio, clienteId, new DatiContatto("email", email, null, true), _ct));
                    Richiedi(await _clienti.RegistraConsensoAsync(_ufficio, clienteId, new DatiConsenso(promemoria, true, "modulo_firmato", null), _ct));
                }

                var (tipoImpianto, tipoGeneratore, combustibile, sigla, marca) = genere switch
                {
                    "caldaia" => ("prova_riscaldamento", "prova_caldaia", "prova_gas_naturale", "GT01", "Termika (demo)"),
                    "pompa_di_calore" => ("prova_pompa_di_calore", "prova_pompa_di_calore", "prova_energia_elettrica", "GF01", "Aerotherm (demo)"),
                    _ => ("prova_climatizzazione", "prova_climatizzatore", "prova_energia_elettrica", "GF01", "Clima Nova (demo)"),
                };

                var impianto = Richiedi(await _impianti.CreaAsync(
                    _ufficio, AmbitoPermesso.Tutti,
                    new DatiImpianto(
                        sedeId, Voce(_voci.TipiImpianto, tipoImpianto), StatiImpianto.Attivo, 2014 + numero, potenza,
                        Voce(_voci.Combustibili, combustibile), null, clienteId, clienteId, null, null, ManutenzioneMesi: 12),
                    _ct));
                var impiantoId = ((EsitoImpianto.Riuscita)impianto).Id;

                var generatore = Richiedi(await _impianti.CreaGeneratoreAsync(
                    _ufficio, AmbitoPermesso.Tutti, impiantoId,
                    new DatiGeneratore(
                        Voce(_voci.TipiGeneratore, tipoGeneratore), marca, $"Modello {potenza.ToString(CultureInfo.InvariantCulture)} kW",
                        $"DEMO{numero:000000}", potenza, Voce(_voci.Combustibili, combustibile),
                        new DateOnly(2014 + numero, 3, 15), null, null, sigla),
                    _ct));
                var generatoreId = ((EsitoImpianto.Riuscita)generatore).Id;

                Guid? apparecchiaturaId = null;
                if (carica is { } kg)
                {
                    apparecchiaturaId = IdDi(Richiedi(await _fgas.SalvaApparecchiaturaAsync(
                        _ufficio, AmbitoPermesso.Tutti, impiantoId, generatoreId, null,
                        new DatiApparecchiatura(gas, kg, kg, false, cliente.Tipo != TipiCliente.Azienda, false, null, null, null),
                        _ct)));
                }

                _elencoImpianti.Add(new ImpiantoDemo(impiantoId, generatoreId, clienteId, sedeId, genere, tecnico, apparecchiaturaId));
            }
        }

        // --- Listino ----------------------------------------------------------------

        private async Task ListinoAsync()
        {
            Scrivi("Listino");

            (string Codice, string Descrizione, string Tipo, string Unita, decimal Prezzo)[] voci =
            [
                ("MAN-ORA", "Manodopera tecnico", TipiRiga.Manodopera, TipiRiga.UnitaOre, 45m),
                ("MAN-CAL", "Manutenzione ordinaria caldaia", TipiRiga.Materiale, "pz", 90m),
                ("MAN-CLIMA", "Pulizia e sanificazione climatizzatore", TipiRiga.Materiale, "pz", 70m),
                ("ANA-FUMI", "Analisi di combustione", TipiRiga.Materiale, "pz", 40m),
                ("KIT-GUARN", "Kit guarnizioni bruciatore", TipiRiga.Materiale, "pz", 28.5m),
                ("CAL-COND", "Caldaia a condensazione 25 kW", TipiRiga.Materiale, "pz", 1850m),
                ("CLI-SPLIT", "Climatizzatore monosplit 9000 BTU", TipiRiga.Materiale, "pz", 790m),
                ("GAS-R32", "Refrigerante R32", TipiRiga.Materiale, "kg", 55m),
            ];
            foreach (var (codice, descrizione, tipo, unita, prezzo) in voci)
            {
                var esito = Richiedi(await _listino.CreaAsync(
                    _ufficio, new DatiVoce(codice, descrizione, tipo, unita, 22m, true, null), new DatiPrezzo(prezzo, _oggi.AddMonths(-6)), _ct));
                _vociListino[codice] = ((EsitoCommerciale.Riuscita)esito).Id;
            }
        }

        // --- Interventi -------------------------------------------------------------

        private async Task InterventiAsync()
        {
            Scrivi("Interventi");

            // Manutenzioni già fatte negli ultimi mesi: alcune con il controllo di efficienza,
            // che crea la bozza del rapporto; quelle sulle apparecchiature F-Gas con il controllo perdite.
            for (var i = 0; i < _elencoImpianti.Count; i++)
            {
                var impianto = _elencoImpianti[i];
                var giorno = Lavorativo(_oggi.AddDays(-20 - (i * 9)));
                var controllo = i % 2 == 0;
                var modello = impianto.Genere == "caldaia" ? ModelliRapporto.Tipo1 : ModelliRapporto.Tipo2;
                var righe = new List<DatiRiga>
                {
                    Riga(TipiRiga.Manodopera, "MAN-ORA", "Manodopera tecnico", TipiRiga.UnitaOre, 1.5m, 45m),
                    impianto.Genere == "caldaia"
                        ? Riga(TipiRiga.Materiale, "MAN-CAL", "Manutenzione ordinaria caldaia", "pz", 1m, 90m)
                        : Riga(TipiRiga.Materiale, "MAN-CLIMA", "Pulizia e sanificazione climatizzatore", "pz", 1m, 70m),
                };
                if (controllo && impianto.Genere == "caldaia")
                {
                    righe.Add(Riga(TipiRiga.Materiale, "ANA-FUMI", "Analisi di combustione", "pz", 1m, 40m));
                }

                var interventoId = await InterventoChiusoAsync(
                    impianto, "manutenzione", "Manutenzione ordinaria annuale", giorno, 9 + (i % 3 * 2),
                    new DatiChiusura("risolto", "Impianto funzionante, nessuna anomalia.", righe, controllo, controllo ? modello : null, null));

                if (impianto.ApparecchiaturaId is { } apparecchiatura)
                {
                    Richiedi(await _fgas.RegistraOperazioneAsync(
                        _ufficio, AmbitoPermesso.Tutti,
                        new DatiOperazione(
                            apparecchiatura, interventoId, TipiOperazioneFgas.ControlloPerdite, giorno, false, null, null,
                            false, null, null, null, _utenti[impianto.Tecnico], "Controllo con rilevatore elettronico: nessuna perdita."),
                        _ct));
                }
            }

            // Una riparazione chiusa ma da completare e una annullata.
            await InterventoChiusoAsync(
                _elencoImpianti[2], "riparazione", "Perdita d'acqua dal circolatore", Lavorativo(_oggi.AddDays(-6)), 14,
                new DatiChiusura(
                    "da_completare", "Circolatore da sostituire: ricambio ordinato.",
                    [Riga(TipiRiga.Manodopera, "MAN-ORA", "Manodopera tecnico", TipiRiga.UnitaOre, 1m, 45m)]));

            var annullato = await PianificaAsync(
                _elencoImpianti[5], "sopralluogo", "Sopralluogo per spostamento unità esterna", Lavorativo(_oggi.AddDays(-3)), 15);
            Richiedi(await _interventi.AnnullaAsync(
                _ufficio, AmbitoPermesso.Tutti, annullato.Id, annullato.Versione, "Il cliente ha rinviato i lavori.", _ct));

            // Oggi: due interventi per il primo tecnico (uno già avviato) e uno per il secondo.
            var avviato = await PianificaAsync(_elencoImpianti[0], "riparazione", "La caldaia va in blocco dopo l'accensione", _oggi, 9);
            Richiedi(await _interventi.AvviaAsync(Tecnico(_elencoImpianti[0]), AmbitoPermesso.Propri, avviato.Id, avviato.Versione, _ct));
            await PianificaAsync(_elencoImpianti[7], "manutenzione", "Manutenzione centrale termica", _oggi, 14);
            await PianificaAsync(_elencoImpianti[3], "riparazione", "Climatizzatore che non raffredda", _oggi, 10);

            // Prossime settimane, più due richieste ancora da pianificare.
            await PianificaAsync(_elencoImpianti[4], "manutenzione", "Manutenzione ordinaria annuale", Lavorativo(_oggi.AddDays(1)), 9);
            await PianificaAsync(_elencoImpianti[1], "manutenzione", "Manutenzione pompa di calore", Lavorativo(_oggi.AddDays(2)), 11);
            await PianificaAsync(_elencoImpianti[6], "sopralluogo", "Sopralluogo per nuova unità interna", Lavorativo(_oggi.AddDays(3)), 15);
            await PianificaAsync(_elencoImpianti[2], "riparazione", "Sostituzione circolatore", Lavorativo(_oggi.AddDays(6)), 9);
            await PianificaAsync(_elencoImpianti[5], "installazione", "Installazione seconda unità interna", Lavorativo(_oggi.AddDays(12)), 9);

            Richiedi(await _interventi.CreaAsync(
                _ufficio, AmbitoPermesso.Tutti,
                new DatiIntervento(_elencoImpianti[4].ImpiantoId, null, "riparazione", "Termostato ambiente da sostituire", null, null, null), _ct));
            Richiedi(await _interventi.CreaAsync(
                _ufficio, AmbitoPermesso.Tutti,
                new DatiIntervento(_elencoImpianti[6].ImpiantoId, null, "sopralluogo", "Valutare sostituzione con pompa di calore più grande", null, null, null), _ct));
        }

        private async Task<Guid> InterventoChiusoAsync(ImpiantoDemo impianto, string tipo, string descrizione, DateOnly giorno, int ora, DatiChiusura chiusura)
        {
            var tecnico = Tecnico(impianto);
            var pianificato = await PianificaAsync(impianto, tipo, descrizione, giorno, ora);
            var avviato = (EsitoIntervento.Riuscita)Richiedi(
                await _interventi.AvviaAsync(tecnico, AmbitoPermesso.Propri, pianificato.Id, pianificato.Versione, _ct));
            Richiedi(await _interventi.ChiudiAsync(tecnico, AmbitoPermesso.Propri, avviato.Id, avviato.Versione, chiusura, _ct));
            return pianificato.Id;
        }

        private async Task<EsitoIntervento.Riuscita> PianificaAsync(ImpiantoDemo impianto, string tipo, string descrizione, DateOnly giorno, int ora)
        {
            var tecnico = _utenti[impianto.Tecnico];
            // Un tecnico non può avere due interventi sovrapposti: se l'ora è presa si slitta.
            while (!_occupati.Add((tecnico, giorno, ora)) || !_occupati.Add((tecnico, giorno, ora + 1)))
            {
                ora += 2;
            }

            return (EsitoIntervento.Riuscita)Richiedi(await _interventi.CreaAsync(
                _ufficio, AmbitoPermesso.Tutti,
                new DatiIntervento(impianto.ImpiantoId, impianto.GeneratoreId, tipo, descrizione, Alle(giorno, ora), Alle(giorno, ora + 2), tecnico),
                _ct));
        }

        private Contesto Tecnico(ImpiantoDemo impianto) => new(_ufficio.AziendaId, _utenti[impianto.Tecnico]);

        // --- Scadenze ---------------------------------------------------------------

        private async Task ScadenzeAsync()
        {
            Scrivi("Scadenze");

            // Le chiusure di oggi spostano tutte le scadenze avanti di un anno o più: qui se ne
            // anticipano alcune, con la correzione manuale dell'applicazione, perché la demo
            // mostri scadenze scadute, della settimana e del mese.
            int[] giorni = [-12, 2, 5, 9, 18, 26, 40, -30, 4, 60, 75, 120];
            var indice = 0;
            (Guid Id, int Versione)? daRichiamare = null;
            foreach (var impianto in _elencoImpianti)
            {
                var scadenze = await _scadenze.DellImpiantoAsync(_ufficio, AmbitoPermesso.Tutti, impianto.ImpiantoId, _ct) ?? [];
                foreach (var scadenza in scadenze.Where(s => s.Stato == StatiScadenza.Aperta && s.Tipo == TipiScadenza.Manutenzione))
                {
                    var esito = Richiedi(await _scadenze.CorreggiDataAsync(
                        _ufficio, scadenza.ScadenzaId, scadenza.Versione, _oggi.AddDays(giorni[indice++ % giorni.Length]), _ct));
                    daRichiamare ??= (scadenza.ScadenzaId, ((EsitoScadenza.Riuscita)esito).Versione);
                }
            }

            if (daRichiamare is { } richiamo)
            {
                Richiedi(await _scadenze.RegistraRichiamoAsync(
                    _ufficio, richiamo.Id, richiamo.Versione,
                    new DatiRichiamo("telefono", EsitiRichiamo.DaRichiamare, Lavorativo(_oggi.AddDays(1)), null, "Non risponde la mattina: richiamare dopo pranzo."),
                    _ct));
            }
        }

        // --- Preventivi -------------------------------------------------------------

        private async Task PreventiviAsync()
        {
            Scrivi("Preventivi");

            var sostituzione = await PreventivoAsync(
                _elencoImpianti[4], "Sostituzione caldaia con modello a condensazione",
                [("CAL-COND", 1m, 1850m, 5m), ("MAN-ORA", 8m, 45m, null)]);
            Richiedi(await _preventivi.EmettiAsync(_ufficio, sostituzione.Id, sostituzione.Versione, _ct));

            var split = await PreventivoAsync(
                _elencoImpianti[5], "Seconda unità interna in camera", [("CLI-SPLIT", 1m, 790m, null), ("MAN-ORA", 4m, 45m, null), ("GAS-R32", 0.5m, 55m, null)]);
            var splitEmesso = (EsitoCommerciale.Riuscita)Richiedi(await _preventivi.EmettiAsync(_ufficio, split.Id, split.Versione, _ct));
            Richiedi(await _preventivi.AccettaAsync(_ufficio, splitEmesso.Id, splitEmesso.Versione, _ct));

            var circolatore = await PreventivoAsync(
                _elencoImpianti[2], "Sostituzione circolatore centrale termica", [("KIT-GUARN", 2m, 28.5m, null), ("MAN-ORA", 3m, 45m, null)]);
            var circolatoreEmesso = (EsitoCommerciale.Riuscita)Richiedi(await _preventivi.EmettiAsync(_ufficio, circolatore.Id, circolatore.Versione, _ct));
            Richiedi(await _preventivi.RifiutaAsync(_ufficio, circolatoreEmesso.Id, circolatoreEmesso.Versione, _ct));

            var pdc = await PreventivoAsync(
                _elencoImpianti[6], "Pompa di calore più potente per lo studio", [("MAN-ORA", 2m, 45m, null)]);
            Richiedi(await _preventivi.EmettiAsync(_ufficio, pdc.Id, pdc.Versione, _ct));

            // L'ultimo resta in bozza.
            await PreventivoAsync(_elencoImpianti[0], "Pulizia chimica dell'impianto", [("MAN-ORA", 3m, 45m, null)]);
        }

        private async Task<EsitoCommerciale.Riuscita> PreventivoAsync(
            ImpiantoDemo impianto, string oggetto, (string Codice, decimal Quantita, decimal Prezzo, decimal? Sconto)[] voci)
        {
            var righe = voci.Select(v =>
            {
                var manodopera = v.Codice == "MAN-ORA";
                return new RigaPreventivo(
                    _vociListino[v.Codice],
                    Riga(manodopera ? TipiRiga.Manodopera : TipiRiga.Materiale, v.Codice, DescrizioneVoce(v.Codice),
                        manodopera ? TipiRiga.UnitaOre : v.Codice == "GAS-R32" ? "kg" : "pz", v.Quantita, v.Prezzo, v.Sconto));
            }).ToList();

            return (EsitoCommerciale.Riuscita)Richiedi(await _preventivi.CreaAsync(
                _ufficio, new DatiPreventivo(impianto.ClienteId, impianto.SedeId, impianto.ImpiantoId, oggetto, null, 30), righe, _ct));
        }

        private static string DescrizioneVoce(string codice) => codice switch
        {
            "MAN-ORA" => "Manodopera tecnico",
            "CAL-COND" => "Caldaia a condensazione 25 kW",
            "CLI-SPLIT" => "Climatizzatore monosplit 9000 BTU",
            "GAS-R32" => "Refrigerante R32",
            "KIT-GUARN" => "Kit guarnizioni bruciatore",
            _ => codice,
        };

        // --- Bollini e dichiarazione ---------------------------------------------

        private async Task BolliniAsync()
        {
            Scrivi("Bollini");

            var tipi = await _bollini.TipiAsync(_ufficio, _ct);
            var progressivo = 1;
            foreach (var tipo in tipi.Take(2))
            {
                var codici = Enumerable.Range(0, 5)
                    .Select(_ => string.Create(CultureInfo.InvariantCulture, $"20{_oggi.Year % 100:00}{progressivo++:000000000}"))
                    .ToList();
                Richiedi(await _bollini.RegistraAsync(
                    _ufficio, new DatiAcquistoBollini(tipo.TipoBollinoId, _oggi.AddDays(-40), codici, "Acquisto di prova (demo)"), _ct));
            }
        }

        private async Task DichiarazioneAsync()
        {
            Scrivi("Dichiarazione di conformità");

            var catalogo = await _dichiarazioni.CatalogoAsync(_ufficio, _ct);
            var ambito = catalogo.Ambiti.First(a => a.Gestito).Codice;
            var tipologia = catalogo.Tipologie.First(t => !t.RichiedeProgetto && !t.RichiedeSpecifica).Codice;
            Richiedi(await _dichiarazioni.CreaAsync(
                _ufficio, new DatiNuovaDichiarazione(_elencoImpianti[4].ImpiantoId, null, ambito, tipologia), _ct));
        }

        // --- Utilità ----------------------------------------------------------------

        private void Scrivi(string passo) => _log.WriteLine($"- {passo}");

        private DateTimeOffset Alle(DateOnly giorno, int ora)
        {
            var locale = giorno.ToDateTime(new TimeOnly(ora, 0));
            return new DateTimeOffset(locale, s_fuso.GetUtcOffset(locale));
        }

        /// <summary>Il giorno stesso se è feriale, altrimenti il lunedì successivo.</summary>
        private static DateOnly Lavorativo(DateOnly giorno) => giorno.DayOfWeek switch
        {
            DayOfWeek.Saturday => giorno.AddDays(2),
            DayOfWeek.Sunday => giorno.AddDays(1),
            _ => giorno,
        };

        private static DatiRiga Riga(string tipo, string codice, string descrizione, string unita, decimal quantita, decimal prezzo, decimal? sconto = null) =>
            new(tipo, codice, descrizione, unita, quantita, prezzo, sconto, 22m);

        private static Guid Voce(IReadOnlyList<VoceLookup> voci, string codice) =>
            voci.FirstOrDefault(v => v.Codice == codice)?.Id ?? throw new InvalidOperationException($"Voce {codice} assente nel database.");

        private static DatiCliente Privato(string nome, string cognome) => new(TipiCliente.Privato, null, nome, cognome, null, null, null, null);

        private static DatiCliente Condominio(string denominazione) => new(TipiCliente.Condominio, denominazione, null, null, null, null, null, null);

        private static DatiCliente Azienda(string denominazione, string primeDieciCifre) =>
            new(TipiCliente.Azienda, denominazione, null, null, null, PartitaIva(primeDieciCifre), null, null);

        private static DatiSede Sede(string indirizzo, string civico, string cap, string comune, string provincia, string istat) =>
            new(null, indirizzo, civico, cap, comune, provincia, null, null, null, istat);

        /// <summary>Partita IVA fittizia con la cifra di controllo corretta.</summary>
        private static string PartitaIva(string primeDieciCifre)
        {
            var somma = 0;
            for (var i = 0; i < 10; i++)
            {
                var cifra = primeDieciCifre[i] - '0';
                if (i % 2 == 1)
                {
                    cifra *= 2;
                    if (cifra > 9)
                    {
                        cifra -= 9;
                    }
                }

                somma += cifra;
            }

            return primeDieciCifre + ((10 - (somma % 10)) % 10).ToString(CultureInfo.InvariantCulture);
        }

        private static Guid IdDi(object esito) => esito switch
        {
            EsitoScrittura.Riuscita r => r.Id,
            EsitoFgas.Riuscita r => r.Id,
            _ => throw new InvalidOperationException($"Esito inatteso: {esito}"),
        };

        private static int VersioneDi(EsitoScrittura esito) => ((EsitoScrittura.Riuscita)esito).Versione;

        private static T Richiedi<T>(T esito)
            where T : class
        {
            var riuscito = esito is EsitoScrittura.Riuscita or EsitoImpianto.Riuscita or EsitoIntervento.Riuscita or EsitoScadenza.Riuscita
                or EsitoCommerciale.Riuscita or EsitoRapporto.Riuscita or EsitoRapporto.BolliniRegistrati or EsitoFgas.Riuscita or EsitoDichiarazione.Riuscita;
            return riuscito ? esito : throw new InvalidOperationException($"Dati demo non caricati: {Descrivi(esito)}");
        }

        private static string Descrivi(object esito) => esito switch
        {
            EsitoScrittura.NonValida e => "dato anagrafico non valido: " + string.Join(", ", e.Errori),
            EsitoImpianto.NonValida e => "impianto non valido: " + string.Join(", ", e.Errori),
            EsitoIntervento.NonValida e => "intervento non valido: " + string.Join(", ", e.Errori),
            EsitoScadenza.NonValida e => "scadenza non valida: " + string.Join(", ", e.Errori),
            EsitoCommerciale.NonValida e => "listino o preventivo non valido: " + string.Join(", ", e.Errori),
            EsitoRapporto.NonValida e => "bollini non validi: " + string.Join(", ", e.Errori),
            EsitoFgas.NonValida e => "dato F-Gas non valido: " + string.Join(", ", e.Errori),
            EsitoDichiarazione.NonValida e => "dichiarazione non valida: " + string.Join(", ", e.Errori),
            _ => esito.ToString() ?? "esito sconosciuto",
        };
    }
}
