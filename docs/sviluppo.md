# Sviluppo

Come avviare il gestionale dal codice sorgente, configurare l'API e far girare i test. Per provarlo senza compilare nulla basta la [demo locale](../README.md#demo-locale).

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

## Build e test

```
dotnet build
dotnet test
```

I test di integrazione avviano un PostgreSQL usa e getta con Testcontainers, applicano le migrazioni, eseguono i test pgTAP di `db/tests` e provano l'API dall'accesso al database. Richiedono Docker con container Linux; senza Docker escludili:

```
dotnet test --filter-not-trait "Category=Integration"
```

## Client desktop dal codice

```
dotnet run --project src/Gestionale.Desktop
```

Alla prima apertura indica l'indirizzo del server con "Cambia server" (`http://localhost:5225` in sviluppo). Le preferenze non segrete (server, ultima email, tema) sono in `impostazioni.json` nella cartella dei dati dell'utente; il token di rinnovo sta solo nel portachiavi del sistema. I colori sono in `src/Gestionale.Desktop/Tema/Stili.axaml`, con le due varianti e contrasti almeno AA; i testi in `src/Gestionale.Desktop/Risorse/Testi.resx`.

I test headless del client disegnano le schermate in chiaro e in scuro: la CI le pubblica come artefatti `schermate-<sistema>` a ogni pull request.
