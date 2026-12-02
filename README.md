# Libretto — gestionale per impianti termici e clima

Gestionale desktop on-premise (Windows e macOS) per piccole imprese che installano e manutengono caldaie, climatizzatori e pompe di calore. Trasforma gli obblighi normativi in scadenze e documenti già pronti.

> **Stato:** MVP in rilascio (milestone M6). Completate M0-M4 (27/11/2026) e M4b (30/11/2026); in M6 demo locale con un solo comando, backup con ripristino verificato in CI e installer per Windows e macOS. Il chatbot è in Fase 2 ([ADR 0010](docs/adr/0010-rilascio-prima-del-chatbot.md)), la demo pubblica arriverà quando ci sarà un server che la ospiti ([ADR 0011](docs/adr/0011-demo-locale-e-dati-demo.md)). Il piano completo è in [docs/piano-di-sviluppo.md](docs/piano-di-sviluppo.md).

![Pagina Oggi: interventi del giorno, scadenze e preventivi in attesa](docs/immagini/oggi.png)

| | |
| --- | --- |
| ![Calendario degli interventi per tecnico, tema scuro](docs/immagini/calendario-scuro.png) | ![Scadenze da richiamare](docs/immagini/scadenze.png) |

## Avvertenza

Il software è un **supporto alla compilazione** e non sostituisce la verifica normativa né la responsabilità di chi firma. I documenti generati (rapporti di controllo, file di invio al catasto, registri F-Gas, dichiarazioni di conformità) vanno controllati dall'utente sui testi ufficiali prima della firma e dell'invio. Le regole regionali e nazionali incluse sono ricavate da documenti pubblici e **non sono validate sul campo**. Il software è fornito "così com'è", senza garanzie (vedi [LICENSE](LICENSE)).

Tutti i dati presenti nel repository sono **fittizi**.

## Funzioni

- **Accessi e ruoli:** Titolare, Amministrativo, Responsabile tecnico, Tecnico, Sola lettura, Amministratore di sistema; password Argon2id, TOTP obbligatorio per Titolare e Amministratore di sistema; il Tecnico vede e chiude solo i propri interventi.
- **Anagrafiche:** clienti, sedi (con codice ISTAT del comune), contatti, consensi privacy, anonimizzazione su richiesta dell'interessato, importazione da CSV con anteprima.
- **Impianti:** generatori con la sigla del catasto, riferimenti al catasto regionale, foto e documenti.
- **Interventi:** numerazione senza buchi, calendario per tecnico con trascinamento, chiusura con righe di materiali e manodopera, rapportino PDF.
- **Scadenze:** manutenzione dalla periodicità dell'impianto e controllo di efficienza dalle regole di cadenza, lista da richiamare con i richiami, promemoria email ai clienti che hanno dato il consenso; pagina Oggi come pagina iniziale.
- **Preventivi:** listino con storico dei prezzi, preventivi numerati all'emissione con PDF, intervento generato da un preventivo accettato.
- **Compliance Toscana:** rapporti di controllo RCEE tipo 1 e 2 compilati su un modulo costruito dal tracciato SIERT v3.0 e validati contro di esso; registro dei bollini; convalida e firma; file di import massivo per il portale SIERT ed esiti del report ([ADR 0006](docs/adr/0006-rapporti-controllo-e-tracciato-siert.md)).
- **Normativa nazionale:** registro F-Gas con controlli delle perdite e dati per la Banca dati FGAS ([ADR 0008](docs/adr/0008-registro-fgas.md)); dichiarazione di conformità del DM 37/08 con allegati, numerazione, copia firmata e deposito ([ADR 0009](docs/adr/0009-dichiarazione-di-conformita.md)).
- **Non ancora presenti:** PDF del rapporto di controllo, catasto lombardo (CURIT), chatbot (in Fase 2). L'invio al SIERT è assistito: il file si carica a mano sul portale, perché non è nota un'API pubblica.

Tipi di impianto, tipi di generatore, combustibili e regole di cadenza contengono per ora solo **voci di prova** con valori fittizi, da sostituire con quelli dei testi ufficiali.

## Demo locale

Per provare il gestionale con un'azienda fittizia già piena di dati basta Docker. Dalla cartella del progetto:

```
docker compose -f deploy/docker-compose.demo.yml up -d --build
```

Il comando compila l'immagine (la prima volta richiede qualche minuto) e avvia database, migrazioni, dati demo, API su `http://localhost:5225` e un finto server di posta su `http://localhost:8025`. Le date dei dati partono dal giorno del primo avvio. Poi si installa il client (vedi [Installazione](#installazione)) e si lascia l'indirizzo predefinito.

| Utente | Ruolo |
| --- | --- |
| `titolare@termo-demo.example` | Titolare e Amministratore di sistema, con secondo fattore |
| `ufficio@termo-demo.example` | Amministrativo |
| `responsabile@termo-demo.example` | Responsabile tecnico |
| `tecnico@termo-demo.example`, `tecnico2@termo-demo.example` | Tecnico |
| `consulente@termo-demo.example` | Sola lettura |

Tutti hanno la password `prova-il-gestionale`. Per il Titolare serve anche il codice a sei cifre: aggiungi a un'app di autenticazione (Google Authenticator, Microsoft Authenticator, Aegis e simili) una chiave inserita a mano, a tempo, con il segreto `DEMOGESTIONALEIMPIANTITERMICI234`.

**Un giro di un minuto.** Entra come `ufficio@`: la pagina Oggi mostra gli interventi del giorno e le scadenze vicine. Apri **Scadenze**, scegli due righe e prova **Invia promemoria**: le email arrivano nel finto server di posta. Poi entra come `tecnico@`: vede solo i propri interventi, ne chiude uno con il controllo di efficienza e trova la bozza del rapporto in **Rapporti di controllo**. Infine, come `responsabile@`, apri la bozza di dichiarazione di conformità e guarda cosa manca prima di emetterla.

**Solo per prova:** password, chiavi e segreto della demo sono pubblici. Non inserire dati veri. Per fermare la demo `docker compose -f deploy/docker-compose.demo.yml down`; aggiungendo `-v` si cancellano anche i dati e al prossimo avvio si riparte da zero. La demo usa le stesse porte dell'ambiente di sviluppo: non si possono tenere accesi tutti e due.

## Installazione

- **Client desktop:** installer per Windows e macOS nella pagina dei [rilasci](https://github.com/TommySoma/gestionale/releases). Il programma non ha una firma a pagamento: [docs/installazione-client.md](docs/installazione-client.md) spiega quale file scaricare e come superare gli avvisi di SmartScreen e Gatekeeper.
- **Server di prova** con un'azienda vuota: [docs/installazione-server.md](docs/installazione-server.md). Il pacchetto per il server di un cliente vero arriva in Fase 3.
- **Uso quotidiano:** [docs/manuale-utente.md](docs/manuale-utente.md).

## Backup e ripristino

Gli script in `deploy/backup` girano con bash (su Windows Git Bash) e usano solo Docker: `pg_dump`, `tar` e `gpg` lavorano nei container. Il backup salva in un unico archivio il database di tutte le aziende, i documenti caricati, l'ultima migrazione applicata e le somme di controllo:

```
GESTIONALE_BACKUP_PASSPHRASE='una frase lunga' deploy/backup/backup.sh -f deploy/docker-compose.yml /percorso/dei/backup
```

Con la passphrase l'archivio è cifrato con gpg (AES-256). Va sempre impostata per le copie che lasciano il server, e va conservata separata dalle copie: senza non si ripristina nulla. Sul server il backup si pianifica ogni notte, per esempio con cron, e una copia va su un secondo supporto.

Il ripristino accetta solo un database vuoto, controlla le somme di controllo e poi ripristina database e documenti:

```
docker compose -f deploy/docker-compose.yml down -v
docker compose -f deploy/docker-compose.yml up -d --wait db
GESTIONALE_BACKUP_PASSPHRASE='una frase lunga' deploy/backup/ripristina.sh -f deploy/docker-compose.yml gestionale-backup-AAAAMMGG-hhmmss.tar.gpg
docker compose -f deploy/docker-compose.yml --profile api up -d
```

Le password dei ruoli e le chiavi dell'API non sono nel backup: stanno in `deploy/.env`, da conservare a parte. Con una `API_CHIAVE_CIFRATURA_MFA` diversa i secondi fattori già configurati non si leggono più.

`deploy/backup/verifica-ripristino.sh` fa la prova completa sulla demo locale: backup cifrato, volumi cancellati, ripristino e confronto delle righe di ogni tabella, dei documenti e dell'accesso. La CI la esegue a ogni pull request.

## Architettura

| Livello | Tecnologia |
| --- | --- |
| Desktop | Avalonia 12, MVVM con CommunityToolkit.Mvvm, installer e aggiornamenti con Velopack |
| API | ASP.NET Core su .NET 10 LTS, minimal API |
| Database | PostgreSQL 18 con pgvector, Row-Level Security per azienda; accesso con Npgsql e Dapper |
| Migrazioni | DbUp, script SQL numerati in `db/migrations` |
| Test | xUnit, Testcontainers, pgTAP |

Il client desktop non parla mai direttamente con il database: passa sempre dall'API. Lo schema delle tabelle è in [docs/schema-er.md](docs/schema-er.md), il riferimento delle API per area in [docs/funzioni-e-api.md](docs/funzioni-e-api.md).

```
src/
  Gestionale.Domain          entità e regole di dominio
  Gestionale.Application     casi d'uso
  Gestionale.Infrastructure  accesso ai dati e servizi esterni
  Gestionale.Api             API REST
  Gestionale.Desktop         client Avalonia
  Gestionale.Migrator        applica le migrazioni DbUp
  Gestionale.Demo            carica i dati demo con i servizi dell'applicazione
db/
  migrations/                script SQL numerati (mai modificare uno script già applicato)
  tests/                     test pgTAP e immagine Docker per eseguirli
deploy/
  docker-compose.yml         database, migrazioni e API per sviluppo e server di prova
  docker-compose.demo.yml    demo locale con un solo comando
  backup/                    backup, ripristino e prova del ripristino
  initdb/                    creazione dei ruoli del database al primo avvio
docs/                        piano, ADR, guide, manuale e schema del database
tests/
  Gestionale.Tests.Unit
  Gestionale.Tests.Integration   Testcontainers + pgTAP (richiede Docker)
.github/workflows/
  ci.yml                     build e test su Windows, macOS e Linux, prova del ripristino
  rilascio.yml               installer del client e GitHub Release su un tag v*
```

## Sviluppo

Servono [.NET SDK 10](https://dotnet.microsoft.com/download) (fissato in `global.json`) e Docker. Su Windows:

```
powershell -ExecutionPolicy Bypass -File .\scripts\sviluppo\avvia.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\sviluppo\primo-avvio.ps1
dotnet run --project src/Gestionale.Desktop
```

Build e test:

```
dotnet build
dotnet test
dotnet test --filter-not-trait "Category=Integration"
```

I test di integrazione richiedono Docker; l'ultimo comando li esclude. Passi a mano, configurazione dell'API e dettagli del client in [docs/sviluppo.md](docs/sviluppo.md).

## Sicurezza del database

- Tre ruoli: `app_owner` (migrazioni, proprietario degli oggetti), `app_api` (runtime, soggetto a RLS, senza `BYPASSRLS`), `app_chatbot` (sola lettura su viste dedicate).
- Ogni tabella con `azienda_id` ha una policy di Row-Level Security: l'API imposta `SET LOCAL app.azienda_id` all'inizio di ogni transazione.
- `sec.audit_log` è in sola aggiunta: UPDATE, DELETE e TRUNCATE sono negati da privilegi e trigger.

## Licenza

[MIT](LICENSE).

Il carattere Inter, incorporato nei documenti PDF generati dall'API, è distribuito con la SIL Open Font License 1.1: vedi [src/Gestionale.Infrastructure/Documenti/Caratteri/OFL-Inter.txt](src/Gestionale.Infrastructure/Documenti/Caratteri/OFL-Inter.txt). I PDF si generano con SkiaSharp (MIT); le scelte sono in [ADR 0005](docs/adr/0005-pdf-con-skiasharp.md).
