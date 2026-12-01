# Funzioni e API

Riferimento delle API per area, con le regole che valgono anche nel client. Le schermate sono descritte nel [manuale utente](manuale-utente.md); le scelte di progetto negli [ADR](adr/).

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

**Anonimizzazione (GDPR).** Quando un cliente chiede la cancellazione dei propri dati, il Titolare lo anonimizza con `POST /api/clienti/{id}/anonimizzazione?versione=N`: nominativo, codici fiscali, PEC, note e contatti spariscono per sempre; restano gli indirizzi delle sedi (servono ai documenti degli impianti) e lo storico dei consensi senza note. Non si annulla. Scelte e limiti nell'[ADR 0004](adr/0004-anonimizzazione-clienti.md).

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

Dichiarazione di conformità dell'impianto alla regola dell'arte, sul modello dell'allegato I del DM 37/08 (sostituito dal DM 19/05/2010). Scelte e fonti nell'[ADR 0009](adr/0009-dichiarazione-di-conformita.md).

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

