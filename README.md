# Gestionale impianti termici e clima

Gestionale desktop on-premise (Windows e macOS) per piccole imprese che installano e manutengono caldaie, climatizzatori e pompe di calore. Trasforma gli obblighi normativi in scadenze e documenti già pronti.

> **Stato:** milestone M0-M4 completate (27/11/2026) e M4b completata (30/11/2026): accessi con secondo fattore, anagrafiche, impianti, interventi, scadenze, preventivi, compliance Toscana (rapporti di controllo, bollini, file di import per il SIERT), importazione da CSV, promemoria email, registro F-Gas e dichiarazione di conformità. Prossima milestone: M6, rilascio dell'MVP con demo; il chatbot è passato alla Fase 2 ([ADR 0010](docs/adr/0010-rilascio-prima-del-chatbot.md)). Il piano completo è in [docs/piano-di-sviluppo.md](docs/piano-di-sviluppo.md).

## Funzioni

- **Accessi e ruoli:** Titolare, Amministrativo, Responsabile tecnico, Tecnico, Sola lettura, Amministratore di sistema; password Argon2id, TOTP obbligatorio per Titolare e Amministratore di sistema; il Tecnico vede e chiude solo i propri interventi.
- **Anagrafiche:** clienti, sedi (con codice ISTAT del comune), contatti, consensi privacy, anonimizzazione su richiesta dell'interessato.
- **Impianti:** generatori con la sigla del catasto, riferimenti al catasto regionale, foto e documenti.
- **Interventi:** numerazione senza buchi, calendario per tecnico con trascinamento, chiusura con righe di materiali e manodopera, rapportino PDF.
- **Scadenze:** manutenzione dalla periodicità dell'impianto e controllo di efficienza dalle regole di cadenza, lista da richiamare con i richiami; pagina Oggi come pagina iniziale.
- **Preventivi:** listino con storico dei prezzi, preventivi numerati all'emissione con PDF, intervento generato da un preventivo accettato.
- **Compliance Toscana:** rapporti di controllo RCEE tipo 1 e 2 compilati su un modulo costruito dal tracciato SIERT v3.0 e validati contro di esso; registro dei bollini e assegnazione al rapporto; convalida e firma; file di import massivo per il portale SIERT ed esiti del report. La bozza del rapporto nasce anche chiudendo una manutenzione con il controllo di efficienza. Scelte e domande aperte nell'[ADR 0006](docs/adr/0006-rapporti-controllo-e-tracciato-siert.md).
- **Importazione e promemoria:** clienti, sedi e impianti da CSV con anteprima; promemoria email delle scadenze ai clienti che hanno dato il consenso.
- **Normativa nazionale:** registro F-Gas con controlli delle perdite e dati per la Banca dati FGAS (ADR 0008); dichiarazione di conformità del DM 37/08 con allegati, numerazione, copia firmata e deposito (ADR 0009).
- **Non ancora presenti:** PDF del rapporto di controllo, catasto lombardo (CURIT), chatbot (in Fase 2). L'invio al SIERT è assistito: il file si carica a mano sul portale, perché non è nota un'API pubblica.

Tipi di impianto, tipi di generatore, combustibili e regole di cadenza contengono per ora solo **voci di prova** con valori fittizi, da sostituire con quelli dei testi ufficiali.

## Avvertenza

Il software è un **supporto alla compilazione** e non sostituisce la verifica normativa né la responsabilità di chi firma. I documenti generati (rapporti di controllo, file di invio al catasto, registri F-Gas, dichiarazioni di conformità) vanno controllati dall'utente sui testi ufficiali prima della firma e dell'invio. Le regole regionali e nazionali incluse sono ricavate da documenti pubblici e **non sono validate sul campo**. Il software è fornito "così com'è", senza garanzie (vedi [LICENSE](LICENSE)).

Tutti i dati presenti nel repository sono **fittizi**.

## Architettura

| Livello | Tecnologia |
| --- | --- |
| Desktop | Avalonia 12, MVVM con CommunityToolkit.Mvvm |
| API | ASP.NET Core su .NET 10 LTS, minimal API |
| Database | PostgreSQL 18 con pgvector, Row-Level Security per azienda |
| Migrazioni | DbUp, script SQL numerati in `db/migrations` |
| Test | xUnit, Testcontainers, pgTAP |

Il client desktop non parla mai direttamente con il database: passa sempre dall'API.

```
src/
  Gestionale.Domain          entità e regole di dominio
  Gestionale.Application     casi d'uso
  Gestionale.Infrastructure  accesso ai dati e servizi esterni
  Gestionale.Api             API REST
  Gestionale.Desktop         client Avalonia
  Gestionale.Migrator        applica le migrazioni DbUp
db/
  migrations/                script SQL numerati (mai modificare uno script già applicato)
  tests/                     test pgTAP e immagine Docker per eseguirli
deploy/
  docker-compose.yml         PostgreSQL 18 con pgvector
  initdb/                    creazione dei ruoli del database al primo avvio
docs/                        piano di sviluppo e ADR
tests/
  Gestionale.Tests.Unit
  Gestionale.Tests.Integration   Testcontainers + pgTAP (richiede Docker)
```

## Demo locale

Per provare il gestionale con un'azienda fittizia già piena di dati basta Docker. Dalla cartella del progetto:

```
docker compose -f deploy/docker-compose.demo.yml up -d --build
```

Il comando compila l'immagine (la prima volta richiede qualche minuto) e avvia database, migrazioni, dati demo, API su `http://localhost:5225` e un finto server di posta su `http://localhost:8025`. Le date dei dati partono dal giorno del primo avvio. Poi si avvia il client desktop (vedi [Client desktop](#client-desktop)) con l'indirizzo predefinito.

| Utente | Ruolo |
| --- | --- |
| `titolare@termo-demo.example` | Titolare e Amministratore di sistema, con secondo fattore |
| `ufficio@termo-demo.example` | Amministrativo |
| `responsabile@termo-demo.example` | Responsabile tecnico |
| `tecnico@termo-demo.example`, `tecnico2@termo-demo.example` | Tecnico |
| `consulente@termo-demo.example` | Sola lettura |

Tutti hanno la password `prova-il-gestionale`. Per il Titolare serve anche il codice a sei cifre: aggiungi a un'app di autenticazione (Google Authenticator, Microsoft Authenticator, Aegis e simili) una chiave inserita a mano, a tempo, con il segreto `DEMOGESTIONALEIMPIANTITERMICI234`.

**Solo per prova:** password, chiavi e segreto della demo sono pubblici. Non inserire dati veri. Per fermare la demo `docker compose -f deploy/docker-compose.demo.yml down`; aggiungendo `-v` si cancellano anche i dati e al prossimo avvio si riparte da zero. La demo usa le stesse porte dell'ambiente di sviluppo: non si possono tenere accesi tutti e due. Le scelte sulla demo sono nell'[ADR 0011](docs/adr/0011-demo-locale-e-dati-demo.md).

## Requisiti

- [.NET SDK 10](https://dotnet.microsoft.com/download) (la versione è fissata in `global.json`)
- Docker (Docker Desktop su Windows e macOS) per il database e per i test di integrazione

## Avvio in sviluppo

**Percorso rapido su Windows.** Il primo script prepara tutto (password e chiavi casuali in `deploy/.env`) e avvia in Docker database, migrazioni e API su `http://localhost:5225`; il secondo, da eseguire una volta sola, crea l'azienda e il Titolare chiedendo i dati nel terminale:

```
powershell -ExecutionPolicy Bypass -File .\scripts\sviluppo\avvia.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\sviluppo\primo-avvio.ps1
```

Poi `dotnet run --project src/Gestionale.Desktop` e accedi con il Titolare. API e migrazioni girano in container Linux (profilo `api` del compose, immagine da `deploy/api.Dockerfile`): così Smart App Control di Windows non blocca i file appena compilati. Per lo stesso motivo, in Debug su Windows client, API e migrazioni partono da `dotnet.exe` senza il lanciatore `.exe`. Log e arresto:

```
docker compose -f deploy/docker-compose.yml --profile api logs -f api
docker compose -f deploy/docker-compose.yml --profile api down
```

Se Docker non riesce a pubblicare la porta del database, controlla le porte che Windows riserva (`netsh interface ipv4 show excludedportrange protocol=tcp`) e scegline una libera per `DB_PORTA` in `deploy/.env`.

I passi a mano, per avviare l'API direttamente con `dotnet run` e capire cosa fanno gli script:

1. Copia `deploy/.env.example` in `deploy/.env` e scegli password robuste (il file `.env` non va mai nel repository).
2. Avvia il database:

   ```
   docker compose -f deploy/docker-compose.yml up -d db
   ```

3. Applica le migrazioni come `app_owner` (porta e password come in `deploy/.env`):

   ```
   dotnet run --project src/Gestionale.Migrator -- "Host=localhost;Port=15432;Database=gestionale;Username=app_owner;Password=<password>"
   ```

   In alternativa imposta la variabile d'ambiente `GESTIONALE_DB_MIGRAZIONI`.

4. Configura l'API. I segreti non vanno mai in `appsettings.json`: in sviluppo usa i *user secrets* di .NET, in produzione le variabili d'ambiente (`Autenticazione__ChiaveFirma` e così via). Per generare una chiave casuale di 32 byte in PowerShell:

   ```
   [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
   ```

   | Impostazione | Contenuto |
   | --- | --- |
   | `ConnectionStrings:Database` | Stringa di connessione come `app_api` |
   | `Autenticazione:ChiaveFirma` | Chiave dei token, Base64, almeno 32 byte |
   | `Autenticazione:ChiaveCifraturaMfa` | Chiave AES dei segreti TOTP, Base64, esattamente 32 byte |
   | `Autenticazione:TokenInstallazione` | Token per il primo avvio; lascialo vuoto dopo l'installazione |

   ```
   dotnet user-secrets --project src/Gestionale.Api set "Autenticazione:ChiaveFirma" "<chiave>"
   ```

5. Avvia l'API con `dotnet run --project src/Gestionale.Api` e completa il primo avvio con `POST /api/installazione` (intestazione `X-Token-Installazione`): crea l'azienda, il Titolare e l'Amministratore di sistema. Al primo accesso entrambi devono configurare il secondo fattore con un'app TOTP.

## Accesso

| Passo | Endpoint |
| --- | --- |
| Email e password | `POST /api/accesso`: esito `completato`, `mfa_richiesto` o `mfa_da_configurare` |
| Codice TOTP o di recupero | `POST /api/accesso/mfa` con il token di passaggio |
| Configurazione del secondo fattore | `POST /api/mfa/configurazione`, poi `POST /api/mfa/attivazione` |
| Rinnovo (token a rotazione) | `POST /api/sessione/rinnovo` |
| Uscita | `POST /api/sessione/uscita` |
| Profilo e permessi | `GET /api/io` |
| Utenti | `GET` e `POST /api/utenti` |

Il token di accesso dura 15 minuti, la sessione al massimo 12 ore. Dopo 5 errori l'account si blocca per 1, 2, 4 minuti e così via, fino a un'ora.

## Anagrafiche

| Cosa | Endpoint |
| --- | --- |
| Elenco e ricerca (nome, codice fiscale, partita IVA, tipo; a pagine) | `GET /api/clienti?cerca=&tipo=&pagina=&dimensione=` |
| Scheda con sedi, contatti e consensi correnti | `GET /api/clienti/{id}` |
| Nuovo, modifica, eliminazione logica | `POST /api/clienti`, `PUT /api/clienti/{id}`, `DELETE /api/clienti/{id}?versione=` |
| Sedi e contatti | `/api/clienti/{id}/sedi` e `/api/clienti/{id}/contatti` |
| Consensi privacy (storico, vale l'ultimo) | `GET` e `POST /api/clienti/{id}/consensi`, `GET /api/finalita-privacy` |

Ogni modifica e cancellazione richiede la `versione` letta: se nel frattempo un collega ha cambiato il dato, l'API risponde 409 invece di sovrascriverlo. Codice fiscale (anche con omocodia) e partita IVA sono controllati con la cifra di controllo. Il Tecnico per ora non consulta elenco e schede dei clienti: indirizzo e responsabile li trova negli interventi e negli impianti.

**Anonimizzazione (GDPR).** Quando un cliente chiede la cancellazione dei propri dati, il Titolare lo anonimizza con `POST /api/clienti/{id}/anonimizzazione?versione=N`: nominativo, codici fiscali, PEC, note e contatti spariscono per sempre; restano gli indirizzi delle sedi (servono ai documenti degli impianti) e lo storico dei consensi senza note. Non si annulla. Scelte e limiti nell'[ADR 0004](docs/adr/0004-anonimizzazione-clienti.md).

## Importazione da CSV

Clienti, sedi e impianti già presenti in un foglio Excel si importano da un file CSV, con una riga per impianto (ADR 0007). Il file di esempio con tutte le colonne si scarica dall'API (`GET /api/importazioni/modello`) o dal client, nella pagina Clienti.

- **Formato:** prima riga di intestazione, separatore punto e virgola, virgola o tabulazione, codifica UTF-8 oppure quella di Excel in italiano. I numeri si scrivono con la virgola, le date come gg/mm/aaaa.
- **Colonne obbligatorie:** `indirizzo`, `cap`, `comune`, `provincia`. Le altre sono facoltative, e i nomi si riconoscono anche con spazi o maiuscole (ad esempio "Ragione sociale", "Partita IVA").
- **Una riga, tre livelli:** cliente e sede si scrivono sempre; l'impianto solo se c'è il `tipo_impianto`, con il primo generatore se c'è il `tipo_generatore`. Tipi e combustibili si indicano con il codice o il nome della voce.
- **Doppioni:** un cliente già presente con lo stesso codice fiscale o partita IVA si usa senza modificarlo; una sede si riconosce da indirizzo, civico e CAP. Un impianto con un PDR attivo o un codice catasto già presenti si salta, con un avviso.
- **Tutto o niente:** `POST /api/importazioni/anteprima` fa tutto il lavoro e lo annulla, mostrando conteggi, errori e avvisi riga per riga; `POST /api/importazioni` scrive solo se il file non ha errori. Il file arriva multipart nel campo `file`, fino a 5 MB e 5.000 righe.
- **Permessi:** serve poter scrivere clienti e impianti su tutta l'azienda (Titolare, Amministrativo).
- **Consensi:** i clienti importati non hanno consensi privacy, che vanno registrati a parte.

## Promemoria email

I promemoria delle scadenze partono a mano (ADR 0007). Nella lista Scadenze si scelgono le righe, l'anteprima mostra chi riceve l'email e chi no, e l'invio parte solo con una conferma.

- **Destinatari:** il responsabile dell'impianto, altrimenti il proprietario, altrimenti il titolare della sede. Serve un'email del cliente e il consenso "promemoria delle scadenze" in corso; senza, la riga resta esclusa e l'anteprima dice perché.
- **Testo:** fisso, nei file di traduzione dei documenti. Dice cosa scade, per quale impianto e quando, con la firma dell'impresa e il motivo per cui il cliente riceve l'email. Si può aggiungere una nota, uguale per tutte le email dell'invio.
- **Traccia:** ogni email partita diventa un richiamo per email con esito "promemoria inviato", e la scadenza passa "in attesa".
- **Server di posta:** lo configura il Titolare nei dati aziendali (server SMTP, porta, STARTTLS o SSL, utente, password, mittente), con un'email di prova all'utente collegato. La password è cifrata dall'API e non si rilegge mai.
- **API:** `GET/PUT /api/azienda/posta`, `POST /api/azienda/posta/prova`, `POST /api/promemoria/anteprima` e `POST /api/promemoria` con `{ scadenze, nota }`. Invia chi gestisce le scadenze di tutta l'azienda.
- **In sviluppo:** `avvia.ps1` avvia anche Mailpit, un finto server di posta che non spedisce nulla. Nei dati aziendali usa server `posta`, porta `1025`, sicurezza "nessuna", e leggi le email su `http://localhost:8025`.

## Registro F-Gas

Apparecchiature con gas fluorurati, controlli delle perdite e comunicazioni alla Banca dati FGAS (ADR 0008, Reg. UE 2024/573 e DPR 146/2018).

- **Schermate:** nella scheda impianto la sezione "Registro F-Gas" con le apparecchiature dei generatori, la frequenza del controllo e le operazioni; nella scheda intervento "Registra operazione F-Gas"; la pagina "Banca dati F-Gas" con i dati da ricopiare sul portale e "Segna come comunicata"; i certificati nei dati aziendali. Il Tecnico registra a proprio nome sui suoi interventi e non vede la pagina della Banca dati.

- **Apparecchiatura:** gas e carica di un generatore (`PUT /api/impianti/{id}/generatori/{generatoreId}/fgas`), con ermetica ed etichettata, edificio residenziale, sistema di rilevamento, codice univoco e fattura. Il database calcola la CO2 equivalente e se, e ogni quanto, va controllata: soglie, frequenze ed esenzioni sono dati con la loro fonte.
- **Gas:** quelli puri con il GWP del regolamento, verificati; le miscele comuni (R410A, R407C, R404A) con il GWP calcolato dalla composizione, che resta da verificare sulla norma ISO 817.
- **Controllo delle perdite:** è un tipo di scadenza dell'impianto, con la data più vicina tra le sue apparecchiature soggette. Dopo una riparazione va rifatto entro un mese.
- **Registro:** `POST /api/fgas/operazioni` per installazione, controllo delle perdite, manutenzione, riparazione, recupero e smantellamento, con gas aggiunto e recuperato e riciclaggio. Ogni operazione appartiene a un intervento e porta i certificati del tecnico e dell'impresa in corso a quella data.
- **Certificati:** `GET/POST/PUT/DELETE /api/fgas/certificazioni`, gestiti dal Titolare. Un tecnico senza certificato in corso non si assegna a manutenzioni, riparazioni o installazioni di un impianto con apparecchiature F-Gas, e non registra operazioni.
- **Banca dati FGAS:** `GET /api/fgas/comunicazioni` dà, per ogni operazione da comunicare, i dati dell'art. 16 del DPR 146/2018 e il termine dei 30 giorni. Dopo l'inserimento sul portale, `POST /api/fgas/operazioni/{id}/comunicazione` la segna come comunicata, e da allora non si modifica più.

## Dichiarazione di conformità

Dichiarazione di conformità dell'impianto alla regola dell'arte, sul modello dell'allegato I del DM 37/08 (sostituito dal DM 19/05/2010). Scelte e fonti nell'[ADR 0009](docs/adr/0009-dichiarazione-di-conformita.md).

- **Perimetro:** impianti delle lettere c (riscaldamento e climatizzazione) ed e (gas) dell'art. 1. Le altre lettere sono nel catalogo ma non si usano.
- **Bozza:** nasce da un intervento completato o dalla scheda impianto, con committente, luogo e dati dell'impianto già compilati. La verifica del server distingue quello che blocca l'emissione da quello che va solo controllato.
- **Allegati:** elenco con presente sì/no e un PDF collegato. Bloccano sempre l'emissione la relazione con le tipologie dei materiali e il certificato dei requisiti tecnico-professionali. Progetto oppure schema bloccano per nuovo impianto, trasformazione e ampliamento. Il resto produce solo avvisi. Il certificato si carica una volta nei dati aziendali.
- **Emissione e firma:** all'emissione la dichiarazione prende il numero, per azienda e anno, senza buchi, e i dati stampati si fermano. Il PDF si scarica e si firma fuori dal gestionale. Quando si carica la copia firmata la dichiarazione non si modifica più; si può solo annullare, con un motivo.
- **Deposito:** quando serve il deposito allo sportello unico per l'edilizia (art. 11), il gestionale mostra il termine dei 30 giorni dalla fine dei lavori. "Segna il deposito" registra data e protocollo.
- **API:**
  - `/api/dichiarazioni`: catalogo, firmatari, elenco, dettaglio, PDF, creazione, modifica, allegati, emissione, firma, deposito, annullamento e documenti;
  - `/api/azienda/iscrizioni` e `/api/azienda/certificati-requisiti` per l'intestazione e il certificato.
- **Permessi:**
  - compilano Titolare e Responsabile tecnico, che sono anche gli unici a emettere, firmare e annullare;
  - l'Amministrativo e la Sola lettura consultano;
  - il Tecnico vede solo le dichiarazioni dei propri interventi.

## Client desktop

```
dotnet run --project src/Gestionale.Desktop
```

Alla prima apertura indica l'indirizzo del server (ad esempio `http://localhost:5225` in sviluppo) con "Cambia server". Il client parla solo con l'API, mai con il database.

- **Accesso:** email e password, poi il codice dell'app di autenticazione. Titolare e Amministratore di sistema configurano il secondo fattore al primo accesso (codice QR, chiave manuale, codici di recupero).
- **Sessione:** il token di accesso resta in memoria e si rinnova da solo; il token di rinnovo sta solo nel portachiavi del sistema (Windows Credential Manager, portachiavi di macOS), così riaprendo l'app nella stessa giornata non serve accedere di nuovo. Le preferenze non segrete (server, ultima email, tema) sono in `impostazioni.json` nella cartella dei dati dell'utente.
- **Anagrafiche:** elenco con ricerca, filtri e pagine; scheda con sedi, contatti e consensi; creazione e modifica con i messaggi d'errore dell'API; anonimizzazione per il Titolare, con una parola da scrivere per confermare. Importazione da CSV con anteprima, dalla pagina Clienti.
- **Impianti, interventi e scadenze:** scheda dell'impianto con generatori, catasto, documenti, interventi, scadenze e rapporti; calendario settimanale per tecnico; chiusura dell'intervento con righe, esito e, per una manutenzione, controllo di efficienza e bozza del rapporto.
- **Preventivi e listino:** elenco con filtri, editor con le voci del listino, PDF, conversione in intervento.
- **Rapporti di controllo:** elenco con il termine di trasmissione, scheda con il modulo del tracciato SIERT, errori sotto ogni campo, bollino, convalida, firma e annullamento.
- **Bollini e invii al SIERT:** registro dei bollini con i disponibili per tipo; preparazione del file di import, scarico, caricamento sul portale ed esiti del report.
- **Dichiarazioni di conformità:** elenco con i filtri e il deposito in scadenza; scheda con i campi del modello, gli allegati, la verifica, il PDF, la copia firmata, il deposito e l'annullamento. Si creano dalla scheda impianto o da un intervento completato.
- **Dati aziendali:** intestazione dei documenti e codice ditta SIERT, modificabili dal Titolare, con le iscrizioni per la dichiarazione di conformità e il certificato dei requisiti.
- **Tema:** chiaro, scuro o come il sistema, dal menu utente. I colori sono in `src/Gestionale.Desktop/Tema/Stili.axaml`, con le due varianti e contrasti almeno AA.
- **Testi:** tutti in `src/Gestionale.Desktop/Risorse/Testi.resx`.

## Build e test

```
dotnet build
dotnet test
```

I test di integrazione avviano un PostgreSQL usa e getta con Testcontainers, applicano le migrazioni, eseguono i test pgTAP di `db/tests` e provano l'API dall'accesso al database. Richiedono Docker con container Linux; senza Docker escludili:

```
dotnet test --filter-not-trait "Category=Integration"
```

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

## Sicurezza del database

- Tre ruoli: `app_owner` (migrazioni, proprietario degli oggetti), `app_api` (runtime, soggetto a RLS, senza `BYPASSRLS`), `app_chatbot` (sola lettura su viste dedicate).
- Ogni tabella con `azienda_id` ha una policy di Row-Level Security: l'API imposta `SET LOCAL app.azienda_id` all'inizio di ogni transazione.
- `sec.audit_log` è in sola aggiunta: UPDATE, DELETE e TRUNCATE sono negati da privilegi e trigger.

## Licenza

[MIT](LICENSE).

Il carattere Inter, incorporato nei documenti PDF generati dall'API, è distribuito con la SIL Open Font License 1.1: vedi [src/Gestionale.Infrastructure/Documenti/Caratteri/OFL-Inter.txt](src/Gestionale.Infrastructure/Documenti/Caratteri/OFL-Inter.txt). I PDF si generano con SkiaSharp (MIT); le scelte sono in [ADR 0005](docs/adr/0005-pdf-con-skiasharp.md).
