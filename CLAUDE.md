# Libretto — gestionale per impianti termici e clima

Gestionale desktop on-premise (Windows e macOS) per piccole imprese che installano e manutengono caldaie, climatizzatori e pompe di calore. Trasforma gli obblighi normativi in scadenze e documenti già pronti. Progetto da portfolio, pubblico su GitHub e LinkedIn, con licenza MIT.

Il piano completo è in `docs/piano-di-sviluppo.md`: leggilo prima di lavorare su una nuova area. Questo file riassume solo ciò che serve in ogni sessione.

## Stato

M0 completata e unita il 22/11/2026. M1 completata e unita il 23/11/2026: autenticazione (ADR 0002), anagrafiche (ADR 0003), client desktop, anonimizzazione GDPR (ADR 0004) e tema scuro. M2 e M3 completate e unite il 25/11/2026 (PR 7-23). M4 completata e unita il 27/11/2026 (PR 25-29). M4b completata il 30/11/2026 (PR 34-39, ADR 0007).

- **M2, impianti e interventi:** impianti con generatori e riferimenti al catasto; interventi con numerazione senza buchi, calendario per tecnico con trascinamento, chiusura con righe; rapportino PDF con SkiaSharp e Inter incorporato (ADR 0005); foto e documenti degli impianti (JPEG, PNG, PDF fino a 20 MB, tipo dai primi byte, eliminazione logica). Migrazioni 0005-0007.
- **M3, scadenze e preventivi:** scadenze di manutenzione (periodicità sull'impianto) e di controllo di efficienza (da `norma.regole_cadenza`), chiuse da una manutenzione risolta, con lista da richiamare, richiami e prossima azione nella scheda impianto; listino con storico dei prezzi; preventivi numerati all'emissione, PDF anche in bozza, generazione dell'intervento da un accettato. Migrazioni 0008-0009.
- **Il Tecnico** vede, avvia e chiude solo i propri interventi; vede e aggiorna gli impianti dei propri interventi (non ne crea né elimina), ci carica documenti ma non li elimina, legge le scadenze dei propri impianti senza richiami; non vede i preventivi.
- **Voci di prova:** tipi di impianto, di generatore, combustibili e regole di cadenza hanno solo voci `da_verificare` con valori fittizi, da sostituire con quelli dei testi ufficiali.
- **Completamento di M3 (PR 23):** pagina Oggi come pagina iniziale (interventi del giorno, scadenze della settimana, preventivi in attesa), preventivi nella scheda cliente, richiamo con appuntamento collegato a un intervento aperto dell'impianto.

- **M4, compliance Toscana (PR 25-29, unite il 27/11/2026):** RCEE tipo 1 e 2, bollini e file di import massivo SIERT; dichiarazione di conformità, F-Gas e PDF del rapporto in una milestone successiva (ADR 0006). Tracciato SIERT v3.0 come dati (67 colonne), tipi e importi dei bollini verificati, rapporti con validazione, convalida, firma e annullamento, invii con file ed esiti del report. Dati aziendali con il codice ditta (li modifica solo il Titolare), codice ISTAT della sede, sigla catasto del generatore. La chiusura di una manutenzione con il controllo di efficienza crea la bozza sul modello e sul generatore scelti da chi chiude. Nel client: rapporti con il modulo costruito dal tracciato, registro dei bollini, invii al SIERT, rapporti nelle schede impianto e intervento e nella pagina Oggi. Il Tecnico compila i rapporti suoi o dei suoi interventi, non firma e non vede gli invii. Migrazioni 0010-0013.

- **M4b, prima del chatbot (PR 34-39, ADR 0007):** importazione di clienti, sedi e impianti da CSV, con anteprima che fa il lavoro e lo annulla (tutto o niente); promemoria email a mano dalle scadenze con MailKit e Mailpit in sviluppo (migrazione 0014); registro F-Gas con gas e soglie del Reg. UE 2024/573 come dati, certificati con blocco dei tecnici non certificati, scadenza `controllo_perdite` e dati per la Banca dati FGAS (migrazione 0015, ADR 0008); dichiarazione di conformità del DM 37/08, lettere c ed e, con allegati (relazione materiali e certificato dei requisiti bloccano sempre, progetto o schema per nuovo impianto, trasformazione e ampliamento), numero all'emissione, PDF, copia firmata che la rende immutabile e deposito allo sportello unico (migrazione 0016, ADR 0009). Iscrizioni e certificato dei requisiti nei dati aziendali; firmatari scelti tra titolare e responsabili tecnici.

Prossimo passo: M6, rilascio dell'MVP (ADR 0010 e 0011), in cinque PR impilate dalla 41: dati demo caricati da `Gestionale.Demo` con i servizi dell'applicazione (Titolare con segreto TOTP pubblico), demo locale con un solo comando (`deploy/docker-compose.demo.yml`), backup con ripristino verificato in CI (`deploy/backup`), installer Velopack per Windows e macOS (`rilascio.yml`), README riorganizzato con schermate e guide in `docs/` (installazione del client e del server di prova, manuale utente, schema ER, funzioni e API, sviluppo). Per chiudere M6 restano: installazione pulita del client su macOS, fatta a mano (su Windows verificata l'1/12/2026 con l'installer della CI: installazione, accesso alla demo, disinstallazione); video della demo di 60 secondi; icona del programma. La demo pubblica è rimandata a quando ci sarà un server (ADR 0011). Il chatbot (M5) è passato alla Fase 2, con un ADR iniziale su modello, fornitori e viste `v_chatbot_*`. Restano da verificare: frasi "DICHIARA" e "DECLINA" e avvertenze del PDF della dichiarazione sul modello in Gazzetta Ufficiale; composizioni delle miscele F-Gas (ISO 817). Da riprendere dalla guida SIERT v3.0: i nomi dei codici 16-23 del trattamento dell'acqua, che il client mostra come "Codice N". Proposta grafica: https://claude.ai/artifact/VU9RMVAS2a8shTESLADN5v Chi sviluppa lavora su Windows 11; la verifica su macOS passa dai runner di GitHub Actions.

## Decisioni già prese (non riaprirle senza un motivo)

- **Nome del prodotto:** Libretto (scelto il 2/12/2026, sapendo che ACCA ed Edilclima usano "libretto" nei nomi dei loro software). Nomi interni invariati apposta: repository, progetti `Gestionale.*`, `packId` di Velopack, cartella delle preferenze e servizio del portachiavi `Gestionale impianti`; cambiarli farebbe perdere aggiornamenti, preferenze e sessioni salvate.
- **Settore:** manutenzione e installazione di impianti termici e climatizzazione. La manutenzione è il motore; installazione, interventi e preventivi lo alimentano.
- **Regioni:** Toscana per prima (catasto SIERT), Lombardia seconda (CURIT). Un'interfaccia comune e un adattatore per regione.
- **Stack:** Avalonia 12 con MVVM (CommunityToolkit.Mvvm); ASP.NET Core su .NET 10 LTS con minimal API; Npgsql + Dapper per tutto l'accesso ai dati, CRUD compreso (ADR 0003); PostgreSQL 18 con pgvector; migrazioni DbUp (script SQL numerati); xUnit, Testcontainers, pgTAP; Docker Compose con Caddy; Ollama per l'AI locale; Velopack per installer; Serilog e OpenTelemetry.
- **Il client desktop non parla mai direttamente con il database:** passa sempre dall'API.
- **Logica transazionale in funzioni SQL**, non in procedure (le procedure solo se serve un COMMIT interno). Validazioni e orchestrazione stanno nell'API.
- **Licenza MIT.** Se un giorno si vende, si ristruttura: non preoccuparti di questo ora.
- **Dipendenze:** controlla la licenza prima di aggiungerne una. Evita librerie passate a licenza commerciale (ad esempio MediatR e AutoMapper). PDF con SkiaSharp (MIT), non QuestPDF né PDFsharp: vedi ADR 0005.
- **Dati di test sempre fittizi.** Mai dati reali di clienti nel repository.
- **AI (ADR 0010):** il chatbot è in Fase 2, dopo il rilascio. Il fornitore si sceglie nella configurazione con `Microsoft.Extensions.AI`: Ollama in locale, predefinito, oppure un servizio in cloud attivato in modo esplicito dal Titolare. L'AI è disattivata finché non la si accende.
- **Ancora aperto:** PWA di Fase 2 (Blazor WebAssembly oppure React con TypeScript), da decidere a M7 con un ADR. Convenzione dei nomi nel codice C#: proposta di usare le entità di dominio in italiano come le tabelle (Impianto, Intervento, RapportoControllo) e i suffissi tecnici in inglese; da confermare in M0.

## Struttura del repository (proposta, da creare in M0)

```
/src        Domain, Application, Infrastructure, Api, Desktop
/db         migrations (script DbUp numerati), tests (pgTAP)
/deploy     docker-compose.yml, Caddyfile
/docs       piano-di-sviluppo.md, adr/
/tests      unit, integration (Testcontainers), e2e
global.json blocca l'SDK .NET 10
```

## Ruoli

Titolare, Amministrativo, Responsabile tecnico, Tecnico, Sola lettura, Amministratore di sistema. L'amministratore di sistema non vede i dati di business. La matrice completa dei permessi è nel piano. Le restrizioni "solo propri" le applica l'API; la RLS per azienda è la rete di sicurezza sotto.

## Sicurezza (regole che non si discutono)

- Password con Argon2id, minimo 12 caratteri; TOTP obbligatorio per Titolare e Amministratore di sistema.
- Token di accesso JWT a 15 minuti con token di rinnovo a rotazione e revoca lato server; sul computer solo nel portachiavi di sistema (Windows Credential Manager, macOS Keychain).
- Row-Level Security su ogni tabella con `azienda_id`: l'API esegue `SET LOCAL app.azienda_id` a inizio transazione (attenzione al pooling di Npgsql). Tre ruoli del database: `app_owner`, `app_api` (senza `BYPASSRLS`), `app_chatbot` (sola lettura su viste `v_chatbot_*`).
- Audit append-only: all'utente dell'API sono tolti UPDATE e DELETE su `audit_log`.
- Nessun segreto nel repository (gitleaks in CI). Upload di file solo con tipi ammessi, limite di dimensione e rinomina.
- Chatbot: elenco chiuso di funzioni, conferma esplicita per ogni modifica, il contenuto dei documenti caricati è dato e mai istruzione. Eredita i permessi dell'utente.

## Convenzioni del database

- `snake_case` in italiano, tabelle al plurale, chiavi `<entità>_id`, vincoli con prefisso `pk_`, `fk_`, `uq_`, `ck_` (`ex_` per i vincoli di esclusione).
- Chiavi UUID v7 (`uuidv7()`, PostgreSQL 18), `timestamptz`, importi `numeric(12,2)`. Niente ENUM nativi: lookup per ciò che è normativo, `CHECK` per gli stati interni.
- Ogni tabella di business ha `azienda_id`, `creato_il`, `creato_da`, `modificato_il`, `modificato_da`, `versione`.
- I documenti normativi non si cancellano: si annullano con uno stato. Dopo la firma un trigger ne blocca la modifica.
- Le regole normative (cadenze, tipi e importi dei bollini, modelli) sono dati con `valido_dal` e `valido_al`, non codice.
- Ogni funzione SQL ha test pgTAP. Mai modificare una migrazione già applicata: se ne aggiunge una nuova.
- Con PostgreSQL 18 il volume Docker si monta su `/var/lib/postgresql`, non su `/var/lib/postgresql/data`.

## Normativa: cosa NON è verificato

Non inventare campi o regole. Prima di implementare verifica sui testi ufficiali:

- tracciato SIERT: la guida all'import massivo v3.0 e il manuale manutentori Rev. 21 del 14/09/2026 sono verificati (ADR 0006), ma restano da chiarire con il team SIERT il campo 46 mancante, la riga di intestazione, il valore "COMNBUSTIBLE" e la potenza confrontata con la fascia del bollino; il regolamento in vigore è il DPGR 17/R/2023;
- RCEE tipo 3 e 4, bollino congiunto e generatori modulari: non ancora gestiti;
- dichiarazione di conformità: allegati obbligatori verificati sul DM 37/08 e sul DM 19/05/2010 (ADR 0009); restano da confrontare con il modello in Gazzetta Ufficiale le frasi "DICHIARA" e "DECLINA" e le avvertenze stampate nel PDF;
- F-Gas: soglie, frequenze ed esenzioni verificate sul Reg. UE 2024/573 (ADR 0008); restano da verificare le composizioni delle miscele (ISO 817) e un eventuale decreto che sostituisca il DPR 146/2018;
- non è noto se SIERT o CURIT abbiano API pubbliche: per ora l'invio è assistito (file o dati precompilati).

Il software è un supporto alla compilazione: la firma e la responsabilità restano all'utente. Il disclaimer va nel README e in ogni documento generato.

## Come lavorare

- Procedi per milestone (M0-M4b, poi M6; in Fase 2 M5 e il resto, poi Fase 3), una alla volta, rispettando i criteri di uscita del piano.
- Se cambia una decisione, aggiorna il piano e scrivi un ADR in `docs/adr/`.
- Prima di scrivere codice di dominio, controlla lo schema del database nel piano.
- Commit piccoli, pull request, CI verde. Nessun merge con test rossi.
- Interfaccia e messaggi in italiano, con i testi in file di traduzione.
- Dove sei incerto su una regola normativa o sul comportamento atteso, chiedi invece di assumere.

## Comandi

```
dotnet build
dotnet test                                                   # tutti i test, serve Docker (Testcontainers + pgTAP)
dotnet test --filter-not-trait "Category=Integration"         # solo unitari, senza Docker
dotnet format whitespace --verify-no-changes
docker compose -f deploy/docker-compose.yml up -d db          # richiede deploy/.env (copia di .env.example)
dotnet run --project src/Gestionale.Migrator -- "<stringa di connessione come app_owner>"
```

- `global.json` attiva Microsoft.Testing.Platform: niente VSTest, niente `Microsoft.NET.Test.Sdk`.
- Versioni dei pacchetti centralizzate in `Directory.Packages.props`; warning trattati come errori.
- Test pgTAP in `db/tests/*.sql`: ognuno viene eseguito con `pg_prove` da `TestDatabase` e deve chiudersi con `ROLLBACK`.

## Primo compito (M0)

Crea lo scheletro: solution con i progetti sopra, `global.json` su .NET 10, `.editorconfig`, `.gitignore`, `LICENSE` MIT, `README.md` con disclaimer, `docker-compose.yml` con PostgreSQL 18 e pgvector (tag `pgvector/pgvector:pg18`, da verificare su Docker Hub), un runner DbUp con la prima migrazione (schema `sec`: `aziende`, `utenti`, `ruoli`, `permessi`, `ruoli_permessi`, `utenti_ruoli`, `audit_log`) e il primo test pgTAP sull'isolamento tra aziende, più un workflow GitHub Actions che compila e testa su Windows, macOS e Linux.
