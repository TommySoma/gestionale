# Installazione di un server di prova

Questa guida prepara un server **di prova** con un'azienda vuota: database, migrazioni e API in Docker, a cui si collegano i client installati da [installazione-client.md](installazione-client.md). Per provare il gestionale con dati già pronti basta la [demo locale](../README.md#demo-locale).

Il pacchetto per il server di un cliente vero (installazione guidata, HTTPS, aggiornamenti con ritorno alla versione precedente) arriva in Fase 3. Fino ad allora questa configurazione non va usata con dati reali.

## Cosa serve

- Un computer Linux, Windows o macOS con Docker (Docker Desktop su Windows e macOS) e git.
- Circa 2 GB liberi per le immagini e il database.
- Sui computer dei client: il programma installato e, se il server è un altro computer, un client SSH (Windows 11 e macOS lo hanno già).

## 1. Codice e configurazione

```
git clone https://github.com/TommySoma/gestionale.git
cd gestionale
cp deploy/.env.example deploy/.env
```

In `deploy/.env` sostituisci tutti i valori di esempio:

| Variabile | Contenuto |
| --- | --- |
| `POSTGRES_PASSWORD`, `APP_OWNER_PASSWORD`, `APP_API_PASSWORD`, `APP_CHATBOT_PASSWORD` | Password diverse e lunghe. Valgono solo al primo avvio, quando il volume del database è vuoto |
| `API_CHIAVE_FIRMA` | Chiave dei token, 32 byte casuali in Base64 |
| `API_CHIAVE_CIFRATURA_MFA` | Chiave dei segreti TOTP, 32 byte casuali in Base64. Se cambia, i secondi fattori configurati non si leggono più |
| `API_TOKEN_INSTALLAZIONE` | Un valore casuale per il primo avvio; dopo va svuotato |

Le chiavi casuali si generano così:

```
openssl rand -base64 32
```

Su Windows si può usare `scripts/sviluppo/avvia.ps1`, che crea `deploy/.env` con valori casuali e avvia tutto. Il file `deploy/.env` resta solo sul server: non va nel repository e va conservato a parte insieme ai backup.

## 2. Avvio

```
docker compose -f deploy/docker-compose.yml up -d --wait db
docker compose -f deploy/docker-compose.yml --profile api build migrazioni
docker compose -f deploy/docker-compose.yml --profile api run --rm migrazioni
docker compose -f deploy/docker-compose.yml --profile api up -d api
```

Il primo comando crea il database e i tre ruoli (`app_owner`, `app_api`, `app_chatbot`); il secondo compila l'immagine di API e migrazioni (qualche minuto la prima volta), il terzo applica le migrazioni e il quarto avvia l'API su `http://localhost:5225`. Per provare i promemoria email senza spedirli davvero, `docker compose -f deploy/docker-compose.yml --profile api up -d posta` avvia Mailpit: nei dati aziendali server `posta`, porta `1025`, sicurezza "nessuna", e le email si leggono su `http://localhost:8025`.

Per controllare che l'API risponda:

```
curl http://localhost:5225/api/installazione
```

La risposta `{"daInizializzare":true}` vuol dire che manca il primo avvio.

## 3. Primo avvio: azienda e Titolare

Si fa una volta sola. Su Windows c'è `scripts/sviluppo/primo-avvio.ps1`, che chiede i dati nel terminale. Altrove, con il token di `deploy/.env`:

```
curl -X POST http://localhost:5225/api/installazione \
  -H "Content-Type: application/json" \
  -H "X-Token-Installazione: <token>" \
  -d '{"ragioneSociale":"Termoidraulica di prova (fittizia)","regione":"toscana",
       "titolare":{"email":"titolare@prova.example","nome":"Mario","cognome":"Rossi","password":"<almeno 12 caratteri>"}}'
```

Senza il campo `amministratore` il Titolare è anche Amministratore di sistema. Poi:

1. svuota `API_TOKEN_INSTALLAZIONE` in `deploy/.env` e riavvia l'API (`docker compose -f deploy/docker-compose.yml --profile api up -d api`);
2. apri il client, scegli "Cambia server" e indica `http://localhost:5225`;
3. accedi con il Titolare e configura il secondo fattore con un'app di autenticazione; conserva i codici di recupero;
4. dai **Dati aziendali** completa intestazione, codice ditta SIERT, iscrizioni e, se serve, il server di posta; poi crea gli altri utenti.

## 4. Client su altri computer

In questa versione l'API ascolta solo sul server stesso (`127.0.0.1` e `::1`), e non per caso: senza HTTPS password e token viaggerebbero in chiaro sulla rete. Per collegare un client da un altro computer si apre un tunnel SSH verso il server, che cifra il traffico:

```
ssh -N -L 5225:localhost:5225 utente@indirizzo-del-server
```

Finché il tunnel è aperto, il client sull'altro computer usa anch'esso `http://localhost:5225`. HTTPS con Caddy e l'accesso diretto dalla rete locale arrivano con il pacchetto per il server.

## 5. Backup

Gli script in `deploy/backup` salvano database, documenti e somme di controllo in un archivio cifrato; il ripristino è descritto nel [README](../README.md#backup-e-ripristino). Su un server Linux si pianifica ogni notte con cron, per esempio alle 2:30:

```
30 2 * * * cd /percorso/gestionale && GESTIONALE_BACKUP_PASSPHRASE='una frase lunga' deploy/backup/backup.sh -f deploy/docker-compose.yml /percorso/dei/backup >> /var/log/gestionale-backup.log 2>&1
```

La passphrase si può tenere in un file leggibile solo dall'utente di cron invece che nella riga. Una copia degli archivi va su un secondo supporto, e almeno una volta va provato il ripristino su un computer diverso.

## Aggiornare

```
git pull
docker compose -f deploy/docker-compose.yml --profile api build migrazioni
docker compose -f deploy/docker-compose.yml --profile api run --rm migrazioni
docker compose -f deploy/docker-compose.yml --profile api up -d api
```

Prima di aggiornare fai un backup: le migrazioni non si annullano. I client si aggiornano dalla pagina dei rilasci, come descritto in [installazione-client.md](installazione-client.md).

## Fermare e rimuovere

```
docker compose -f deploy/docker-compose.yml --profile api down
```

Aggiungendo `-v` si cancella anche il database, per sempre: fallo solo dopo un backup verificato.

## Avvertenza

Il software è un supporto alla compilazione: i documenti generati vanno controllati sui testi ufficiali, e la firma e la responsabilità restano a chi firma. Vedi l'avvertenza nel [README](../README.md#avvertenza).
