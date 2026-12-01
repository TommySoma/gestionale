# ADR 0007 – Milestone M4b prima del chatbot

- **Stato:** realizzato (30/11/2026)
- **Data:** 27 novembre 2026
- **Riguarda:** piano di sviluppo, perimetro dell'MVP

## Contesto

Il piano mette nell'MVP dodici aree. Al termine di M4 quattro di queste non avevano una milestone:

- **Registro F-Gas e dichiarazione di conformità.** Erano in M4 e il 26/11/2026 sono passate "a una milestone successiva" (ADR 0006), senza dire quale.
- **Importazione da Excel/CSV di clienti e impianti, promemoria email con le scadenze.** Non erano mai state assegnate a una milestone.

M5 (chatbot base) e M6 (rilascio dell'MVP) non le comprendono. Senza una decisione, l'MVP sarebbe uscito senza due aree normative e senza due funzioni che servono a chi inizia a usarlo con dati veri.

## Decisione

Decisione del 27/11/2026: le quattro funzioni formano la milestone **M4b**, prima di M5. M5 e M6 restano con lo stesso numero e lo stesso contenuto, così piano, ADR e CLAUDE.md non vanno rinumerati.

Ordine dentro M4b:

1. **Importazione** di clienti, sedi e impianti da CSV. L'Excel viene dopo una scelta della libreria con controllo della licenza: le candidate sono ClosedXML ed ExcelDataReader, entrambe MIT, da verificare prima di aggiungerle. Prima di scrivere qualcosa l'importazione mostra un'anteprima con gli errori riga per riga; i doppioni si riconoscono con le regole già presenti (partita IVA, PDR, indirizzo).
2. **Promemoria email** delle scadenze, con SMTP configurato dal Titolare e credenziali cifrate (`parametri_azienda`). Si inviano solo ai clienti con il consenso `promemoria_scadenze` in corso. Ogni invio resta registrato, legato alla scadenza come un richiamo.
3. **Registro F-Gas.** Prima di scrivere lo schema vanno verificati sui testi ufficiali frequenze e soglie dei controlli perdite (Reg. UE 2024/573, DPR 146/2018) e i dati per la banca dati F-Gas.
4. **Dichiarazione di conformità.** Prima di scrivere lo schema vanno verificati gli allegati obbligatori (DM 37/08). La bozza è guidata, la numerazione è per azienda e anno, e dopo la firma la dichiarazione non si modifica; la firma resta esterna.

Importazione e promemoria vengono prima perché non dipendono da regole normative da verificare: intanto si leggono i testi per F-Gas e dichiarazione di conformità.

## Conseguenze

- L'MVP passa da circa 20 a circa 24 settimane stimate; le date del piano slittano di quattro settimane da M5 in poi.
- Il chatbot arriva dopo: può già interrogare anche F-Gas, dichiarazioni e promemoria, con le sue funzioni predefinite.
- Le regole normative di F-Gas e dichiarazione di conformità saranno dati con `valido_dal` e `valido_al`, come cadenze e bollini. Finché non sono verificate restano voci `da_verificare`, mai valori inventati.

## Realizzato

- **Importazione** (PR 34, 27/11/2026): un file con una riga per impianto; i clienti già presenti si usano senza modificarli; tutto o niente. L'anteprima fa l'importazione vera in una transazione e la annulla.
- **Promemoria email** (28/11/2026, migrazione 0014). Scelte dell'utente: invio a mano dalla lista delle scadenze con anteprima; testo fisso con una nota facoltativa; Mailpit (MIT) nel compose per le prove in sviluppo. I parametri stanno in `sec.parametri_posta` (non in un generico `parametri_azienda`), con la password cifrata dall'API come i segreti TOTP. L'invio usa MailKit (MIT). Ogni email partita diventa un richiamo con esito `promemoria_inviato`, solo per email. L'invio automatico resta possibile in seguito.
- **Registro F-Gas** (28/11/2026, migrazione 0015): decisioni e fonti nell'ADR 0008. Prima il server con l'API (PR 36), poi le schermate (PR 37, 29/11/2026): registro nella scheda impianto, operazioni registrate dalla scheda intervento, pagina della Banca dati F-Gas per l'ufficio, certificati nei dati aziendali.
- **Dichiarazione di conformità** (30/11/2026, migrazione 0016): decisioni e fonti nell'ADR 0009. Server, API e PDF nella PR 38; schermate nella PR 39: elenco, scheda con allegati e verifica, copia firmata, deposito, collegamenti da impianto e intervento, iscrizioni e certificato dei requisiti nei dati aziendali. Con questa M4b è completa. La prossima milestone è M6, il rilascio: il chatbot (M5) è passato alla Fase 2 con l'ADR 0010.
