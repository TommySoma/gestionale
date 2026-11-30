# ADR 0010 – Rilascio dell'MVP prima del chatbot

- **Stato:** accettato
- **Data:** 30 novembre 2026
- **Riguarda:** piano di sviluppo, perimetro dell'MVP, M5 e M6

## Contesto

Con M4b (ADR 0007) l'MVP ha tutta la parte normativa: rapporti di controllo e bollini, registro F-Gas, dichiarazione di conformità. Il piano metteva ora M5 (chatbot base, 3 settimane) e poi M6 (rilascio, 2 settimane).

Il chatbot è pensato in locale con Ollama, sul server dell'azienda, opzionale e disattivabile. Così i dati dei clienti restano in azienda e il gestionale funziona senza internet. Questa scelta ha però dei costi:

- **Hardware.** Un mini PC senza scheda video fa girare male anche i modelli piccoli, e in italiano la qualità cala. Il piano lo indica già tra i rischi.
- **Installazione.** Ollama e i modelli pesano diversi gigabyte e rendono più complessa un'installazione che per una piccola impresa è già difficile.
- **Rischi nuovi.** Prompt injection dai documenti caricati, permessi da ereditare anche nel database, risposte su norme da citare con la fonte.

Intanto nessuno può provare il gestionale senza essere uno sviluppatore. Il server parte con Docker Compose, il client si compila da sorgente e non ci sono dati di esempio pronti. Per un progetto da portfolio, e per trovare un'impresa che lo provi, conta di più che sia provabile.

## Decisione

Decisione del 30/11/2026: **il rilascio viene prima del chatbot**, che esce dall'MVP e passa alla Fase 2.

1. **M6, rilascio dell'MVP,** viene subito dopo M4b. Mantiene il numero, come in ADR 0007, così ADR e documenti non vanno rinumerati. Ai criteri di uscita già previsti (installazione pulita su Windows e macOS, ripristino da backup verificato, README e demo) si aggiunge che **il gestionale si deve poter provare senza installare il server**:
   - **demo pubblica:** un server di prova raggiungibile da internet con un'azienda fittizia già piena di dati, a cui ci si collega con il client installato;
   - **demo locale:** un solo comando che avvia server e dati di esempio, per chi ha già Docker;
   - **installer** del client per Windows e macOS con Velopack, senza firma a pagamento, con le istruzioni per superare gli avvisi del sistema operativo.
2. **M5, chatbot,** diventa il primo pezzo della Fase 2, insieme alla ricerca nei manuali tecnici che usa la stessa infrastruttura (pgvector, embeddings). Mantiene il numero.
3. **Fornitore dell'AI.** Il codice parlerà con un'interfaccia comune (`Microsoft.Extensions.AI`, licenza MIT), così il fornitore si sceglie nella configurazione:
   - **locale con Ollama**, la scelta predefinita;
   - **in cloud**, solo se il Titolare la attiva in modo esplicito, con l'informativa e il contratto sul trattamento dei dati del fornitore.

   L'AI resta disattivata finché qualcuno non la accende. Modello, fornitori ammessi, funzioni consentite e viste `v_chatbot_*` si decidono con un ADR all'inizio di M5.
4. Le regole di sicurezza del chatbot nel piano restano tutte valide: elenco chiuso di funzioni, permessi dell'utente ereditati anche nel database, conferma per ogni modifica, contenuto dei documenti trattato come dato e mai come istruzione, audit di domande e risposte.

## Conseguenze

- L'MVP passa da circa 24 a circa 21 settimane e i primi utenti possono provarlo prima. La Fase 2 cresce di 3 settimane, quindi la fine di Fase 2 e Fase 3 non cambia.
- Il ruolo del database `app_chatbot` e le regole del chatbot restano nel piano e in CLAUDE.md, ma nessuna vista `v_chatbot_*` si scrive prima di M5.
- Un fornitore in cloud contraddice l'obiettivo di tenere i dati in azienda. Per questo è facoltativo, va attivato dal Titolare e il gestionale deve dire chiaramente quando una domanda esce dall'azienda.
- La demo pubblica espone un'API su internet. Vanno decisi in M6:
  - dove ospitarla e con quale costo;
  - come riportare i dati allo stato iniziale a intervalli regolari;
  - quali account di prova pubblicare: il Titolare ha il secondo fattore obbligatorio, quindi la demo userà ruoli senza TOTP oppure un segreto TOTP pubblicato apposta;
  - come limitare l'abuso, ad esempio con limiti di richieste e senza invio di email.

  I dati restano sempre fittizi.
- Restano per la Fase 3 l'installazione guidata del server, gli aggiornamenti con rollback e la firma degli installer.
