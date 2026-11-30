-- 0016: dichiarazione di conformità (DM 37/08) con allegati, emissione, firma e deposito (M4b, ADR 0009).
--
-- Fonti lette il 29-30/11/2026: DM 37/08 artt. 1, 5, 7, 8 e 11 nel testo vigente;
-- modello dell'Allegato I come sostituito dal DM 19/05/2010. Ambiti, tipologie dei
-- lavori, usi dell'edificio, tipi di gas e allegati sono dati con validità e fonte.
--
-- Ciclo di vita: bozza (si modifica e si elimina, senza numero) -> emessa (numero
-- per azienda e anno, dati bloccati) -> firmata (caricato il PDF con le firme) ->
-- depositata allo sportello unico, se serve (art. 11). Emessa e firmata si
-- annullano con un motivo; non si cancellano. La firma resta esterna.

-- ---------------------------------------------------------------------------
-- Dati del decreto
-- ---------------------------------------------------------------------------

-- Art. 1, comma 2: tutte le lettere come dati, gestite per ora solo c) ed e).
CREATE TABLE norma.dico_ambiti (
    dico_ambito_id    uuid        NOT NULL DEFAULT uuidv7(),
    lettera           text        NOT NULL,
    descrizione       text        NOT NULL,
    -- Art. 5, comma 1: installazione, trasformazione e ampliamento richiedono un progetto.
    progetto_previsto boolean     NOT NULL,
    gestito           boolean     NOT NULL DEFAULT false,
    valido_dal        date        NOT NULL,
    valido_al         date,
    da_verificare     boolean     NOT NULL DEFAULT true,
    fonte             text,
    CONSTRAINT pk_dico_ambiti PRIMARY KEY (dico_ambito_id),
    CONSTRAINT uq_dico_ambiti_lettera UNIQUE (lettera),
    CONSTRAINT ck_dico_ambiti_lettera CHECK (lettera ~ '^[a-z]$'),
    CONSTRAINT ck_dico_ambiti_validita CHECK (valido_al IS NULL OR valido_al >= valido_dal),
    CONSTRAINT ck_dico_ambiti_fonte CHECK (da_verificare OR nullif(btrim(fonte), '') IS NOT NULL)
);

COMMENT ON TABLE norma.dico_ambiti IS 'Impianti dell''art. 1, comma 2, del DM 37/08; gestito dice quali il programma compila';

INSERT INTO norma.dico_ambiti (lettera, descrizione, progetto_previsto, gestito, valido_dal, da_verificare, fonte)
SELECT a.lettera, a.descrizione, a.progetto, a.gestito, '2022-12-28', false,
       'DM 37/08, art. 1, comma 2, e art. 5, comma 1, testo vigente letto il 30/11/2026'
FROM (VALUES
    ('a', 'Impianti elettrici, di protezione dalle scariche atmosferiche e di automazione di porte e cancelli', true, false),
    ('b', 'Impianti radiotelevisivi, antenne e impianti elettronici', true, false),
    ('c', 'Impianti di riscaldamento, climatizzazione, condizionamento e refrigerazione, con evacuazione dei fumi e ventilazione', true, true),
    ('d', 'Impianti idrici e sanitari', true, false),
    ('e', 'Impianti di distribuzione e utilizzazione del gas, con evacuazione dei fumi e ventilazione', true, true),
    ('f', 'Impianti di sollevamento di persone o cose', false, false),
    ('g', 'Impianti di protezione antincendio', true, false)
) AS a (lettera, descrizione, progetto, gestito);

-- "Inteso come" del modello. Il deposito allo sportello unico (art. 11) è proposto
-- per il nuovo impianto; per un rifacimento lo indica chi compila.
CREATE TABLE norma.dico_tipologie (
    dico_tipologia_id  uuid        NOT NULL DEFAULT uuidv7(),
    codice             text        NOT NULL,
    descrizione        text        NOT NULL,
    richiede_progetto  boolean     NOT NULL,
    deposito_proposto  boolean     NOT NULL,
    richiede_specifica boolean     NOT NULL DEFAULT false,
    ordine             integer     NOT NULL,
    valido_dal         date        NOT NULL,
    valido_al          date,
    da_verificare      boolean     NOT NULL DEFAULT true,
    fonte              text,
    CONSTRAINT pk_dico_tipologie PRIMARY KEY (dico_tipologia_id),
    CONSTRAINT uq_dico_tipologie_codice UNIQUE (codice),
    CONSTRAINT ck_dico_tipologie_validita CHECK (valido_al IS NULL OR valido_al >= valido_dal),
    CONSTRAINT ck_dico_tipologie_fonte CHECK (da_verificare OR nullif(btrim(fonte), '') IS NOT NULL)
);

INSERT INTO norma.dico_tipologie (codice, descrizione, richiede_progetto, deposito_proposto, richiede_specifica, ordine, valido_dal, da_verificare, fonte)
SELECT t.codice, t.descrizione, t.progetto, t.deposito, t.specifica, t.ordine, '2010-07-13', false,
       'DM 19/05/2010, allegato I; DM 37/08, artt. 5 e 11; letti il 29-30/11/2026'
FROM (VALUES
    ('nuovo_impianto',             'Nuovo impianto',             true,  true,  false, 1),
    ('trasformazione',             'Trasformazione',             true,  false, false, 2),
    ('ampliamento',                'Ampliamento',                true,  false, false, 3),
    ('manutenzione_straordinaria', 'Manutenzione straordinaria', false, false, false, 4),
    ('altro',                      'Altro',                      false, false, true,  5)
) AS t (codice, descrizione, progetto, deposito, specifica, ordine);

CREATE TABLE norma.dico_usi_edificio (
    dico_uso_edificio_id uuid        NOT NULL DEFAULT uuidv7(),
    codice               text        NOT NULL,
    descrizione          text        NOT NULL,
    richiede_specifica   boolean     NOT NULL DEFAULT false,
    ordine               integer     NOT NULL,
    valido_dal           date        NOT NULL,
    valido_al            date,
    da_verificare        boolean     NOT NULL DEFAULT true,
    fonte                text,
    CONSTRAINT pk_dico_usi_edificio PRIMARY KEY (dico_uso_edificio_id),
    CONSTRAINT uq_dico_usi_edificio_codice UNIQUE (codice),
    CONSTRAINT ck_dico_usi_edificio_fonte CHECK (da_verificare OR nullif(btrim(fonte), '') IS NOT NULL)
);

INSERT INTO norma.dico_usi_edificio (codice, descrizione, richiede_specifica, ordine, valido_dal, da_verificare, fonte)
SELECT u.codice, u.descrizione, u.specifica, u.ordine, '2010-07-13', false, 'DM 19/05/2010, allegato I, letto il 29/11/2026'
FROM (VALUES
    ('industriale', 'Industriale', false, 1),
    ('civile',      'Civile',      false, 2),
    ('commercio',   'Commercio',   false, 3),
    ('altri_usi',   'Altri usi',   true,  4)
) AS u (codice, descrizione, specifica, ordine);

-- Nota (1) del modello: per gli impianti a gas si indica il tipo di gas.
CREATE TABLE norma.dico_tipi_gas (
    dico_tipo_gas_id uuid        NOT NULL DEFAULT uuidv7(),
    codice           text        NOT NULL,
    descrizione      text        NOT NULL,
    ordine           integer     NOT NULL,
    valido_dal       date        NOT NULL,
    valido_al        date,
    da_verificare    boolean     NOT NULL DEFAULT true,
    fonte            text,
    CONSTRAINT pk_dico_tipi_gas PRIMARY KEY (dico_tipo_gas_id),
    CONSTRAINT uq_dico_tipi_gas_codice UNIQUE (codice),
    CONSTRAINT ck_dico_tipi_gas_fonte CHECK (da_verificare OR nullif(btrim(fonte), '') IS NOT NULL)
);

INSERT INTO norma.dico_tipi_gas (codice, descrizione, ordine, valido_dal, da_verificare, fonte)
SELECT g.codice, g.descrizione, g.ordine, '2010-07-13', false, 'DM 19/05/2010, allegato I, nota 1, letto il 29/11/2026'
FROM (VALUES
    ('canalizzato_1', 'Gas canalizzato della 1a famiglia', 1),
    ('canalizzato_2', 'Gas canalizzato della 2a famiglia', 2),
    ('canalizzato_3', 'Gas canalizzato della 3a famiglia', 3),
    ('gpl_recipienti_mobili', 'GPL da recipienti mobili', 4),
    ('gpl_serbatoio_fisso', 'GPL da serbatoio fisso', 5)
) AS g (codice, descrizione, ordine);

-- Allegati del modello. obbligo: sempre (blocca l'emissione), progetto (blocca se
-- serve il progetto: basta il progetto o lo schema, art. 7, comma 2), se_ricorre
-- (solo un avviso), facoltativo (allegati facoltativi, nota 9, anche più d'uno).
CREATE TABLE norma.dico_tipi_allegato (
    dico_tipo_allegato_id uuid        NOT NULL DEFAULT uuidv7(),
    codice                text        NOT NULL,
    descrizione           text        NOT NULL,
    obbligo               text        NOT NULL,
    ordine                integer     NOT NULL,
    valido_dal            date        NOT NULL,
    valido_al             date,
    da_verificare         boolean     NOT NULL DEFAULT true,
    fonte                 text,
    CONSTRAINT pk_dico_tipi_allegato PRIMARY KEY (dico_tipo_allegato_id),
    CONSTRAINT uq_dico_tipi_allegato_codice UNIQUE (codice),
    CONSTRAINT ck_dico_tipi_allegato_obbligo CHECK (obbligo IN ('sempre', 'progetto', 'se_ricorre', 'facoltativo')),
    CONSTRAINT ck_dico_tipi_allegato_fonte CHECK (da_verificare OR nullif(btrim(fonte), '') IS NOT NULL)
);

INSERT INTO norma.dico_tipi_allegato (codice, descrizione, obbligo, ordine, valido_dal, da_verificare, fonte)
SELECT a.codice, a.descrizione, a.obbligo, a.ordine, '2010-07-13', false, a.fonte
FROM (VALUES
    ('progetto', 'Progetto ai sensi degli articoli 5 e 7', 'progetto', 1,
     'DM 19/05/2010, allegato I, nota 4; DM 37/08, art. 5, comma 1; letti il 29-30/11/2026'),
    ('relazione_materiali', 'Relazione con le tipologie dei materiali utilizzati', 'sempre', 2,
     'DM 19/05/2010, allegato I, nota 5; DM 37/08, art. 7, comma 1; letti il 29/11/2026'),
    ('schema_impianto', 'Schema dell''impianto realizzato', 'progetto', 3,
     'DM 19/05/2010, allegato I, nota 6; DM 37/08, art. 7, comma 2; letti il 29/11/2026'),
    ('dichiarazioni_precedenti', 'Riferimento a dichiarazioni di conformità precedenti o parziali', 'se_ricorre', 4,
     'DM 19/05/2010, allegato I, nota 7, letto il 29/11/2026'),
    ('certificato_requisiti', 'Copia del certificato di riconoscimento dei requisiti tecnico-professionali', 'sempre', 5,
     'DM 19/05/2010, allegato I, letto il 29/11/2026'),
    ('materiali_non_normalizzati', 'Attestazione di conformità per impianto realizzato con materiali o sistemi non normalizzati', 'se_ricorre', 6,
     'DM 19/05/2010, art. 1 e allegato I, nota 8, letti il 29/11/2026'),
    ('facoltativo', 'Allegato facoltativo', 'facoltativo', 7,
     'DM 19/05/2010, allegato I, nota 9, letto il 29/11/2026')
) AS a (codice, descrizione, obbligo, ordine, fonte);

-- ---------------------------------------------------------------------------
-- Iscrizioni dell'impresa (intestazione del modello)
-- ---------------------------------------------------------------------------

ALTER TABLE sec.aziende
    ADD COLUMN settore_attivita        text,
    ADD COLUMN registro_imprese_cciaa  text,
    ADD COLUMN registro_imprese_numero text,
    ADD COLUMN albo_artigiani_provincia text,
    ADD COLUMN albo_artigiani_numero   text,
    ADD COLUMN telefono                text,
    ADD CONSTRAINT ck_aziende_registro_imprese CHECK ((registro_imprese_cciaa IS NULL) = (registro_imprese_numero IS NULL)),
    ADD CONSTRAINT ck_aziende_albo_artigiani CHECK ((albo_artigiani_provincia IS NULL) = (albo_artigiani_numero IS NULL));

COMMENT ON COLUMN sec.aziende.registro_imprese_numero IS 'Iscrizione al registro delle imprese (DPR 581/1995) presso la CCIAA indicata';
COMMENT ON COLUMN sec.aziende.albo_artigiani_numero IS 'Iscrizione all''albo provinciale delle imprese artigiane (L. 443/1985)';

GRANT UPDATE (settore_attivita, registro_imprese_cciaa, registro_imprese_numero,
              albo_artigiani_provincia, albo_artigiani_numero, telefono)
    ON sec.aziende TO app_api;

-- ---------------------------------------------------------------------------
-- Documenti: certificato dei requisiti dell'impresa e dichiarazione firmata
-- ---------------------------------------------------------------------------

ALTER TABLE documenti.documenti
    DROP CONSTRAINT ck_documenti_entita,
    DROP CONSTRAINT ck_documenti_categoria,
    ADD CONSTRAINT ck_documenti_entita CHECK (entita IN ('impianto', 'azienda', 'dichiarazione_conformita')),
    ADD CONSTRAINT ck_documenti_categoria CHECK (categoria IN ('foto', 'documento', 'certificato_requisiti', 'dichiarazione_firmata')),
    -- Il certificato dei requisiti sta sull'azienda e solo lì; la copia firmata sulla dichiarazione.
    ADD CONSTRAINT ck_documenti_entita_categoria CHECK (
        (entita = 'azienda') = (categoria = 'certificato_requisiti')
        AND (categoria <> 'dichiarazione_firmata' OR entita = 'dichiarazione_conformita')
    );

-- ---------------------------------------------------------------------------
-- Dichiarazioni di conformità
-- ---------------------------------------------------------------------------

CREATE TABLE norma.dichiarazioni_conformita (
    dichiarazione_conformita_id uuid        NOT NULL DEFAULT uuidv7(),
    azienda_id                  uuid        NOT NULL,
    anno                        integer,
    numero                      integer,
    impianto_id                 uuid        NOT NULL,
    intervento_id               uuid,
    dico_ambito_id              uuid        NOT NULL,
    dico_tipologia_id           uuid        NOT NULL,
    tipologia_specifica         text,
    descrizione_impianto        text,
    dico_tipo_gas_id            uuid,
    potenza_impegnabile_kw      numeric(9,2),
    committente_cliente_id      uuid,
    proprietario_cliente_id     uuid,
    proprietario_indirizzo      text,
    scala                       text,
    piano                       text,
    interno                     text,
    dico_uso_edificio_id        uuid,
    uso_specifica               text,
    -- "Dichiara ... avendo": le quattro caselle del modello.
    rispettato_progetto         boolean     NOT NULL DEFAULT false,
    progetto_redatto_da         text,
    seguita_norma_tecnica       boolean     NOT NULL DEFAULT false,
    norme_tecniche              text,
    materiali_idonei            boolean     NOT NULL DEFAULT false,
    controllo_esito_positivo    boolean     NOT NULL DEFAULT false,
    relazione_materiali         text,
    data_fine_lavori            date,
    dichiarante_utente_id       uuid,
    responsabile_tecnico_id     uuid,
    stato                       text        NOT NULL DEFAULT 'bozza',
    -- Fotografia di impresa, committente, luogo e firmatari al momento dell'emissione.
    dati_emissione              jsonb,
    emessa_il                   timestamptz,
    emessa_da                   uuid,
    documento_firmato_id        uuid,
    firmata_il                  timestamptz,
    firmata_da                  uuid,
    deposito_richiesto          boolean     NOT NULL DEFAULT false,
    termine_deposito            date,
    depositata_il               date,
    protocollo_deposito         text,
    annullata_il                timestamptz,
    annullata_da                uuid,
    motivo_annullamento         text,
    creato_il                   timestamptz NOT NULL DEFAULT now(),
    creato_da                   uuid,
    modificato_il               timestamptz,
    modificato_da               uuid,
    versione                    integer     NOT NULL DEFAULT 1,
    CONSTRAINT pk_dichiarazioni_conformita PRIMARY KEY (dichiarazione_conformita_id),
    CONSTRAINT uq_dichiarazioni_conformita_azienda UNIQUE (azienda_id, dichiarazione_conformita_id),
    CONSTRAINT uq_dichiarazioni_conformita_numero UNIQUE (azienda_id, anno, numero),
    CONSTRAINT fk_dichiarazioni_conformita_impianti FOREIGN KEY (azienda_id, impianto_id) REFERENCES impianti.impianti (azienda_id, impianto_id),
    CONSTRAINT fk_dichiarazioni_conformita_interventi FOREIGN KEY (azienda_id, intervento_id) REFERENCES lavoro.interventi (azienda_id, intervento_id),
    CONSTRAINT fk_dichiarazioni_conformita_ambiti FOREIGN KEY (dico_ambito_id) REFERENCES norma.dico_ambiti (dico_ambito_id),
    CONSTRAINT fk_dichiarazioni_conformita_tipologie FOREIGN KEY (dico_tipologia_id) REFERENCES norma.dico_tipologie (dico_tipologia_id),
    CONSTRAINT fk_dichiarazioni_conformita_tipi_gas FOREIGN KEY (dico_tipo_gas_id) REFERENCES norma.dico_tipi_gas (dico_tipo_gas_id),
    CONSTRAINT fk_dichiarazioni_conformita_usi FOREIGN KEY (dico_uso_edificio_id) REFERENCES norma.dico_usi_edificio (dico_uso_edificio_id),
    CONSTRAINT fk_dichiarazioni_conformita_committente FOREIGN KEY (azienda_id, committente_cliente_id) REFERENCES anagrafica.clienti (azienda_id, cliente_id),
    CONSTRAINT fk_dichiarazioni_conformita_proprietario FOREIGN KEY (azienda_id, proprietario_cliente_id) REFERENCES anagrafica.clienti (azienda_id, cliente_id),
    CONSTRAINT fk_dichiarazioni_conformita_dichiarante FOREIGN KEY (azienda_id, dichiarante_utente_id) REFERENCES sec.utenti (azienda_id, utente_id),
    CONSTRAINT fk_dichiarazioni_conformita_responsabile FOREIGN KEY (azienda_id, responsabile_tecnico_id) REFERENCES sec.utenti (azienda_id, utente_id),
    CONSTRAINT fk_dichiarazioni_conformita_documento FOREIGN KEY (documento_firmato_id) REFERENCES documenti.documenti (documento_id),
    CONSTRAINT fk_dichiarazioni_conformita_emessa_da FOREIGN KEY (emessa_da) REFERENCES sec.utenti (utente_id),
    CONSTRAINT fk_dichiarazioni_conformita_firmata_da FOREIGN KEY (firmata_da) REFERENCES sec.utenti (utente_id),
    CONSTRAINT fk_dichiarazioni_conformita_annullata_da FOREIGN KEY (annullata_da) REFERENCES sec.utenti (utente_id),
    CONSTRAINT fk_dichiarazioni_conformita_creato_da FOREIGN KEY (creato_da) REFERENCES sec.utenti (utente_id),
    CONSTRAINT fk_dichiarazioni_conformita_modificato_da FOREIGN KEY (modificato_da) REFERENCES sec.utenti (utente_id),
    CONSTRAINT ck_dichiarazioni_conformita_stato CHECK (stato IN ('bozza', 'emessa', 'firmata', 'annullata')),
    -- Il numero arriva con l'emissione e da lì non manca più: le bozze si eliminano senza buchi.
    CONSTRAINT ck_dichiarazioni_conformita_numero CHECK (
        (stato = 'bozza') = (numero IS NULL)
        AND (numero IS NULL) = (anno IS NULL)
        AND (numero IS NULL) = (emessa_il IS NULL)
        AND (numero IS NULL) = (dati_emissione IS NULL)
        AND (numero IS NULL OR numero >= 1)
    ),
    CONSTRAINT ck_dichiarazioni_conformita_firma CHECK (
        (documento_firmato_id IS NULL) = (firmata_il IS NULL)
        AND (stato <> 'firmata' OR documento_firmato_id IS NOT NULL)
    ),
    CONSTRAINT ck_dichiarazioni_conformita_deposito CHECK (
        (depositata_il IS NULL OR (deposito_richiesto AND firmata_il IS NOT NULL))
        AND (protocollo_deposito IS NULL OR depositata_il IS NOT NULL)
    ),
    CONSTRAINT ck_dichiarazioni_conformita_annullamento CHECK (
        (stato = 'annullata') = (annullata_il IS NOT NULL)
        AND (stato <> 'annullata' OR nullif(btrim(motivo_annullamento), '') IS NOT NULL)
    ),
    CONSTRAINT ck_dichiarazioni_conformita_potenza CHECK (potenza_impegnabile_kw > 0),
    CONSTRAINT ck_dichiarazioni_conformita_dati CHECK (dati_emissione IS NULL OR jsonb_typeof(dati_emissione) = 'object'),
    CONSTRAINT ck_dichiarazioni_conformita_versione CHECK (versione >= 1)
);

CREATE INDEX ix_dichiarazioni_conformita_impianto ON norma.dichiarazioni_conformita (impianto_id, creato_il DESC);
CREATE INDEX ix_dichiarazioni_conformita_intervento ON norma.dichiarazioni_conformita (intervento_id) WHERE intervento_id IS NOT NULL;
CREATE INDEX ix_dichiarazioni_conformita_da_depositare ON norma.dichiarazioni_conformita (azienda_id, termine_deposito)
    WHERE deposito_richiesto AND depositata_il IS NULL AND stato IN ('emessa', 'firmata');

COMMENT ON TABLE norma.dichiarazioni_conformita IS 'Dichiarazioni di conformità (DM 37/08, modello DM 19/05/2010); bloccate dopo l''emissione';

CREATE TABLE norma.dico_allegati (
    dico_allegato_id            uuid        NOT NULL DEFAULT uuidv7(),
    azienda_id                  uuid        NOT NULL,
    dichiarazione_conformita_id uuid        NOT NULL,
    dico_tipo_allegato_id       uuid        NOT NULL,
    presente                    boolean     NOT NULL DEFAULT false,
    documento_id                uuid,
    descrizione                 text,
    creato_il                   timestamptz NOT NULL DEFAULT now(),
    creato_da                   uuid,
    modificato_il               timestamptz,
    modificato_da               uuid,
    versione                    integer     NOT NULL DEFAULT 1,
    CONSTRAINT pk_dico_allegati PRIMARY KEY (dico_allegato_id),
    CONSTRAINT fk_dico_allegati_dichiarazioni FOREIGN KEY (azienda_id, dichiarazione_conformita_id)
        REFERENCES norma.dichiarazioni_conformita (azienda_id, dichiarazione_conformita_id) ON DELETE CASCADE,
    CONSTRAINT fk_dico_allegati_tipi FOREIGN KEY (dico_tipo_allegato_id) REFERENCES norma.dico_tipi_allegato (dico_tipo_allegato_id),
    CONSTRAINT fk_dico_allegati_documenti FOREIGN KEY (documento_id) REFERENCES documenti.documenti (documento_id),
    CONSTRAINT fk_dico_allegati_creato_da FOREIGN KEY (creato_da) REFERENCES sec.utenti (utente_id),
    CONSTRAINT fk_dico_allegati_modificato_da FOREIGN KEY (modificato_da) REFERENCES sec.utenti (utente_id),
    CONSTRAINT ck_dico_allegati_documento CHECK (documento_id IS NULL OR presente),
    CONSTRAINT ck_dico_allegati_versione CHECK (versione >= 1)
);

CREATE INDEX ix_dico_allegati_dichiarazione ON norma.dico_allegati (dichiarazione_conformita_id);
CREATE INDEX ix_dico_allegati_documento ON norma.dico_allegati (documento_id) WHERE documento_id IS NOT NULL;

COMMENT ON TABLE norma.dico_allegati IS 'Allegati di una dichiarazione: presente sì o no, con il documento se caricato';

-- ---------------------------------------------------------------------------
-- Trigger
-- ---------------------------------------------------------------------------

CREATE FUNCTION norma.ha_ruolo(p_utente_id uuid, p_ruolo text)
RETURNS boolean
LANGUAGE sql
STABLE
AS $$
    SELECT EXISTS (
        SELECT 1 FROM sec.utenti_ruoli ur JOIN sec.ruoli r ON r.ruolo_id = ur.ruolo_id
        WHERE ur.utente_id = p_utente_id AND r.codice = p_ruolo
    )
$$;

-- Coerenza e immutabilità: il contenuto cambia solo in bozza; dopo si cambiano
-- solo stato, firma, deposito e annullamento, nei passaggi ammessi.
CREATE FUNCTION norma.controlla_dichiarazione()
RETURNS trigger
LANGUAGE plpgsql
AS $$
DECLARE
    -- Colonne che si possono scrivere anche dopo l'emissione.
    c_dopo_emissione constant text[] := ARRAY[
        'stato', 'documento_firmato_id', 'firmata_il', 'firmata_da', 'depositata_il', 'protocollo_deposito',
        'annullata_il', 'annullata_da', 'motivo_annullamento', 'modificato_il', 'modificato_da', 'versione'];
BEGIN
    IF TG_OP = 'DELETE' THEN
        IF OLD.stato <> 'bozza' THEN
            RAISE EXCEPTION 'una dichiarazione % non si elimina: si annulla', OLD.stato
                USING ERRCODE = 'object_not_in_prerequisite_state';
        END IF;
        RETURN OLD;
    END IF;

    IF TG_OP = 'INSERT' THEN
        IF NEW.stato <> 'bozza' OR NEW.numero IS NOT NULL THEN
            RAISE EXCEPTION 'una dichiarazione nasce in bozza e senza numero'
                USING ERRCODE = 'check_violation';
        END IF;
    ELSE
        IF NEW.azienda_id <> OLD.azienda_id THEN
            RAISE EXCEPTION 'l''azienda di una dichiarazione non cambia'
                USING ERRCODE = 'check_violation';
        END IF;

        IF OLD.stato = 'annullata' THEN
            RAISE EXCEPTION 'una dichiarazione annullata non si modifica'
                USING ERRCODE = 'object_not_in_prerequisite_state';
        END IF;

        IF OLD.stato <> 'bozza' AND (to_jsonb(NEW) - c_dopo_emissione) IS DISTINCT FROM (to_jsonb(OLD) - c_dopo_emissione) THEN
            RAISE EXCEPTION 'una dichiarazione % non si modifica: si modifica solo in bozza', OLD.stato
                USING ERRCODE = 'object_not_in_prerequisite_state';
        END IF;

        IF NEW.stato <> OLD.stato AND NOT (
            (OLD.stato = 'bozza' AND NEW.stato = 'emessa')
            OR (OLD.stato = 'emessa' AND NEW.stato IN ('firmata', 'annullata'))
            OR (OLD.stato = 'firmata' AND NEW.stato = 'annullata')
        ) THEN
            RAISE EXCEPTION 'una dichiarazione non passa da % a %', OLD.stato, NEW.stato
                USING ERRCODE = 'object_not_in_prerequisite_state';
        END IF;

        IF OLD.firmata_il IS NOT NULL
           AND (NEW.documento_firmato_id, NEW.firmata_il, NEW.firmata_da)
               IS DISTINCT FROM (OLD.documento_firmato_id, OLD.firmata_il, OLD.firmata_da) THEN
            RAISE EXCEPTION 'la copia firmata di una dichiarazione non cambia'
                USING ERRCODE = 'object_not_in_prerequisite_state';
        END IF;

        IF OLD.depositata_il IS NOT NULL
           AND (NEW.depositata_il, NEW.protocollo_deposito) IS DISTINCT FROM (OLD.depositata_il, OLD.protocollo_deposito) THEN
            RAISE EXCEPTION 'il deposito di una dichiarazione non cambia'
                USING ERRCODE = 'object_not_in_prerequisite_state';
        END IF;
    END IF;

    IF NEW.stato = 'bozza' THEN
        IF NOT EXISTS (SELECT 1 FROM norma.dico_ambiti WHERE dico_ambito_id = NEW.dico_ambito_id AND gestito) THEN
            RAISE EXCEPTION 'il programma compila le dichiarazioni solo per gli impianti delle lettere c) ed e)'
                USING ERRCODE = 'check_violation';
        END IF;

        IF NEW.intervento_id IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM lavoro.interventi
            WHERE intervento_id = NEW.intervento_id AND impianto_id = NEW.impianto_id
              AND stato = 'completato' AND tipo <> 'sopralluogo'
        ) THEN
            RAISE EXCEPTION 'la dichiarazione nasce da un intervento completato dello stesso impianto, non da un sopralluogo'
                USING ERRCODE = 'check_violation';
        END IF;

        IF NEW.data_fine_lavori > (now() AT TIME ZONE 'Europe/Rome')::date THEN
            RAISE EXCEPTION 'la fine dei lavori non può essere futura'
                USING ERRCODE = 'check_violation';
        END IF;
    END IF;

    RETURN NEW;
END
$$;

-- Gli allegati cambiano solo in bozza; il documento è dell'impianto, della
-- dichiarazione o, per il certificato dei requisiti, dell'azienda.
CREATE FUNCTION norma.controlla_allegato_dichiarazione()
RETURNS trigger
LANGUAGE plpgsql
AS $$
DECLARE
    v_dichiarazione norma.dichiarazioni_conformita%ROWTYPE;
    v_riga          norma.dico_allegati%ROWTYPE := CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
    v_tipo          text;
BEGIN
    SELECT * INTO v_dichiarazione
    FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = v_riga.dichiarazione_conformita_id;

    -- Eliminazione a cascata di una bozza: la dichiarazione non c'è già più.
    IF TG_OP = 'DELETE' AND NOT FOUND THEN
        RETURN OLD;
    END IF;

    IF v_dichiarazione.stato <> 'bozza' THEN
        RAISE EXCEPTION 'gli allegati di una dichiarazione % non cambiano', v_dichiarazione.stato
            USING ERRCODE = 'object_not_in_prerequisite_state';
    END IF;

    IF TG_OP = 'DELETE' THEN
        RETURN OLD;
    END IF;

    SELECT codice INTO v_tipo FROM norma.dico_tipi_allegato WHERE dico_tipo_allegato_id = NEW.dico_tipo_allegato_id;

    -- Gli allegati del modello sono uno per tipo (indice univoco sulle righe senza
    -- descrizione); i facoltativi, anche più d'uno, si distinguono per la descrizione.
    IF (v_tipo = 'facoltativo') <> (nullif(btrim(NEW.descrizione), '') IS NOT NULL) THEN
        RAISE EXCEPTION 'solo un allegato facoltativo ha una descrizione, e la deve avere'
            USING ERRCODE = 'check_violation';
    END IF;

    IF NEW.documento_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM documenti.documenti d
        WHERE d.documento_id = NEW.documento_id AND d.azienda_id = NEW.azienda_id AND d.eliminato_il IS NULL
          AND d.tipo_mime = 'application/pdf'
          AND CASE WHEN v_tipo = 'certificato_requisiti'
                   THEN d.entita = 'azienda' AND d.categoria = 'certificato_requisiti'
                   ELSE (d.entita = 'impianto' AND d.entita_id = v_dichiarazione.impianto_id)
                     OR (d.entita = 'dichiarazione_conformita' AND d.entita_id = v_dichiarazione.dichiarazione_conformita_id
                         AND d.categoria = 'documento')
              END
    ) THEN
        RAISE EXCEPTION 'il documento allegato non è un PDF dell''impianto, della dichiarazione o, per il certificato, dell''azienda'
            USING ERRCODE = 'foreign_key_violation';
    END IF;

    RETURN NEW;
END
$$;

CREATE TRIGGER tr_dichiarazioni_conformita_controlli
    BEFORE INSERT OR UPDATE OR DELETE ON norma.dichiarazioni_conformita
    FOR EACH ROW EXECUTE FUNCTION norma.controlla_dichiarazione();

CREATE TRIGGER tr_dichiarazioni_conformita_metadati
    BEFORE UPDATE ON norma.dichiarazioni_conformita
    FOR EACH ROW EXECUTE FUNCTION sec.aggiorna_metadati();

CREATE TRIGGER tr_dichiarazioni_conformita_audit
    AFTER INSERT OR UPDATE ON norma.dichiarazioni_conformita
    FOR EACH ROW EXECUTE FUNCTION norma.registra_audit('dichiarazione_conformita_id');

CREATE TRIGGER tr_dico_allegati_controlli
    BEFORE INSERT OR UPDATE OR DELETE ON norma.dico_allegati
    FOR EACH ROW EXECUTE FUNCTION norma.controlla_allegato_dichiarazione();

CREATE TRIGGER tr_dico_allegati_metadati
    BEFORE UPDATE ON norma.dico_allegati
    FOR EACH ROW EXECUTE FUNCTION sec.aggiorna_metadati();

CREATE UNIQUE INDEX uq_dico_allegati_tipo ON norma.dico_allegati (dichiarazione_conformita_id, dico_tipo_allegato_id)
    WHERE descrizione IS NULL;

-- Il file di una dichiarazione firmata, o allegato a una dichiarazione emessa, non si elimina.
CREATE OR REPLACE FUNCTION documenti.blocca_modifica_file()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW.azienda_id <> OLD.azienda_id OR NEW.entita <> OLD.entita OR NEW.entita_id <> OLD.entita_id
       OR NEW.categoria <> OLD.categoria OR NEW.nome_originale <> OLD.nome_originale OR NEW.tipo_mime <> OLD.tipo_mime
       OR NEW.dimensione <> OLD.dimensione OR NEW.sha256 <> OLD.sha256 OR NEW.percorso <> OLD.percorso THEN
        RAISE EXCEPTION 'il file di un documento non si modifica: caricane uno nuovo'
            USING ERRCODE = 'check_violation';
    END IF;

    IF OLD.eliminato_il IS NOT NULL AND NEW.eliminato_il IS NULL THEN
        RAISE EXCEPTION 'un documento eliminato non si ripristina da qui'
            USING ERRCODE = 'check_violation';
    END IF;

    IF OLD.eliminato_il IS NULL AND NEW.eliminato_il IS NOT NULL AND (
        EXISTS (SELECT 1 FROM norma.dichiarazioni_conformita WHERE documento_firmato_id = OLD.documento_id)
        OR EXISTS (SELECT 1 FROM norma.dico_allegati a
                   JOIN norma.dichiarazioni_conformita d ON d.dichiarazione_conformita_id = a.dichiarazione_conformita_id
                   WHERE a.documento_id = OLD.documento_id AND d.stato <> 'bozza')
    ) THEN
        RAISE EXCEPTION 'il documento fa parte di una dichiarazione di conformità emessa e non si elimina'
            USING ERRCODE = 'object_not_in_prerequisite_state';
    END IF;

    RETURN NEW;
END
$$;

-- L'entità collegata esiste ed è della stessa azienda del documento.
CREATE OR REPLACE FUNCTION documenti.controlla_entita()
RETURNS trigger
LANGUAGE plpgsql
AS $$
DECLARE
    v_esiste boolean;
BEGIN
    v_esiste := CASE NEW.entita
        WHEN 'impianto' THEN EXISTS (
            SELECT 1 FROM impianti.impianti WHERE impianto_id = NEW.entita_id AND azienda_id = NEW.azienda_id)
        WHEN 'azienda' THEN NEW.entita_id = NEW.azienda_id
        WHEN 'dichiarazione_conformita' THEN EXISTS (
            SELECT 1 FROM norma.dichiarazioni_conformita
            WHERE dichiarazione_conformita_id = NEW.entita_id AND azienda_id = NEW.azienda_id)
        ELSE false
    END;

    IF NOT v_esiste THEN
        RAISE EXCEPTION '% % non esiste in questa azienda', NEW.entita, NEW.entita_id
            USING ERRCODE = 'foreign_key_violation';
    END IF;

    RETURN NEW;
END
$$;

-- ---------------------------------------------------------------------------
-- Funzioni
-- ---------------------------------------------------------------------------

-- Bozza precompilata: committente e proprietario dall'impianto, fine lavori e
-- relazione dei materiali dall'intervento, un allegato per tipo, il certificato
-- dei requisiti già caricato nei dati aziendali.
CREATE FUNCTION norma.crea_dichiarazione(
    p_impianto_id   uuid,
    p_intervento_id uuid,
    p_ambito        text,
    p_tipologia     text)
RETURNS uuid
LANGUAGE plpgsql
AS $$
DECLARE
    v_impianto     impianti.impianti%ROWTYPE;
    v_tipologia    norma.dico_tipologie%ROWTYPE;
    v_proprietario uuid;
    v_id           uuid;
    v_certificato  uuid;
BEGIN
    SELECT * INTO v_impianto FROM impianti.impianti WHERE impianto_id = p_impianto_id AND eliminato_il IS NULL;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'impianto % non trovato', p_impianto_id
            USING ERRCODE = 'no_data_found';
    END IF;

    SELECT * INTO v_tipologia FROM norma.dico_tipologie
    WHERE codice = p_tipologia AND valido_dal <= current_date AND (valido_al IS NULL OR valido_al >= current_date);

    IF NOT FOUND THEN
        RAISE EXCEPTION 'tipologia dei lavori % non prevista', p_tipologia
            USING ERRCODE = 'check_violation';
    END IF;

    v_proprietario := coalesce(v_impianto.proprietario_cliente_id,
                               (SELECT cliente_id FROM anagrafica.sedi WHERE sede_id = v_impianto.sede_id));

    INSERT INTO norma.dichiarazioni_conformita (
        azienda_id, impianto_id, intervento_id, dico_ambito_id, dico_tipologia_id,
        descrizione_impianto, committente_cliente_id, proprietario_cliente_id, proprietario_indirizzo,
        relazione_materiali, data_fine_lavori, deposito_richiesto, creato_da)
    SELECT v_impianto.azienda_id, p_impianto_id, p_intervento_id, a.dico_ambito_id, v_tipologia.dico_tipologia_id,
           (SELECT nullif(btrim(i.descrizione), '') FROM lavoro.interventi i WHERE i.intervento_id = p_intervento_id),
           coalesce(v_impianto.responsabile_cliente_id, v_proprietario),
           v_proprietario,
           (SELECT btrim(s.indirizzo || ' ' || coalesce(s.civico, '')) || ', ' || s.cap || ' ' || s.comune || ' (' || s.provincia || ')'
            FROM anagrafica.sedi s
            WHERE s.cliente_id = v_proprietario AND s.eliminata_il IS NULL
            ORDER BY (s.sede_id = v_impianto.sede_id) DESC, s.creato_il
            LIMIT 1),
           (SELECT string_agg('- ' || r.descrizione || coalesce(' (' || r.codice || ')', '') || ': '
                              || trim_scale(r.quantita)::text || ' ' || r.unita, E'\n' ORDER BY r.posizione)
            FROM lavoro.interventi_righe r
            WHERE r.intervento_id = p_intervento_id AND r.tipo = 'materiale'),
           (SELECT (i.chiuso_il AT TIME ZONE 'Europe/Rome')::date FROM lavoro.interventi i WHERE i.intervento_id = p_intervento_id),
           v_tipologia.deposito_proposto,
           sec.utente_corrente()
    FROM norma.dico_ambiti a
    WHERE a.lettera = p_ambito
    RETURNING dichiarazione_conformita_id INTO v_id;

    IF v_id IS NULL THEN
        RAISE EXCEPTION 'ambito % non previsto dall''art. 1 del DM 37/08', p_ambito
            USING ERRCODE = 'check_violation';
    END IF;

    SELECT documento_id INTO v_certificato
    FROM documenti.documenti
    WHERE azienda_id = v_impianto.azienda_id AND entita = 'azienda' AND categoria = 'certificato_requisiti' AND eliminato_il IS NULL
    ORDER BY creato_il DESC
    LIMIT 1;

    INSERT INTO norma.dico_allegati (azienda_id, dichiarazione_conformita_id, dico_tipo_allegato_id, presente, documento_id, creato_da)
    SELECT v_impianto.azienda_id, v_id, t.dico_tipo_allegato_id,
           CASE t.codice
               WHEN 'certificato_requisiti' THEN v_certificato IS NOT NULL
               WHEN 'relazione_materiali' THEN true
               ELSE false
           END,
           CASE WHEN t.codice = 'certificato_requisiti' THEN v_certificato END,
           sec.utente_corrente()
    FROM norma.dico_tipi_allegato t
    WHERE t.obbligo <> 'facoltativo' AND t.valido_dal <= current_date AND (t.valido_al IS NULL OR t.valido_al >= current_date);

    RETURN v_id;
END
$$;

COMMENT ON FUNCTION norma.crea_dichiarazione(uuid, uuid, text, text) IS 'Crea la bozza di una dichiarazione di conformità precompilata da impianto e intervento';

-- Controlli prima dell'emissione: i bloccanti impediscono di emettere, gli
-- avvisi ricordano gli allegati che servono solo in certi casi (ADR 0009).
CREATE FUNCTION norma.verifica_dichiarazione(p_dichiarazione_id uuid)
RETURNS TABLE (codice text, bloccante boolean, messaggio text)
LANGUAGE sql
STABLE
AS $$
    WITH d AS (
        SELECT dc.*, a.lettera, t.codice AS tipologia, t.richiede_specifica AS tipologia_con_specifica,
               t.richiede_progetto AND a.progetto_previsto AS serve_progetto,
               u.richiede_specifica AS uso_con_specifica
        FROM norma.dichiarazioni_conformita dc
        JOIN norma.dico_ambiti a ON a.dico_ambito_id = dc.dico_ambito_id
        JOIN norma.dico_tipologie t ON t.dico_tipologia_id = dc.dico_tipologia_id
        LEFT JOIN norma.dico_usi_edificio u ON u.dico_uso_edificio_id = dc.dico_uso_edificio_id
        WHERE dc.dichiarazione_conformita_id = p_dichiarazione_id
    ),
    az AS (
        SELECT az.* FROM sec.aziende az JOIN d ON d.azienda_id = az.azienda_id
    ),
    al AS (
        SELECT t.codice, t.descrizione, t.obbligo, coalesce(bool_or(x.presente), false) AS presente
        FROM d
        CROSS JOIN norma.dico_tipi_allegato t
        LEFT JOIN norma.dico_allegati x ON x.dichiarazione_conformita_id = d.dichiarazione_conformita_id
                                        AND x.dico_tipo_allegato_id = t.dico_tipo_allegato_id
        WHERE t.obbligo <> 'facoltativo'
        GROUP BY t.codice, t.descrizione, t.obbligo, t.ordine
    )
    SELECT v.codice, v.bloccante, v.messaggio
    FROM (
        SELECT 1 AS ordine, 'impresa_dati' AS codice, true AS bloccante,
               'Mancano partita IVA o sede dell''impresa nei dati aziendali' AS messaggio
        FROM az WHERE az.partita_iva IS NULL OR az.indirizzo IS NULL OR az.comune IS NULL OR az.provincia IS NULL
        UNION ALL
        SELECT 2, 'impresa_iscrizione', true,
               'Manca l''iscrizione dell''impresa al registro delle imprese o all''albo delle imprese artigiane'
        FROM az WHERE az.registro_imprese_numero IS NULL AND az.albo_artigiani_numero IS NULL
        UNION ALL
        SELECT 3, 'descrizione_impianto', true, 'Manca la descrizione schematica dell''impianto'
        FROM d WHERE nullif(btrim(d.descrizione_impianto), '') IS NULL
        UNION ALL
        SELECT 4, 'tipologia_specifica', true, 'Specificare la tipologia dei lavori indicata come altro'
        FROM d WHERE d.tipologia_con_specifica AND nullif(btrim(d.tipologia_specifica), '') IS NULL
        UNION ALL
        SELECT 5, 'tipo_gas', true, 'Per un impianto a gas va indicato il tipo di gas'
        FROM d WHERE d.lettera = 'e' AND d.dico_tipo_gas_id IS NULL
        UNION ALL
        SELECT 6, 'committente', true, 'Manca il committente'
        FROM d WHERE d.committente_cliente_id IS NULL
        UNION ALL
        SELECT 7, 'proprietario', true, 'Manca il proprietario dei locali'
        FROM d WHERE d.proprietario_cliente_id IS NULL
        UNION ALL
        SELECT 8, 'uso_edificio', true, 'Manca l''uso dell''edificio'
        FROM d WHERE d.dico_uso_edificio_id IS NULL OR (d.uso_con_specifica AND nullif(btrim(d.uso_specifica), '') IS NULL)
        UNION ALL
        SELECT 9, 'data_fine_lavori', true, 'Manca la data di fine dei lavori'
        FROM d WHERE d.data_fine_lavori IS NULL
        UNION ALL
        SELECT 10, 'controllo', true, 'Il controllo dell''impianto ai fini della sicurezza e della funzionalità deve avere esito positivo'
        FROM d WHERE NOT d.controllo_esito_positivo
        UNION ALL
        SELECT 11, 'progetto_redatto_da', true, 'Indicare chi ha redatto il progetto rispettato'
        FROM d WHERE d.rispettato_progetto AND nullif(btrim(d.progetto_redatto_da), '') IS NULL
        UNION ALL
        SELECT 12, 'norme_tecniche', true, 'Indicare la norma tecnica seguita'
        FROM d WHERE d.seguita_norma_tecnica AND nullif(btrim(d.norme_tecniche), '') IS NULL
        UNION ALL
        SELECT 13, 'dichiarante', true, 'Il dichiarante deve essere un utente con il ruolo di titolare'
        FROM d WHERE d.dichiarante_utente_id IS NULL OR NOT norma.ha_ruolo(d.dichiarante_utente_id, 'titolare')
        UNION ALL
        SELECT 14, 'responsabile_tecnico', true, 'Il responsabile tecnico deve essere un utente con quel ruolo'
        FROM d WHERE d.responsabile_tecnico_id IS NULL OR NOT norma.ha_ruolo(d.responsabile_tecnico_id, 'responsabile_tecnico')
        UNION ALL
        SELECT 15, 'relazione_materiali', true, 'Manca la relazione con le tipologie dei materiali utilizzati'
        FROM d WHERE nullif(btrim(d.relazione_materiali), '') IS NULL
        UNION ALL
        SELECT 16, 'allegato_' || al.codice, true, 'Manca l''allegato obbligatorio: ' || al.descrizione
        FROM al WHERE al.obbligo = 'sempre' AND NOT al.presente
        UNION ALL
        SELECT 17, 'allegato_progetto', true,
               'Per questi lavori serve il progetto o almeno lo schema dell''impianto (DM 37/08, artt. 5 e 7)'
        FROM d WHERE d.serve_progetto
          AND NOT EXISTS (SELECT 1 FROM al WHERE al.obbligo = 'progetto' AND al.presente)
        UNION ALL
        SELECT 18, 'allegato_' || al.codice, false, 'Verificare se serve: ' || al.descrizione
        FROM al WHERE al.obbligo = 'se_ricorre' AND NOT al.presente
    ) v
    ORDER BY v.ordine, v.codice
$$;

COMMENT ON FUNCTION norma.verifica_dichiarazione(uuid) IS 'Errori bloccanti e avvisi di una dichiarazione prima dell''emissione';

-- Bozza -> emessa: numero per azienda e anno, fotografia dei dati, termine del deposito.
CREATE FUNCTION norma.emetti_dichiarazione(p_dichiarazione_id uuid, p_versione integer)
RETURNS boolean
LANGUAGE plpgsql
AS $$
DECLARE
    v_dichiarazione norma.dichiarazioni_conformita%ROWTYPE;
    v_errori        text;
    v_oggi          date := (now() AT TIME ZONE 'Europe/Rome')::date;
    v_anno          integer := extract(year FROM (now() AT TIME ZONE 'Europe/Rome'))::integer;
BEGIN
    SELECT * INTO v_dichiarazione FROM norma.dichiarazioni_conformita
    WHERE dichiarazione_conformita_id = p_dichiarazione_id FOR UPDATE;

    IF NOT FOUND OR v_dichiarazione.versione <> p_versione THEN
        RETURN false;
    END IF;

    IF v_dichiarazione.stato <> 'bozza' THEN
        RAISE EXCEPTION 'si emette solo una dichiarazione in bozza, non %', v_dichiarazione.stato
            USING ERRCODE = 'object_not_in_prerequisite_state';
    END IF;

    SELECT string_agg(v.messaggio, '; ') INTO v_errori
    FROM norma.verifica_dichiarazione(p_dichiarazione_id) v WHERE v.bloccante;

    IF v_errori IS NOT NULL THEN
        RAISE EXCEPTION 'la dichiarazione ha errori bloccanti: %', v_errori
            USING ERRCODE = 'check_violation';
    END IF;

    UPDATE norma.dichiarazioni_conformita dc
    SET stato            = 'emessa',
        anno             = v_anno,
        numero           = commerciale.prossimo_numero(dc.azienda_id, 'dichiarazione_conformita', v_anno),
        emessa_il        = now(),
        emessa_da        = sec.utente_corrente(),
        termine_deposito = CASE WHEN dc.deposito_richiesto THEN dc.data_fine_lavori + 30 END,
        modificato_da    = sec.utente_corrente(),
        dati_emissione   = (
            SELECT jsonb_build_object(
                'data', v_oggi,
                'impresa', jsonb_strip_nulls(jsonb_build_object(
                    'ragione_sociale', az.ragione_sociale, 'partita_iva', az.partita_iva, 'settore', az.settore_attivita,
                    'indirizzo', az.indirizzo, 'comune', az.comune, 'provincia', az.provincia, 'cap', az.cap, 'telefono', az.telefono,
                    'registro_imprese_cciaa', az.registro_imprese_cciaa, 'registro_imprese_numero', az.registro_imprese_numero,
                    'albo_artigiani_provincia', az.albo_artigiani_provincia, 'albo_artigiani_numero', az.albo_artigiani_numero)),
                'committente', (SELECT CASE WHEN c.tipo = 'privato' THEN btrim(c.cognome || ' ' || c.nome) ELSE c.denominazione END
                                FROM anagrafica.clienti c WHERE c.cliente_id = dc.committente_cliente_id),
                'proprietario', jsonb_strip_nulls(jsonb_build_object(
                    'nome', (SELECT CASE WHEN c.tipo = 'privato' THEN btrim(c.cognome || ' ' || c.nome) ELSE c.denominazione END
                             FROM anagrafica.clienti c WHERE c.cliente_id = dc.proprietario_cliente_id),
                    'indirizzo', dc.proprietario_indirizzo)),
                'luogo', jsonb_strip_nulls(jsonb_build_object(
                    'indirizzo', s.indirizzo, 'civico', s.civico, 'cap', s.cap, 'comune', s.comune, 'provincia', s.provincia,
                    'scala', dc.scala, 'piano', dc.piano, 'interno', dc.interno)),
                'dichiarante', (SELECT btrim(u.nome || ' ' || u.cognome) FROM sec.utenti u WHERE u.utente_id = dc.dichiarante_utente_id),
                'responsabile_tecnico', (SELECT btrim(u.nome || ' ' || u.cognome) FROM sec.utenti u WHERE u.utente_id = dc.responsabile_tecnico_id))
            FROM sec.aziende az, impianti.impianti i JOIN anagrafica.sedi s ON s.sede_id = i.sede_id
            WHERE az.azienda_id = dc.azienda_id AND i.impianto_id = dc.impianto_id)
    WHERE dc.dichiarazione_conformita_id = p_dichiarazione_id;

    RETURN true;
END
$$;

COMMENT ON FUNCTION norma.emetti_dichiarazione(uuid, integer) IS 'Emette una bozza senza errori bloccanti: numero, dati bloccati, termine del deposito';

-- Emessa -> firmata: il PDF con le firme è caricato sulla dichiarazione.
CREATE FUNCTION norma.registra_firma_dichiarazione(p_dichiarazione_id uuid, p_versione integer, p_documento_id uuid)
RETURNS boolean
LANGUAGE plpgsql
AS $$
DECLARE
    v_dichiarazione norma.dichiarazioni_conformita%ROWTYPE;
BEGIN
    SELECT * INTO v_dichiarazione FROM norma.dichiarazioni_conformita
    WHERE dichiarazione_conformita_id = p_dichiarazione_id FOR UPDATE;

    IF NOT FOUND OR v_dichiarazione.versione <> p_versione THEN
        RETURN false;
    END IF;

    IF v_dichiarazione.stato <> 'emessa' THEN
        RAISE EXCEPTION 'si registra la firma solo di una dichiarazione emessa, non %', v_dichiarazione.stato
            USING ERRCODE = 'object_not_in_prerequisite_state';
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM documenti.documenti
        WHERE documento_id = p_documento_id AND entita = 'dichiarazione_conformita' AND entita_id = p_dichiarazione_id
          AND categoria = 'dichiarazione_firmata' AND eliminato_il IS NULL
    ) THEN
        RAISE EXCEPTION 'il documento non è la copia firmata caricata su questa dichiarazione'
            USING ERRCODE = 'foreign_key_violation';
    END IF;

    UPDATE norma.dichiarazioni_conformita
    SET stato = 'firmata', documento_firmato_id = p_documento_id, firmata_il = now(), firmata_da = sec.utente_corrente(),
        modificato_da = sec.utente_corrente()
    WHERE dichiarazione_conformita_id = p_dichiarazione_id;

    RETURN true;
END
$$;

-- Deposito allo sportello unico per l'edilizia (art. 11), una volta sola.
CREATE FUNCTION norma.segna_deposito_dichiarazione(p_dichiarazione_id uuid, p_versione integer, p_data date, p_protocollo text)
RETURNS boolean
LANGUAGE plpgsql
AS $$
DECLARE
    v_dichiarazione norma.dichiarazioni_conformita%ROWTYPE;
BEGIN
    SELECT * INTO v_dichiarazione FROM norma.dichiarazioni_conformita
    WHERE dichiarazione_conformita_id = p_dichiarazione_id FOR UPDATE;

    IF NOT FOUND OR v_dichiarazione.versione <> p_versione THEN
        RETURN false;
    END IF;

    IF v_dichiarazione.stato <> 'firmata' OR NOT v_dichiarazione.deposito_richiesto OR v_dichiarazione.depositata_il IS NOT NULL THEN
        RAISE EXCEPTION 'si segna il deposito solo di una dichiarazione firmata, da depositare e non ancora depositata'
            USING ERRCODE = 'object_not_in_prerequisite_state';
    END IF;

    IF p_data IS NULL OR p_data < v_dichiarazione.data_fine_lavori OR p_data > (now() AT TIME ZONE 'Europe/Rome')::date THEN
        RAISE EXCEPTION 'la data del deposito va tra la fine dei lavori e oggi'
            USING ERRCODE = 'check_violation';
    END IF;

    UPDATE norma.dichiarazioni_conformita
    SET depositata_il = p_data, protocollo_deposito = nullif(btrim(p_protocollo), ''), modificato_da = sec.utente_corrente()
    WHERE dichiarazione_conformita_id = p_dichiarazione_id;

    RETURN true;
END
$$;

-- Emessa o firmata -> annullata, con un motivo. La bozza invece si elimina.
CREATE FUNCTION norma.annulla_dichiarazione(p_dichiarazione_id uuid, p_versione integer, p_motivo text)
RETURNS boolean
LANGUAGE plpgsql
AS $$
DECLARE
    v_dichiarazione norma.dichiarazioni_conformita%ROWTYPE;
BEGIN
    SELECT * INTO v_dichiarazione FROM norma.dichiarazioni_conformita
    WHERE dichiarazione_conformita_id = p_dichiarazione_id FOR UPDATE;

    IF NOT FOUND OR v_dichiarazione.versione <> p_versione THEN
        RETURN false;
    END IF;

    IF v_dichiarazione.stato NOT IN ('emessa', 'firmata') THEN
        RAISE EXCEPTION 'si annulla solo una dichiarazione emessa o firmata, non %', v_dichiarazione.stato
            USING ERRCODE = 'object_not_in_prerequisite_state';
    END IF;

    UPDATE norma.dichiarazioni_conformita
    SET stato = 'annullata', annullata_il = now(), annullata_da = sec.utente_corrente(),
        motivo_annullamento = nullif(btrim(p_motivo), ''), modificato_da = sec.utente_corrente()
    WHERE dichiarazione_conformita_id = p_dichiarazione_id;

    RETURN true;
END
$$;

-- ---------------------------------------------------------------------------
-- Row-Level Security e privilegi
-- ---------------------------------------------------------------------------

ALTER TABLE norma.dichiarazioni_conformita ENABLE ROW LEVEL SECURITY;
ALTER TABLE norma.dico_allegati            ENABLE ROW LEVEL SECURITY;

CREATE POLICY rls_dichiarazioni_conformita ON norma.dichiarazioni_conformita TO app_api
    USING (azienda_id = sec.azienda_corrente()) WITH CHECK (azienda_id = sec.azienda_corrente());
CREATE POLICY rls_dico_allegati ON norma.dico_allegati TO app_api
    USING (azienda_id = sec.azienda_corrente()) WITH CHECK (azienda_id = sec.azienda_corrente());

GRANT SELECT ON norma.dico_ambiti, norma.dico_tipologie, norma.dico_usi_edificio, norma.dico_tipi_gas, norma.dico_tipi_allegato TO app_api;
-- DELETE solo per le bozze: lo controlla il trigger.
GRANT SELECT, INSERT, UPDATE, DELETE ON norma.dichiarazioni_conformita TO app_api;
GRANT SELECT, INSERT, UPDATE, DELETE ON norma.dico_allegati TO app_api;

REVOKE EXECUTE ON FUNCTION
    norma.ha_ruolo(uuid, text),
    norma.crea_dichiarazione(uuid, uuid, text, text),
    norma.verifica_dichiarazione(uuid),
    norma.emetti_dichiarazione(uuid, integer),
    norma.registra_firma_dichiarazione(uuid, integer, uuid),
    norma.segna_deposito_dichiarazione(uuid, integer, date, text),
    norma.annulla_dichiarazione(uuid, integer, text)
FROM PUBLIC;
GRANT EXECUTE ON FUNCTION
    norma.ha_ruolo(uuid, text),
    norma.crea_dichiarazione(uuid, uuid, text, text),
    norma.verifica_dichiarazione(uuid),
    norma.emetti_dichiarazione(uuid, integer),
    norma.registra_firma_dichiarazione(uuid, integer, uuid),
    norma.segna_deposito_dichiarazione(uuid, integer, date, text),
    norma.annulla_dichiarazione(uuid, integer, text)
TO app_api;
