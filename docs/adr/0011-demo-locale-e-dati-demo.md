# ADR 0011 – Demo locale e dati demo

- **Stato:** accettato
- **Data:** 1 dicembre 2026
- **Riguarda:** M6 (ADR 0010), nuovo progetto `Gestionale.Demo`

## Contesto

L'ADR 0010 mette tra i criteri di uscita di M6 una demo pubblica: un server raggiungibile da internet con un'azienda fittizia piena di dati. Lasciava aperti quattro punti: dove ospitarla e con quale costo, come riportare i dati allo stato iniziale, quali account di prova pubblicare e come limitare l'abuso.

Una demo pubblica è un'API esposta su internet da tenere aggiornata e sorvegliata, con un costo mensile. Chi ha Docker può già provare il gestionale in locale, e con l'installer del client basta puntarlo a quel server. Per un progetto da portfolio la demo locale con un solo comando copre quasi tutto.

Per entrambe le demo servono dati che facciano vedere il gestionale al lavoro: interventi nel calendario, scadenze in arrivo e scadute nella pagina Oggi, preventivi in attesa, rapporti, bollini, registro F-Gas e dichiarazioni. Il Titolare ha il secondo fattore obbligatorio, quindi chi prova la demo deve poterlo superare.

## Decisione

Decisione dell'1/12/2026:

1. **La demo pubblica è rimandata.** Si farà quando ci sarà un server su cui ospitarla. Fino ad allora M6 ha la demo locale, l'installer, il backup e la documentazione. Le domande dell'ADR 0010 su ospitalità, ripristino periodico e limiti all'abuso restano aperte per quel momento.
2. **I dati demo li carica un programma,** `Gestionale.Demo`, che usa i servizi dell'applicazione e non scrive SQL a mano. Valgono così le stesse validazioni, la numerazione senza buchi, i trigger e l'audit dell'uso normale, e i dati non si disallineano quando lo schema cambia. Il programma:
   - parte solo su un database appena migrato e senza aziende: su un database già inizializzato si ferma senza toccare nulla;
   - si collega come `app_api`, quindi sotto Row-Level Security, e ha bisogno della chiave di cifratura dei secondi fattori dell'API;
   - crea un'azienda fittizia toscana, gli utenti di tutti i ruoli, clienti, sedi, impianti, listino, interventi chiusi e pianificati, scadenze, preventivi, bollini, rapporti in bozza, certificati e registro F-Gas, una dichiarazione di conformità in bozza;
   - calcola le date a partire dal giorno in cui gira, così la pagina Oggi ha sempre qualcosa da mostrare.
3. **Account demo.** Tutti gli utenti demo hanno la stessa password pubblicata nel README. Il Titolare, che è anche Amministratore di sistema, ha il secondo fattore già attivo con un **segreto TOTP pubblicato** nel README: chi prova la demo lo aggiunge alla propria app di autenticazione. Le regole di sicurezza non cambiano: il TOTP resta obbligatorio, il segreto resta cifrato nel database.
4. **Mai in produzione.** Password e segreto sono pubblici: il programma va usato solo su database di prova. Lo dicono il README, il messaggio del programma e il nome dell'azienda, che contiene "(demo)".
5. La futura demo pubblica userà lo stesso programma.

## Conseguenze

- Il criterio di uscita di M6 diventa: installazione pulita su Windows e macOS contro un server di prova, ripristino da backup verificato, README e demo locale pronti. La demo pubblica esce da M6.
- Un test di integrazione carica i dati demo su un database vuoto e poi accede all'API come Titolare con il codice TOTP calcolato dal segreto pubblico: se un servizio cambia e il caricamento si rompe, la CI lo segnala.
- Gli interventi chiusi dal programma hanno come data di chiusura il momento del caricamento, perché la chiusura la registra il database. Le finestre di pianificazione sono invece nel passato o nel futuro, e le date delle scadenze si spostano con la correzione manuale prevista dall'applicazione.
- I valori normativi restano quelli delle voci di prova (`da_verificare`): i dati demo non aggiungono regole.
