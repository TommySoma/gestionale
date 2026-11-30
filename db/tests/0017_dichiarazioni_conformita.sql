-- Dichiarazione di conformità: dati del decreto, bozza precompilata, controlli
-- prima dell'emissione, numerazione, immutabilità, firma, deposito e annullamento.
-- Dati fittizi. Tutto avviene in una transazione annullata alla fine.

BEGIN;

CREATE EXTENSION IF NOT EXISTS pgtap;

SELECT plan(31);

CREATE TEMP TABLE oggi AS SELECT (now() AT TIME ZONE 'Europe/Rome')::date AS d;

INSERT INTO sec.aziende (azienda_id, ragione_sociale, partita_iva, indirizzo, comune, provincia, cap, regione) VALUES
    ('01990000-0000-7000-8000-00000000010a', 'Termo Alfa Srl (fittizia)', '01234567890', 'Via delle Prove 1', 'Prato', 'PO', '59100', 'toscana'),
    ('01990000-0000-7000-8000-00000000010b', 'Termo Beta Srl (fittizia)', NULL, NULL, NULL, NULL, NULL, 'toscana');

INSERT INTO sec.utenti (utente_id, azienda_id, email, nome, cognome, password_hash) VALUES
    ('01990000-0000-7000-8000-0000000001f1', '01990000-0000-7000-8000-00000000010a', 'titolare@termoalfa.example', 'Anna', 'Verdi', '$argon2id$prova'),
    ('01990000-0000-7000-8000-0000000001f2', '01990000-0000-7000-8000-00000000010a', 'rt@termoalfa.example', 'Paolo', 'Gialli', '$argon2id$prova'),
    ('01990000-0000-7000-8000-0000000001f3', '01990000-0000-7000-8000-00000000010a', 'tecnico@termoalfa.example', 'Sara', 'Blu', '$argon2id$prova');

INSERT INTO sec.utenti_ruoli (azienda_id, utente_id, ruolo_id)
SELECT '01990000-0000-7000-8000-00000000010a', u.id, r.ruolo_id
FROM (VALUES ('01990000-0000-7000-8000-0000000001f1'::uuid, 'titolare'),
             ('01990000-0000-7000-8000-0000000001f2'::uuid, 'responsabile_tecnico'),
             ('01990000-0000-7000-8000-0000000001f3'::uuid, 'tecnico')) AS u (id, ruolo)
JOIN sec.ruoli r ON r.codice = u.ruolo AND r.azienda_id IS NULL;

INSERT INTO anagrafica.clienti (cliente_id, azienda_id, tipo, nome, cognome, codice_fiscale) VALUES
    ('01990000-0000-7000-8000-0000000001c1', '01990000-0000-7000-8000-00000000010a', 'privato', 'Elena', 'Rosa', 'RSOLNE80A41G999X');

INSERT INTO anagrafica.sedi (sede_id, azienda_id, cliente_id, indirizzo, civico, cap, comune, provincia) VALUES
    ('01990000-0000-7000-8000-0000000001d1', '01990000-0000-7000-8000-00000000010a', '01990000-0000-7000-8000-0000000001c1',
     'Via del Caldo', '3', '59100', 'Prato', 'PO');

INSERT INTO impianti.impianti (impianto_id, azienda_id, sede_id, tipo_impianto_id)
SELECT '01990000-0000-7000-8000-0000000001e1', '01990000-0000-7000-8000-00000000010a', '01990000-0000-7000-8000-0000000001d1', tipo_impianto_id
FROM impianti.tipi_impianto WHERE codice = 'prova_riscaldamento';

-- Installazione chiusa ieri, con due materiali e un'ora di manodopera.
INSERT INTO lavoro.interventi (intervento_id, azienda_id, impianto_id, tipo, stato, finestra, tecnico_utente_id, descrizione)
VALUES ('01990000-0000-7000-8000-0000000001b1', '01990000-0000-7000-8000-00000000010a', '01990000-0000-7000-8000-0000000001e1',
        'installazione', 'in_corso', tstzrange(now() - interval '26 hours', now() - interval '24 hours'),
        '01990000-0000-7000-8000-0000000001f3', 'Installazione caldaia a condensazione');
INSERT INTO lavoro.interventi_righe (azienda_id, intervento_id, posizione, tipo, codice, descrizione, unita, quantita) VALUES
    ('01990000-0000-7000-8000-00000000010a', '01990000-0000-7000-8000-0000000001b1', 1, 'materiale', 'CALD-24', 'Caldaia a condensazione 24 kW', 'pz', 1),
    ('01990000-0000-7000-8000-00000000010a', '01990000-0000-7000-8000-0000000001b1', 2, 'materiale', NULL, 'Tubo multistrato', 'm', 12.500),
    ('01990000-0000-7000-8000-00000000010a', '01990000-0000-7000-8000-0000000001b1', 3, 'manodopera', NULL, 'Posa', 'h', 3);
UPDATE lavoro.interventi SET stato = 'completato', esito = 'risolto', chiuso_il = now() - interval '24 hours'
WHERE intervento_id = '01990000-0000-7000-8000-0000000001b1';

-- Un intervento ancora da pianificare.
INSERT INTO lavoro.interventi (intervento_id, azienda_id, impianto_id, tipo, stato)
VALUES ('01990000-0000-7000-8000-0000000001b2', '01990000-0000-7000-8000-00000000010a', '01990000-0000-7000-8000-0000000001e1', 'riparazione', 'da_pianificare');

-- ---------------------------------------------------------------------------
-- Dati del decreto
-- ---------------------------------------------------------------------------

SELECT results_eq(
    $$SELECT lettera FROM norma.dico_ambiti WHERE gestito ORDER BY lettera$$,
    $$VALUES ('c'), ('e')$$,
    'delle sette lettere dell''art. 1 il programma gestisce la c) e la e)'
);
SELECT is(
    (SELECT count(*)::integer FROM norma.dico_ambiti WHERE NOT progetto_previsto), 1,
    'il progetto non è previsto solo per la lettera f) (art. 5, comma 1)'
);
SELECT results_eq(
    $$SELECT codice FROM norma.dico_tipi_allegato WHERE obbligo = 'sempre' ORDER BY codice$$,
    $$VALUES ('certificato_requisiti'), ('relazione_materiali')$$,
    'bloccano sempre la relazione dei materiali e il certificato dei requisiti (ADR 0009)'
);

-- ---------------------------------------------------------------------------
-- Bozza precompilata
-- ---------------------------------------------------------------------------

SELECT throws_ok(
    $$SELECT norma.crea_dichiarazione('01990000-0000-7000-8000-0000000001e1', NULL, 'a', 'nuovo_impianto')$$,
    '23514', NULL,
    'non si compila una dichiarazione per un impianto elettrico'
);
SELECT throws_ok(
    $$SELECT norma.crea_dichiarazione('01990000-0000-7000-8000-0000000001e1', '01990000-0000-7000-8000-0000000001b2', 'c', 'nuovo_impianto')$$,
    '23514', NULL,
    'né da un intervento non ancora completato'
);

-- Certificato dei requisiti caricato nei dati aziendali.
INSERT INTO documenti.documenti (documento_id, azienda_id, entita, entita_id, categoria, nome_originale, tipo_mime, dimensione, sha256, percorso)
VALUES ('01990000-0000-7000-8000-000000000201', '01990000-0000-7000-8000-00000000010a', 'azienda', '01990000-0000-7000-8000-00000000010a',
        'certificato_requisiti', 'requisiti.pdf', 'application/pdf', 2048, sha256('requisiti'::bytea),
        '01990000-0000-7000-8000-00000000010a/01990000-0000-7000-8000-000000000201');

SELECT throws_ok(
    $$INSERT INTO documenti.documenti (azienda_id, entita, entita_id, categoria, nome_originale, tipo_mime, dimensione, sha256, percorso)
      VALUES ('01990000-0000-7000-8000-00000000010a', 'impianto', '01990000-0000-7000-8000-0000000001e1', 'certificato_requisiti',
              'x.pdf', 'application/pdf', 10, sha256('x'::bytea), '01990000-0000-7000-8000-00000000010a/' || uuidv7()::text)$$,
    '23514', NULL,
    'il certificato dei requisiti si carica solo sull''azienda'
);

CREATE TEMP TABLE dico AS
SELECT norma.crea_dichiarazione('01990000-0000-7000-8000-0000000001e1', '01990000-0000-7000-8000-0000000001b1', 'e', 'nuovo_impianto') AS id;

SELECT results_eq(
    $$SELECT stato, numero, committente_cliente_id, proprietario_indirizzo, data_fine_lavori, deposito_richiesto, descrizione_impianto
      FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)$$,
    $$VALUES ('bozza', NULL::integer, '01990000-0000-7000-8000-0000000001c1'::uuid, 'Via del Caldo 3, 59100 Prato (PO)',
              ((now() - interval '24 hours') AT TIME ZONE 'Europe/Rome')::date,
              true, 'Installazione caldaia a condensazione')$$,
    'la bozza prende committente, luogo, fine lavori e descrizione da impianto e intervento, e propone il deposito'
);
SELECT is(
    (SELECT relazione_materiali FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)),
    E'- Caldaia a condensazione 24 kW (CALD-24): 1 pz\n- Tubo multistrato: 12.5 m',
    'la relazione dei materiali elenca le righe di materiale, senza la manodopera'
);
SELECT results_eq(
    $$SELECT t.codice, a.presente, a.documento_id FROM norma.dico_allegati a
      JOIN norma.dico_tipi_allegato t ON t.dico_tipo_allegato_id = a.dico_tipo_allegato_id
      WHERE a.dichiarazione_conformita_id = (SELECT id FROM dico) AND t.codice IN ('certificato_requisiti', 'progetto') ORDER BY t.codice$$,
    $$VALUES ('certificato_requisiti', true, '01990000-0000-7000-8000-000000000201'::uuid), ('progetto', false, NULL)$$,
    'gli allegati ci sono tutti, e il certificato dei requisiti è già collegato'
);
SELECT is(
    (SELECT count(*)::integer FROM norma.dico_allegati WHERE dichiarazione_conformita_id = (SELECT id FROM dico)), 6,
    'un allegato per ogni tipo del modello, esclusi i facoltativi'
);

-- ---------------------------------------------------------------------------
-- Controlli prima dell'emissione
-- ---------------------------------------------------------------------------

SELECT results_eq(
    $$SELECT codice FROM norma.verifica_dichiarazione((SELECT id FROM dico)) WHERE bloccante ORDER BY codice$$,
    $$VALUES ('allegato_progetto'), ('controllo'), ('dichiarante'), ('impresa_iscrizione'), ('responsabile_tecnico'), ('tipo_gas'), ('uso_edificio')$$,
    'una bozza appena creata ha i bloccanti attesi'
);
SELECT results_eq(
    $$SELECT codice FROM norma.verifica_dichiarazione((SELECT id FROM dico)) WHERE NOT bloccante ORDER BY codice$$,
    $$VALUES ('allegato_dichiarazioni_precedenti'), ('allegato_materiali_non_normalizzati')$$,
    'gli allegati che servono solo in certi casi sono avvisi'
);
SELECT throws_ok(
    format('SELECT norma.emetti_dichiarazione(%L, 1)', (SELECT id FROM dico)),
    '23514', NULL,
    'con errori bloccanti non si emette'
);

UPDATE sec.aziende SET registro_imprese_cciaa = 'Prato', registro_imprese_numero = 'PO-000000'
WHERE azienda_id = '01990000-0000-7000-8000-00000000010a';

UPDATE norma.dichiarazioni_conformita
SET dico_tipo_gas_id = (SELECT dico_tipo_gas_id FROM norma.dico_tipi_gas WHERE codice = 'canalizzato_2'),
    dico_uso_edificio_id = (SELECT dico_uso_edificio_id FROM norma.dico_usi_edificio WHERE codice = 'civile'),
    controllo_esito_positivo = true, materiali_idonei = true,
    dichiarante_utente_id = '01990000-0000-7000-8000-0000000001f1',
    responsabile_tecnico_id = '01990000-0000-7000-8000-0000000001f3'
WHERE dichiarazione_conformita_id = (SELECT id FROM dico);

SELECT results_eq(
    $$SELECT codice FROM norma.verifica_dichiarazione((SELECT id FROM dico)) WHERE bloccante ORDER BY codice$$,
    $$VALUES ('allegato_progetto'), ('responsabile_tecnico')$$,
    'il responsabile tecnico deve averne il ruolo, e per un nuovo impianto serve il progetto o lo schema'
);

UPDATE norma.dichiarazioni_conformita SET responsabile_tecnico_id = '01990000-0000-7000-8000-0000000001f2'
WHERE dichiarazione_conformita_id = (SELECT id FROM dico);
UPDATE norma.dico_allegati SET presente = true
WHERE dichiarazione_conformita_id = (SELECT id FROM dico)
  AND dico_tipo_allegato_id = (SELECT dico_tipo_allegato_id FROM norma.dico_tipi_allegato WHERE codice = 'schema_impianto');

SELECT throws_ok(
    format($$INSERT INTO norma.dico_allegati (azienda_id, dichiarazione_conformita_id, dico_tipo_allegato_id, presente)
             SELECT '01990000-0000-7000-8000-00000000010a', %L, dico_tipo_allegato_id, true
             FROM norma.dico_tipi_allegato WHERE codice = 'facoltativo'$$, (SELECT id FROM dico)),
    '23514', NULL,
    'un allegato facoltativo senza descrizione è rifiutato'
);

SELECT is_empty(
    $$SELECT 1 FROM norma.verifica_dichiarazione((SELECT id FROM dico)) WHERE bloccante$$,
    'basta lo schema dell''impianto al posto del progetto (art. 7, comma 2)'
);

-- ---------------------------------------------------------------------------
-- Emissione e numerazione
-- ---------------------------------------------------------------------------

-- Una bozza scartata non consuma numeri.
CREATE TEMP TABLE scartata AS
SELECT norma.crea_dichiarazione('01990000-0000-7000-8000-0000000001e1', NULL, 'c', 'manutenzione_straordinaria') AS id;
DELETE FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM scartata);

SELECT ok(norma.emetti_dichiarazione((SELECT id FROM dico), (SELECT versione FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico))),
          'una bozza senza bloccanti si emette');
SELECT results_eq(
    $$SELECT stato, numero, anno, termine_deposito, dati_emissione #>> '{impresa,registro_imprese_numero}', dati_emissione ->> 'responsabile_tecnico'
      FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)$$,
    $$SELECT 'emessa', 1, extract(year FROM now() AT TIME ZONE 'Europe/Rome')::integer, data_fine_lavori + 30, 'PO-000000', 'Paolo Gialli'
      FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)$$,
    'riceve il numero 1, il termine dei 30 giorni per il deposito e la fotografia dei dati'
);
SELECT throws_ok(
    format($$UPDATE norma.dichiarazioni_conformita SET descrizione_impianto = 'altro' WHERE dichiarazione_conformita_id = %L$$, (SELECT id FROM dico)),
    '55000', NULL,
    'una dichiarazione emessa non si modifica'
);
SELECT throws_ok(
    format($$UPDATE norma.dico_allegati SET presente = false WHERE dichiarazione_conformita_id = %L$$, (SELECT id FROM dico)),
    '55000', NULL,
    'e nemmeno i suoi allegati'
);
SELECT throws_ok(
    format($$DELETE FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = %L$$, (SELECT id FROM dico)),
    '55000', NULL,
    'e non si elimina'
);
SELECT throws_ok(
    $$UPDATE sec.aziende SET registro_imprese_numero = NULL WHERE azienda_id = '01990000-0000-7000-8000-00000000010a'$$,
    '23514', NULL,
    'registro delle imprese: camera di commercio e numero vanno insieme'
);

-- ---------------------------------------------------------------------------
-- Firma, deposito, annullamento
-- ---------------------------------------------------------------------------

SELECT throws_ok(
    format('SELECT norma.segna_deposito_dichiarazione(%L, %s, %L, NULL)', (SELECT id FROM dico),
           (SELECT versione FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)), (SELECT d FROM oggi)),
    '55000', NULL,
    'il deposito si segna dopo la firma'
);
SELECT throws_ok(
    format('SELECT norma.registra_firma_dichiarazione(%L, %s, %L)', (SELECT id FROM dico),
           (SELECT versione FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)),
           '01990000-0000-7000-8000-000000000201'),
    '23503', NULL,
    'la firma vuole la copia firmata caricata sulla dichiarazione'
);

INSERT INTO documenti.documenti (documento_id, azienda_id, entita, entita_id, categoria, nome_originale, tipo_mime, dimensione, sha256, percorso)
SELECT '01990000-0000-7000-8000-000000000202', '01990000-0000-7000-8000-00000000010a', 'dichiarazione_conformita', id,
       'dichiarazione_firmata', 'dico-firmata.pdf', 'application/pdf', 4096, sha256('firmata'::bytea),
       '01990000-0000-7000-8000-00000000010a/01990000-0000-7000-8000-000000000202'
FROM dico;

SELECT ok(norma.registra_firma_dichiarazione((SELECT id FROM dico),
          (SELECT versione FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)),
          '01990000-0000-7000-8000-000000000202'),
          'con la copia firmata la dichiarazione passa a firmata');
SELECT throws_ok(
    $$UPDATE documenti.documenti SET eliminato_il = now() WHERE documento_id = '01990000-0000-7000-8000-000000000202'$$,
    '55000', NULL,
    'la copia firmata non si elimina'
);
SELECT ok(norma.segna_deposito_dichiarazione((SELECT id FROM dico),
          (SELECT versione FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)),
          (SELECT d FROM oggi), 'PROT-PROVA-1'),
          'una firmata da depositare si segna depositata');
SELECT throws_ok(
    format($$UPDATE norma.dichiarazioni_conformita SET depositata_il = depositata_il - 1 WHERE dichiarazione_conformita_id = %L$$, (SELECT id FROM dico)),
    '55000', NULL,
    'e il deposito non cambia più'
);
SELECT ok(norma.annulla_dichiarazione((SELECT id FROM dico),
          (SELECT versione FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)), 'Errore di prova'),
          'una firmata si annulla con un motivo');
SELECT is(
    (SELECT count(*)::integer FROM sec.audit_log WHERE entita = 'dichiarazioni_conformita' AND entita_id = (SELECT id FROM dico)),
    (SELECT versione FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = (SELECT id FROM dico)),
    'ogni passaggio della dichiarazione è nel registro delle attività'
);

SET LOCAL ROLE app_api;
SELECT set_config('app.azienda_id', '01990000-0000-7000-8000-00000000010b', true);
SELECT is(
    (SELECT count(*)::integer FROM norma.dichiarazioni_conformita) + (SELECT count(*)::integer FROM norma.dico_allegati),
    0,
    'un''altra azienda non vede dichiarazioni e allegati'
);
RESET ROLE;

SELECT * FROM finish();

ROLLBACK;
