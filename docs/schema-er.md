# Schema del database

Le tabelle principali e i loro legami, ricavati dalle migrazioni in `db/migrations` (0001-0016). Per non affollare il disegno mancano:

- le colonne comuni a ogni tabella di business: `azienda_id` (con la Row-Level Security), `creato_il`, `creato_da`, `modificato_il`, `modificato_da`, `versione`;
- i legami con `sec.aziende` e `sec.utenti` (tecnico, firmatari, autore delle modifiche);
- le tabelle di sola consultazione dello schema `norma` e di `impianti` (tipi di impianto e di generatore, combustibili, regole di cadenza, tipi di bollino, gas fluorurati, voci della dichiarazione di conformità), descritte più sotto.

```mermaid
erDiagram
    clienti ||--o{ sedi : "ha"
    clienti ||--o{ contatti : "ha"
    clienti ||--o{ consensi_privacy : "dà"
    sedi ||--o{ impianti : "ospita"
    clienti ||--o{ impianti : "responsabile"
    impianti ||--o{ generatori : "comprende"
    impianti ||--o{ riferimenti_catasto : "è nel catasto"
    generatori ||--o| apparecchiature_fgas : "contiene gas"
    impianti ||--o{ interventi : "riceve"
    interventi ||--o{ interventi_righe : "materiali e ore"
    interventi ||--o{ interventi_fgas : "registro F-Gas"
    apparecchiature_fgas ||--o{ interventi_fgas : "operazioni"
    impianti ||--o{ scadenze : "ha"
    scadenze ||--o{ richiami : "richiamata"
    interventi |o--o{ scadenze : "chiude"
    clienti ||--o{ preventivi : "riceve"
    preventivi ||--o{ preventivi_righe : "voci"
    listino_voci ||--o{ listino_prezzi : "storico prezzi"
    listino_voci |o--o{ preventivi_righe : "dal listino"
    preventivi |o--o| interventi : "genera"
    impianti ||--o{ rapporti_controllo : "controllato"
    interventi |o--o{ rapporti_controllo : "nasce da"
    bollini |o--o| rapporti_controllo : "applicato a"
    invii_catasto ||--o{ invii_rapporti : "contiene"
    rapporti_controllo ||--o{ invii_rapporti : "inviato in"
    impianti ||--o{ dichiarazioni_conformita : "dichiarato"
    interventi |o--o{ dichiarazioni_conformita : "dai lavori di"
    dichiarazioni_conformita ||--o{ dico_allegati : "allegati"
    impianti ||..o{ documenti : "foto e documenti, per entita_id"
```

## Schemi

| Schema | Contenuto |
| --- | --- |
| `sec` | Aziende, utenti, ruoli e permessi, sessioni di rinnovo, codici di recupero, certificati F-Gas, parametri di posta, `audit_log` in sola aggiunta |
| `anagrafica` | Clienti, sedi con il codice ISTAT, contatti, consensi privacy con le finalità |
| `impianti` | Impianti, generatori, riferimenti al catasto, apparecchiature F-Gas; tipi di impianto, tipi di generatore e combustibili |
| `lavoro` | Interventi con le righe e il registro F-Gas, scadenze, richiami |
| `commerciale` | Listino con lo storico dei prezzi, preventivi con le righe, contatori della numerazione senza buchi |
| `documenti` | File caricati (foto, PDF, copie firmate), con eliminazione logica |
| `norma` | Regole normative come dati, con `valido_dal` e `valido_al`: cadenze, modelli e tracciato del rapporto, tipi di bollino, regole di trasmissione, gas e soglie F-Gas, voci della dichiarazione. Più i documenti normativi: rapporti di controllo, bollini, invii al catasto, dichiarazioni di conformità con gli allegati |

## Regole che valgono per tutte le tabelle

- Chiavi UUID v7, date `timestamptz`, importi `numeric(12,2)`.
- Niente ENUM nativi: tabelle di consultazione per ciò che è normativo, `CHECK` per gli stati interni.
- I documenti normativi (rapporti, dichiarazioni) non si cancellano: si annullano con uno stato, e dopo la firma un trigger ne blocca la modifica.
- La logica transazionale (numerazione, chiusura di un intervento, convalida di un rapporto) sta in funzioni SQL con test pgTAP in `db/tests`.
