# ADR 0009 – Dichiarazione di conformità

- **Stato:** accettato
- **Data:** 30 novembre 2026
- **Riguarda:** M4b (ADR 0007), migrazione 0016

## Contesto

Fonti lette il 29 e il 30/11/2026, nel testo vigente su Normattiva:

| Fonte | Cosa dice |
| --- | --- |
| [DM 37/08](https://www.normattiva.it/uri-res/N2Ls?urn:nir:ministero.sviluppo.economico:decreto:2008-01-22;37), art. 1, comma 2 | Sette tipi di impianto, lettere da a) a g). Per questo gestionale contano la c) (riscaldamento, climatizzazione, condizionamento e refrigerazione, con evacuazione dei fumi e ventilazione) e la e) (distribuzione e utilizzazione del gas) |
| Stesso decreto, art. 5, comma 1 | Installazione, trasformazione e ampliamento degli impianti delle lettere a), b), c), d), e) e g) richiedono un progetto. Lo redige un professionista nei casi del comma 2 (per la c: canne fumarie collettive ramificate o climatizzazione da 40.000 frigorie/ora; per la e: gas oltre 50 kW o canne collettive ramificate), altrimenti il responsabile tecnico dell'impresa |
| Stesso decreto, art. 7 | La dichiarazione si rilascia al committente alla fine dei lavori, dopo le verifiche. La relazione con le tipologie dei materiali e il progetto ne sono parte integrante. Se il progetto è del responsabile tecnico, basta almeno lo schema dell'impianto (comma 2) |
| Stesso decreto, art. 8 | Il committente consegna copia della dichiarazione, senza gli allegati obbligatori, al distributore entro 30 giorni dalla nuova fornitura |
| Stesso decreto, art. 11 | Per un nuovo impianto o un rifacimento in un edificio con agibilità, l'impresa deposita dichiarazione e progetto allo sportello unico per l'edilizia entro 30 giorni dalla fine dei lavori |
| [DM 19/05/2010](https://www.gazzettaufficiale.it/eli/id/2010/07/13/10A08437/sg), art. 1 e allegato I | Sostituisce per intero i modelli del 2008. Il modello dell'impresa installatrice chiede: iscrizione al registro delle imprese o all'albo delle imprese artigiane, descrizione dell'impianto, tipologia dei lavori (nuovo impianto, trasformazione, ampliamento, manutenzione straordinaria, altro), per il gas il tipo di gas, committente, luogo, proprietario, uso dell'edificio, le quattro dichiarazioni sulla regola dell'arte, sei allegati obbligatori e gli allegati facoltativi, le firme del responsabile tecnico e del dichiarante |

## Decisione

Scelte dell'utente del 29 e del 30/11/2026:

1. **Bozza da un intervento.** La dichiarazione nasce da un intervento completato dell'impianto (non da un sopralluogo), con committente, proprietario, luogo, fine dei lavori, descrizione e relazione dei materiali già compilati. Si crea anche dalla scheda impianto, senza intervento.
2. **Solo lettere c) ed e).** Le altre lettere dell'art. 1 sono nei dati, ma il programma non le compila.
3. **Allegati come elenco.** Ogni allegato del modello è una riga con "presente sì o no" e, se c'è, un PDF dell'impianto, della dichiarazione o, per il certificato dei requisiti, dell'azienda. Il certificato dei requisiti si carica una volta nei dati aziendali e si collega da solo alle nuove bozze. La relazione dei materiali parte dalle righe di materiale dell'intervento e si stampa nel PDF.
4. **Allegati che bloccano l'emissione** (30/11/2026): sempre la relazione dei materiali e il certificato dei requisiti; il progetto, o almeno lo schema dell'impianto, per nuovo impianto, trasformazione e ampliamento. Gli altri allegati obbligatori (dichiarazioni precedenti, attestazione per materiali non normalizzati) servono solo se ricorre il caso, e compaiono come avviso.
5. **Numero all'emissione.** La bozza non ha numero e si elimina; l'emissione assegna il numero per azienda e anno e blocca i dati, con una copia di impresa, committente, luogo e firmatari com'erano in quel momento. Da lì la dichiarazione si annulla con un motivo, non si cancella.
6. **Firma esterna.** Dopo l'emissione si stampa, si firma a mano e si carica il PDF firmato: la dichiarazione passa a firmata e quel file non si elimina più.
7. **Deposito allo sportello unico.** Per un nuovo impianto il deposito è proposto, per un rifacimento lo segna chi compila; il termine è la fine dei lavori più 30 giorni e "segna depositata" registra data e protocollo, una volta sola.

Controlli bloccanti oltre agli allegati: dati e iscrizione dell'impresa, descrizione dell'impianto, tipo di gas per la lettera e), committente, proprietario, uso dell'edificio, fine dei lavori, controllo dell'impianto con esito positivo, chi ha redatto il progetto se lo si dichiara rispettato, la norma seguita se la si dichiara seguita. Il dichiarante deve avere il ruolo di titolare e il responsabile tecnico il suo ruolo; possono essere la stessa persona se ha entrambi i ruoli.

Ambiti, tipologie, usi dell'edificio, tipi di gas e allegati sono dati in `norma.dico_*` con `valido_dal` e la fonte, come cadenze e bollini.

## Conseguenze

- I permessi ci sono dalla migrazione 0001: `dichiarazioni_conformita.scrittura` compila, `dichiarazioni_conformita.firma` emette, registra la firma e annulla; il Tecnico legge solo quelle dei propri interventi, con il controllo nell'API.
- I dati aziendali crescono di settore, telefono e iscrizioni (registro delle imprese con la camera di commercio, albo delle imprese artigiane con la provincia), modificabili come il resto solo dal Titolare.
- I documenti si collegano anche all'azienda (solo il certificato dei requisiti) e alle dichiarazioni (la copia firmata e altri PDF).
- La consegna al distributore (art. 8) spetta al committente: il programma non la segue.
- Non gestiti: Allegato II (uffici tecnici interni), dichiarazione di rispondenza (art. 7, comma 6), altre lettere dell'art. 1, invio telematico.
