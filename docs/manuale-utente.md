# Manuale utente

Una guida breve al lavoro di tutti i giorni nel client desktop. Per installare il programma vedi [installazione-client.md](installazione-client.md); per provarlo con dati già pronti, la [demo locale](../README.md#demo-locale).

Il gestionale aiuta a compilare e a non dimenticare: i documenti che produce vanno sempre controllati prima della firma e dell'invio, e la responsabilità resta a chi firma.

## Primo accesso

1. Alla prima apertura scegli **Cambia server** e scrivi l'indirizzo che ti ha dato chi gestisce il server (per la demo `http://localhost:5225`).
2. Accedi con email e password. Se il tuo ruolo lo richiede, inserisci il codice a sei cifre dell'app di autenticazione.
3. Titolare e Amministratore di sistema, al primo accesso, configurano il secondo fattore: inquadrano il codice QR con l'app (Google Authenticator, Microsoft Authenticator, Aegis e simili) e conservano i **codici di recupero** in un posto sicuro.

Riaprendo il programma nella stessa giornata non serve accedere di nuovo. Dal menu utente, in alto a destra, si apre **Aspetto**, dove si sceglie la modalità (chiara, scura o come il sistema) e una delle cinque palette di colori (Blu notte, Petrolio, Grafite, Bosco, Bordeaux): le scelte valgono subito e restano sul computer. Dallo stesso menu si esce.

## Cosa vede ciascuno

| Ruolo | In breve |
| --- | --- |
| Titolare | Tutto, compresi utenti, dati aziendali, certificati F-Gas e server di posta |
| Amministrativo | Clienti, impianti, interventi, scadenze, preventivi, rapporti e invii al SIERT |
| Responsabile tecnico | Il lavoro tecnico di tutta l'azienda; compila, emette e firma le dichiarazioni di conformità |
| Tecnico | Solo i propri interventi, gli impianti di quegli interventi e le loro scadenze; non vede i preventivi |
| Sola lettura | Consulta senza modificare |
| Amministratore di sistema | Utenti e configurazione, non i dati di business |

La barra laterale mostra solo le pagine che il ruolo può aprire.

## La giornata: pagina Oggi

È la pagina iniziale. In alto ci sono i numeri chiave (interventi di oggi, scadenze già passate, rapporti da trasmettere, preventivi in attesa): ognuno apre la sua lista. Sotto ci sono gli **interventi di oggi** con il loro stato e le **scadenze** scadute o entro sette giorni. Ogni riga apre la sua scheda.

## Ricerca

La casella in cima alla finestra cerca insieme clienti, impianti e preventivi, secondo ciò che il ruolo può vedere (il Tecnico, per esempio, solo i propri impianti). Bastano due caratteri: Invio apre il primo risultato, Esc svuota la casella.

![Pagina Oggi](immagini/oggi.png)

## Clienti e impianti

- **Clienti:** elenco con ricerca per nome, codice fiscale o partita IVA. La scheda raccoglie sedi, contatti, consensi privacy, impianti e preventivi. Codice fiscale e partita IVA vengono controllati mentre li scrivi.
- **Importazione da CSV:** dalla pagina Clienti si scarica il file di esempio, lo si compila (anche da Excel) e lo si carica. L'anteprima mostra cosa verrebbe creato ed eventuali errori riga per riga; finché c'è un errore non si scrive nulla.
- **Impianti:** la scheda mostra generatori, riferimenti al catasto regionale, documenti e foto, interventi, scadenze, rapporti di controllo e registro F-Gas. In alto c'è sempre la prossima azione da fare.
- **Privacy:** quando un cliente chiede la cancellazione, il Titolare lo **anonimizza** dalla scheda. Non si torna indietro: il programma chiede di scrivere una parola per confermare.

Se un collega ha modificato lo stesso dato mentre lo stavi cambiando, il programma non sovrascrive: ricarica la scheda e riprova.

## Interventi

- **Calendario:** settimana o giorno, una riga per tecnico. Si trascina un intervento per spostarlo o riassegnarlo; quelli ancora senza data stanno nella colonna **Da pianificare**.
- **Nuovo intervento:** dal calendario, dalla scheda impianto o da un preventivo accettato. Il numero si assegna da solo, senza buchi.
- **Chiusura:** il tecnico indica esito, materiali e ore. Chiudendo una manutenzione si può segnare anche il **controllo di efficienza**: il programma prepara la bozza del rapporto di controllo sul modello e sul generatore scelti.
- **Rapportino:** dalla scheda dell'intervento si scarica il PDF.

![Calendario in tema scuro](immagini/calendario-scuro.png)

## Scadenze e richiami

La pagina **Scadenze** elenca manutenzioni, controlli di efficienza e controlli delle perdite F-Gas scaduti o in arrivo, i più urgenti in cima. Per ogni riga:

- **Registra richiamo:** telefonata, email o appuntamento, con l'esito e la data in cui risentire il cliente; un appuntamento si collega a un intervento.
- **Correggi:** sposta la data quando quella calcolata non è giusta.
- **Invia promemoria:** scegli le righe e il programma mostra chi riceverà l'email e chi no (manca l'email o il consenso). L'invio parte solo dopo la conferma.

Una scadenza si chiude da sola quando si completa l'intervento che la risolve.

![Scadenze da richiamare](immagini/scadenze.png)

## Preventivi e listino

- **Listino:** voci con codice e prezzo; un nuovo prezzo non cancella quello vecchio, che resta nello storico.
- **Preventivi:** si compongono con le voci del listino o righe libere. In bozza si modificano e si scaricano in PDF; all'emissione prendono il numero. Un preventivo accettato genera l'intervento.

## Rapporti di controllo e SIERT (Toscana)

- **Rapporti di controllo:** l'elenco mostra il termine di trasmissione. La scheda è il modulo del tracciato SIERT, con gli errori sotto ogni campo. Si assegna il bollino, si convalida e si firma; un rapporto firmato non si modifica più, si può solo annullare.
- **Bollini:** registro dei bollini acquistati, con quelli ancora disponibili per tipo.
- **Invii al SIERT:** il programma prepara il file di import massivo con i rapporti firmati. Lo scarichi, lo carichi sul portale SIERT e poi registri l'esito del report.

## Registro F-Gas

Nella scheda impianto, la sezione **Registro F-Gas** indica gas e carica di ogni apparecchiatura; il programma calcola la CO2 equivalente e ogni quanto va controllata. Dalla scheda intervento, **Registra operazione F-Gas** annota controlli, riparazioni, recuperi e smantellamenti. Un tecnico senza certificato F-Gas in corso non viene assegnato a questi impianti. La pagina **Banca dati F-Gas** mostra i dati da ricopiare sul portale entro 30 giorni; dopo l'inserimento si segna come comunicata.

## Dichiarazione di conformità

Si crea dalla scheda impianto o da un intervento completato, con committente e impianto già compilati. Il riquadro **Prima di emettere** elenca quello che manca, come gli allegati obbligatori; **Da controllare** quello che conviene rivedere. All'emissione prende il numero; il PDF si scarica e si firma fuori dal programma. Caricata la copia firmata non si modifica più. Se va depositata allo sportello unico, il programma ricorda il termine dei 30 giorni e con **Segna il deposito** si registrano data e protocollo.

![Bozza di dichiarazione di conformità](immagini/dichiarazione.png)

## Dati aziendali

Il Titolare compila l'intestazione dei documenti, il codice ditta SIERT, le iscrizioni e il certificato dei requisiti per la dichiarazione di conformità, i certificati F-Gas e il server di posta per i promemoria, con un'email di prova.

## Se qualcosa non va

- **Codice a sei cifre rifiutato:** controlla che l'ora del computer e del telefono sia giusta; in alternativa usa un codice di recupero.
- **Account bloccato:** dopo cinque errori l'accesso si blocca per qualche minuto, poi riprova.
- **Il server non risponde:** verifica l'indirizzo con **Cambia server** e chiedi a chi gestisce il server se l'API è accesa.
