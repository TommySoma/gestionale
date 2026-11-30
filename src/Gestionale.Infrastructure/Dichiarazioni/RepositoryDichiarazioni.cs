using System.Text.Json;
using Dapper;
using Gestionale.Application.Anagrafica;
using Gestionale.Application.Dichiarazioni;
using Gestionale.Domain.Dichiarazioni;
using Gestionale.Infrastructure.Anagrafica;
using Npgsql;

namespace Gestionale.Infrastructure.Dichiarazioni;

/// <summary>
/// Dichiarazioni di conformità con Dapper (ADR 0009). Precompilazione, controlli,
/// numerazione, firma, deposito e annullamento li fanno le funzioni del database
/// (migrazione 0016); qui si controllano esistenza, stato e versione letta.
/// </summary>
public sealed class RepositoryDichiarazioni(Database.Database db) : IRepositoryDichiarazioni
{
    private const string ViolazioneChiave = "23503";
    private const string ViolazioneVincolo = "23514";
    private const string StatoNonAmmesso = "55000";

    private const string Validita = "valido_dal <= current_date AND (valido_al IS NULL OR valido_al >= current_date)";

    private const string Luogo = "btrim(s.indirizzo || ' ' || coalesce(s.civico, '')) || ', ' || s.cap || ' ' || s.comune || ' (' || s.provincia || ')'";

    // Con l'ambito "propri" il Tecnico vede le dichiarazioni dei suoi interventi.
    private const string Visibile = """
        (@soloTecnico::uuid IS NULL OR EXISTS (
         SELECT 1 FROM lavoro.interventi x WHERE x.intervento_id = d.intervento_id AND x.tecnico_utente_id = @soloTecnico))
        """;

    private const string Unioni = """
        FROM norma.dichiarazioni_conformita d
        JOIN norma.dico_ambiti a ON a.dico_ambito_id = d.dico_ambito_id
        JOIN norma.dico_tipologie t ON t.dico_tipologia_id = d.dico_tipologia_id
        JOIN impianti.impianti i ON i.impianto_id = d.impianto_id
        JOIN anagrafica.sedi s ON s.sede_id = i.sede_id
        """;

    public Task<CatalogoDichiarazioni> CatalogoAsync(Contesto contesto, CancellationToken ct) =>
        Esegui(contesto, async (c, t) => new CatalogoDichiarazioni
        {
            Ambiti = await VociAsync(c, t,
                $"SELECT lettera AS codice, descrizione, gestito, progetto_previsto AS richiede_progetto, fonte FROM norma.dico_ambiti WHERE {Validita} ORDER BY lettera", ct),
            Tipologie = await VociAsync(c, t,
                $"""
                SELECT codice, descrizione, richiede_specifica, richiede_progetto, deposito_proposto, fonte
                FROM norma.dico_tipologie WHERE {Validita} ORDER BY ordine
                """, ct),
            UsiEdificio = await VociAsync(c, t,
                $"SELECT codice, descrizione, richiede_specifica, fonte FROM norma.dico_usi_edificio WHERE {Validita} ORDER BY ordine", ct),
            TipiGas = await VociAsync(c, t,
                $"SELECT codice, descrizione, fonte FROM norma.dico_tipi_gas WHERE {Validita} ORDER BY ordine", ct),
            TipiAllegato = await VociAsync(c, t,
                $"SELECT codice, descrizione, obbligo, fonte FROM norma.dico_tipi_allegato WHERE {Validita} ORDER BY ordine", ct),
        }, ct);

    public Task<IReadOnlyList<Firmatario>> FirmatariAsync(Contesto contesto, CancellationToken ct) =>
        Esegui<IReadOnlyList<Firmatario>>(contesto, async (c, t) => [.. await c.QueryAsync<Firmatario>(Comando(
            """
            SELECT u.utente_id, btrim(u.nome || ' ' || u.cognome) AS nome,
                   norma.ha_ruolo(u.utente_id, 'titolare') AS titolare,
                   norma.ha_ruolo(u.utente_id, 'responsabile_tecnico') AS responsabile_tecnico
            FROM sec.utenti u
            WHERE u.stato = 'attivo'
              AND (norma.ha_ruolo(u.utente_id, 'titolare') OR norma.ha_ruolo(u.utente_id, 'responsabile_tecnico'))
            ORDER BY u.cognome, u.nome, u.utente_id
            """,
            null, t, ct))], ct);

    public Task<IReadOnlyList<SintesiDichiarazione>> ElencoAsync(Contesto contesto, FiltroDichiarazioni filtro, Guid? soloTecnico, CancellationToken ct) =>
        Esegui<IReadOnlyList<SintesiDichiarazione>>(contesto, async (c, t) => [.. await c.QueryAsync<SintesiDichiarazione>(Comando(
            $"""
            SELECT d.dichiarazione_conformita_id, d.anno, d.numero, d.impianto_id, d.intervento_id, a.lettera AS ambito, t.codice AS tipologia,
                   d.stato, (SELECT CASE WHEN cl.tipo = 'privato' THEN btrim(cl.cognome || ' ' || cl.nome) ELSE cl.denominazione END
                             FROM anagrafica.clienti cl WHERE cl.cliente_id = d.committente_cliente_id) AS committente,
                   {Luogo} AS luogo, d.data_fine_lavori, d.emessa_il, d.deposito_richiesto, d.termine_deposito, d.depositata_il, d.versione
            {Unioni}
            WHERE (@ImpiantoId::uuid IS NULL OR d.impianto_id = @ImpiantoId)
              AND (@InterventoId::uuid IS NULL OR d.intervento_id = @InterventoId)
              AND (@Stato::text IS NULL OR d.stato = @Stato)
              AND {Visibile}
            ORDER BY d.stato = 'bozza' DESC, d.anno DESC NULLS FIRST, d.numero DESC NULLS FIRST, d.creato_il DESC
            """,
            new { filtro.ImpiantoId, filtro.InterventoId, filtro.Stato, soloTecnico }, t, ct))], ct);

    public Task<Dichiarazione?> DichiarazioneAsync(Contesto contesto, Guid dichiarazioneId, Guid? soloTecnico, CancellationToken ct) =>
        Esegui(contesto, async (c, t) =>
        {
            var dichiarazione = await c.QuerySingleOrDefaultAsync<Dichiarazione>(Comando(
                $"""
                SELECT d.dichiarazione_conformita_id, d.anno, d.numero, d.impianto_id, d.intervento_id, a.lettera AS ambito, t.codice AS tipologia,
                       d.tipologia_specifica, d.descrizione_impianto,
                       (SELECT g.codice FROM norma.dico_tipi_gas g WHERE g.dico_tipo_gas_id = d.dico_tipo_gas_id) AS tipo_gas,
                       d.potenza_impegnabile_kw, d.committente_cliente_id, d.proprietario_cliente_id, d.proprietario_indirizzo,
                       (SELECT CASE WHEN cl.tipo = 'privato' THEN btrim(cl.cognome || ' ' || cl.nome) ELSE cl.denominazione END
                        FROM anagrafica.clienti cl WHERE cl.cliente_id = d.committente_cliente_id) AS committente,
                       (SELECT CASE WHEN cl.tipo = 'privato' THEN btrim(cl.cognome || ' ' || cl.nome) ELSE cl.denominazione END
                        FROM anagrafica.clienti cl WHERE cl.cliente_id = d.proprietario_cliente_id) AS proprietario,
                       {Luogo} AS luogo, d.scala, d.piano, d.interno,
                       (SELECT u.codice FROM norma.dico_usi_edificio u WHERE u.dico_uso_edificio_id = d.dico_uso_edificio_id) AS uso_edificio,
                       d.uso_specifica, d.rispettato_progetto, d.progetto_redatto_da, d.seguita_norma_tecnica, d.norme_tecniche,
                       d.materiali_idonei, d.controllo_esito_positivo, d.relazione_materiali, d.data_fine_lavori,
                       d.dichiarante_utente_id, d.responsabile_tecnico_id, d.stato, d.emessa_il, d.documento_firmato_id, d.firmata_il,
                       d.deposito_richiesto, d.termine_deposito, d.depositata_il, d.protocollo_deposito, d.annullata_il,
                       d.motivo_annullamento, d.versione
                {Unioni}
                WHERE d.dichiarazione_conformita_id = @dichiarazioneId AND {Visibile}
                """,
                new { dichiarazioneId, soloTecnico }, t, ct));
            if (dichiarazione is null)
            {
                return null;
            }

            var datiEmissione = await c.ExecuteScalarAsync<string?>(Comando(
                "SELECT dati_emissione::text FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = @dichiarazioneId",
                new { dichiarazioneId }, t, ct));
            if (datiEmissione is not null)
            {
                using var documento = JsonDocument.Parse(datiEmissione);
                dichiarazione.DatiEmissione = documento.RootElement.Clone();
            }

            dichiarazione.Allegati = [.. await c.QueryAsync<AllegatoDichiarazione>(Comando(
                """
                SELECT x.dico_allegato_id, ta.codice AS tipo_allegato, ta.descrizione AS descrizione_tipo, ta.obbligo, x.presente,
                       x.documento_id, doc.nome_originale AS nome_documento, x.descrizione
                FROM norma.dico_allegati x
                JOIN norma.dico_tipi_allegato ta ON ta.dico_tipo_allegato_id = x.dico_tipo_allegato_id
                LEFT JOIN documenti.documenti doc ON doc.documento_id = x.documento_id
                WHERE x.dichiarazione_conformita_id = @dichiarazioneId
                ORDER BY ta.ordine, x.creato_il, x.dico_allegato_id
                """,
                new { dichiarazioneId }, t, ct))];

            if (dichiarazione.Stato == StatiDichiarazione.Bozza)
            {
                dichiarazione.Verifica = [.. await c.QueryAsync<VoceVerifica>(Comando(
                    "SELECT codice, bloccante, messaggio FROM norma.verifica_dichiarazione(@dichiarazioneId)",
                    new { dichiarazioneId }, t, ct))];
            }

            return dichiarazione;
        }, ct);

    public Task<StampaDichiarazione?> StampaAsync(Contesto contesto, Guid dichiarazioneId, Guid? soloTecnico, CancellationToken ct) =>
        Esegui(contesto, async (c, t) =>
        {
            const string Nome = "CASE WHEN cl.tipo = 'privato' THEN btrim(cl.cognome || ' ' || cl.nome) ELSE cl.denominazione END";
            var stampa = await c.QuerySingleOrDefaultAsync<StampaDichiarazione>(Comando(
                $"""
                SELECT d.anno, d.numero, d.stato, (d.dati_emissione ->> 'data')::date AS data_emissione, d.motivo_annullamento,
                       a.lettera AS ambito, a.descrizione AS descrizione_ambito, t.codice AS tipologia, d.tipologia_specifica,
                       d.descrizione_impianto,
                       (SELECT g.descrizione FROM norma.dico_tipi_gas g WHERE g.dico_tipo_gas_id = d.dico_tipo_gas_id) AS tipo_gas,
                       d.potenza_impegnabile_kw,
                       {Bloccato("impresa,ragione_sociale", "az.ragione_sociale")} AS ragione_sociale,
                       {Bloccato("impresa,settore", "az.settore_attivita")} AS settore_attivita,
                       {Bloccato("impresa,indirizzo", "az.indirizzo")} AS indirizzo_impresa,
                       {Bloccato("impresa,cap", "az.cap")} AS cap_impresa,
                       {Bloccato("impresa,comune", "az.comune")} AS comune_impresa,
                       {Bloccato("impresa,provincia", "az.provincia")} AS provincia_impresa,
                       {Bloccato("impresa,telefono", "az.telefono")} AS telefono_impresa,
                       {Bloccato("impresa,partita_iva", "az.partita_iva")} AS partita_iva,
                       {Bloccato("impresa,registro_imprese_cciaa", "az.registro_imprese_cciaa")} AS registro_imprese_cciaa,
                       {Bloccato("impresa,registro_imprese_numero", "az.registro_imprese_numero")} AS registro_imprese_numero,
                       {Bloccato("impresa,albo_artigiani_provincia", "az.albo_artigiani_provincia")} AS albo_artigiani_provincia,
                       {Bloccato("impresa,albo_artigiani_numero", "az.albo_artigiani_numero")} AS albo_artigiani_numero,
                       {Bloccato("committente", $"(SELECT {Nome} FROM anagrafica.clienti cl WHERE cl.cliente_id = d.committente_cliente_id)")} AS committente,
                       {Bloccato("proprietario,nome", $"(SELECT {Nome} FROM anagrafica.clienti cl WHERE cl.cliente_id = d.proprietario_cliente_id)")} AS proprietario,
                       {Bloccato("proprietario,indirizzo", "d.proprietario_indirizzo")} AS proprietario_indirizzo,
                       {Bloccato("luogo,indirizzo", "s.indirizzo")} AS indirizzo_luogo,
                       {Bloccato("luogo,civico", "s.civico")} AS civico_luogo,
                       {Bloccato("luogo,cap", "s.cap")} AS cap_luogo,
                       {Bloccato("luogo,comune", "s.comune")} AS comune_luogo,
                       {Bloccato("luogo,provincia", "s.provincia")} AS provincia_luogo,
                       d.scala, d.piano, d.interno,
                       (SELECT u.descrizione FROM norma.dico_usi_edificio u WHERE u.dico_uso_edificio_id = d.dico_uso_edificio_id) AS uso_edificio,
                       d.uso_specifica, d.rispettato_progetto, d.progetto_redatto_da, d.seguita_norma_tecnica, d.norme_tecniche,
                       d.materiali_idonei, d.controllo_esito_positivo, d.relazione_materiali, d.data_fine_lavori,
                       {Bloccato("dichiarante", "(SELECT btrim(u.nome || ' ' || u.cognome) FROM sec.utenti u WHERE u.utente_id = d.dichiarante_utente_id)")} AS dichiarante,
                       {Bloccato("responsabile_tecnico", "(SELECT btrim(u.nome || ' ' || u.cognome) FROM sec.utenti u WHERE u.utente_id = d.responsabile_tecnico_id)")} AS responsabile_tecnico
                {Unioni}
                JOIN sec.aziende az ON az.azienda_id = d.azienda_id
                WHERE d.dichiarazione_conformita_id = @dichiarazioneId AND {Visibile}
                """,
                new { dichiarazioneId, soloTecnico }, t, ct));
            if (stampa is null)
            {
                return null;
            }

            stampa.Allegati = [.. await c.QueryAsync<AllegatoDichiarazione>(Comando(
                """
                SELECT x.dico_allegato_id, ta.codice AS tipo_allegato, ta.descrizione AS descrizione_tipo, ta.obbligo, x.presente,
                       x.documento_id, doc.nome_originale AS nome_documento, x.descrizione
                FROM norma.dico_allegati x
                JOIN norma.dico_tipi_allegato ta ON ta.dico_tipo_allegato_id = x.dico_tipo_allegato_id
                LEFT JOIN documenti.documenti doc ON doc.documento_id = x.documento_id
                WHERE x.dichiarazione_conformita_id = @dichiarazioneId
                ORDER BY ta.ordine, x.creato_il, x.dico_allegato_id
                """,
                new { dichiarazioneId }, t, ct))];
            return stampa;
        }, ct);

    // Dopo l'emissione vale la copia in dati_emissione (anche quando un dato manca); in bozza il dato corrente.
    private static string Bloccato(string percorso, string corrente) =>
        "CASE WHEN d.dati_emissione IS NULL THEN " + corrente + " ELSE d.dati_emissione #>> '{" + percorso + "}' END";

    public Task<EsitoDichiarazione> CreaAsync(Contesto contesto, DatiNuovaDichiarazione dati, CancellationToken ct) =>
        Scrivi(contesto, ErroreDichiarazione.InterventoNonValido, async (c, t) =>
        {
            var controllo = await c.QuerySingleAsync<(bool Impianto, bool Intervento, bool Tipologia)>(Comando(
                $"""
                SELECT EXISTS (SELECT 1 FROM impianti.impianti WHERE impianto_id = @ImpiantoId AND eliminato_il IS NULL),
                       @InterventoId::uuid IS NULL OR EXISTS (
                           SELECT 1 FROM lavoro.interventi WHERE intervento_id = @InterventoId AND impianto_id = @ImpiantoId
                                                            AND stato = 'completato' AND tipo <> 'sopralluogo'),
                       EXISTS (SELECT 1 FROM norma.dico_tipologie WHERE codice = @Tipologia AND {Validita})
                """,
                dati, t, ct));
            if (!controllo.Impianto)
            {
                return new EsitoDichiarazione.NonTrovata();
            }

            var errori = new List<ErroreDichiarazione>();
            if (!controllo.Intervento)
            {
                errori.Add(ErroreDichiarazione.InterventoNonValido);
            }

            if (!controllo.Tipologia)
            {
                errori.Add(ErroreDichiarazione.TipologiaNonValida);
            }

            if (errori.Count > 0)
            {
                return new EsitoDichiarazione.NonValida(errori);
            }

            var id = await c.ExecuteScalarAsync<Guid>(Comando(
                "SELECT norma.crea_dichiarazione(@ImpiantoId, @InterventoId, @Ambito, @Tipologia)", dati, t, ct));
            return new EsitoDichiarazione.Riuscita(id, 1);
        }, ct);

    public Task<EsitoDichiarazione> AggiornaAsync(Contesto contesto, Guid dichiarazioneId, int versione, DatiDichiarazione dati, CancellationToken ct) =>
        Scrivi(contesto, ErroreDichiarazione.SoggettoNonValido, async (c, t) =>
        {
            if (await ControllaAsync(c, t, dichiarazioneId, versione, [StatiDichiarazione.Bozza], ct) is { } esito)
            {
                return esito;
            }

            var voci = await c.QuerySingleAsync<(Guid? Tipologia, Guid? Gas, Guid? Uso)>(Comando(
                $"""
                SELECT (SELECT dico_tipologia_id FROM norma.dico_tipologie WHERE codice = @Tipologia AND {Validita}),
                       (SELECT dico_tipo_gas_id FROM norma.dico_tipi_gas WHERE codice = @TipoGas AND {Validita}),
                       (SELECT dico_uso_edificio_id FROM norma.dico_usi_edificio WHERE codice = @UsoEdificio AND {Validita})
                """,
                dati, t, ct));
            var errori = new List<ErroreDichiarazione>();
            if (voci.Tipologia is null)
            {
                errori.Add(ErroreDichiarazione.TipologiaNonValida);
            }

            if (dati.TipoGas is not null && voci.Gas is null)
            {
                errori.Add(ErroreDichiarazione.TipoGasNonValido);
            }

            if (dati.UsoEdificio is not null && voci.Uso is null)
            {
                errori.Add(ErroreDichiarazione.UsoEdificioNonValido);
            }

            if (errori.Count > 0)
            {
                return new EsitoDichiarazione.NonValida(errori);
            }

            var riga = await c.QuerySingleAsync<RigaScritta>(Comando(
                """
                UPDATE norma.dichiarazioni_conformita
                SET dico_tipologia_id = @tipologiaId, tipologia_specifica = @TipologiaSpecifica, descrizione_impianto = @DescrizioneImpianto,
                    dico_tipo_gas_id = @gasId, potenza_impegnabile_kw = @PotenzaImpegnabileKw,
                    committente_cliente_id = @CommittenteClienteId, proprietario_cliente_id = @ProprietarioClienteId,
                    proprietario_indirizzo = @ProprietarioIndirizzo, scala = @Scala, piano = @Piano, interno = @Interno,
                    dico_uso_edificio_id = @usoId, uso_specifica = @UsoSpecifica,
                    rispettato_progetto = @RispettatoProgetto, progetto_redatto_da = @ProgettoRedattoDa,
                    seguita_norma_tecnica = @SeguitaNormaTecnica, norme_tecniche = @NormeTecniche,
                    materiali_idonei = @MaterialiIdonei, controllo_esito_positivo = @ControlloEsitoPositivo,
                    relazione_materiali = @RelazioneMateriali, data_fine_lavori = @DataFineLavori,
                    dichiarante_utente_id = @DichiaranteUtenteId, responsabile_tecnico_id = @ResponsabileTecnicoId,
                    deposito_richiesto = @DepositoRichiesto, modificato_da = @utenteId
                WHERE dichiarazione_conformita_id = @dichiarazioneId
                RETURNING dichiarazione_conformita_id AS id, versione
                """,
                new DynamicParameters(dati).Con(new
                {
                    dichiarazioneId,
                    tipologiaId = voci.Tipologia,
                    gasId = voci.Gas,
                    usoId = voci.Uso,
                    utenteId = contesto.UtenteId,
                }), t, ct));
            return new EsitoDichiarazione.Riuscita(riga.Id, riga.Versione);
        }, ct);

    public Task<EsitoDichiarazione> SalvaAllegatiAsync(
        Contesto contesto, Guid dichiarazioneId, int versione, IReadOnlyList<DatiAllegato> allegati, CancellationToken ct) =>
        Scrivi(contesto, ErroreDichiarazione.DocumentoAllegatoNonValido, async (c, t) =>
        {
            if (await ControllaAsync(c, t, dichiarazioneId, versione, [StatiDichiarazione.Bozza], ct) is { } esito)
            {
                return esito;
            }

            var tipi = (await c.QueryAsync<(string Codice, Guid Id)>(Comando(
                $"SELECT codice, dico_tipo_allegato_id FROM norma.dico_tipi_allegato WHERE {Validita}", null, t, ct)))
                .ToDictionary(v => v.Codice, v => v.Id, StringComparer.Ordinal);
            if (allegati.Any(a => !tipi.ContainsKey(a.TipoAllegato!)))
            {
                return new EsitoDichiarazione.NonValida([ErroreDichiarazione.TipoAllegatoNonValido]);
            }

            await c.ExecuteAsync(Comando(
                "DELETE FROM norma.dico_allegati WHERE dichiarazione_conformita_id = @dichiarazioneId", new { dichiarazioneId }, t, ct));
            foreach (var allegato in allegati)
            {
                await c.ExecuteAsync(Comando(
                    """
                    INSERT INTO norma.dico_allegati (azienda_id, dichiarazione_conformita_id, dico_tipo_allegato_id, presente, documento_id, descrizione, creato_da)
                    VALUES (@aziendaId, @dichiarazioneId, @tipoId, @Presente, @DocumentoId, @Descrizione, @utenteId)
                    """,
                    new DynamicParameters(allegato).Con(new
                    {
                        aziendaId = contesto.AziendaId,
                        dichiarazioneId,
                        tipoId = tipi[allegato.TipoAllegato!],
                        utenteId = contesto.UtenteId,
                    }), t, ct));
            }

            // Gli allegati fanno parte della bozza: la sua versione avanza.
            var riga = await c.QuerySingleAsync<RigaScritta>(Comando(
                """
                UPDATE norma.dichiarazioni_conformita SET modificato_da = @utenteId
                WHERE dichiarazione_conformita_id = @dichiarazioneId
                RETURNING dichiarazione_conformita_id AS id, versione
                """,
                new { dichiarazioneId, utenteId = contesto.UtenteId }, t, ct));
            return new EsitoDichiarazione.Riuscita(riga.Id, riga.Versione);
        }, ct);

    public Task<EsitoDichiarazione> EliminaAsync(Contesto contesto, Guid dichiarazioneId, int versione, CancellationToken ct) =>
        Scrivi(contesto, ErroreDichiarazione.InterventoNonValido, async (c, t) =>
        {
            if (await ControllaAsync(c, t, dichiarazioneId, versione, [StatiDichiarazione.Bozza], ct) is { } esito)
            {
                return esito;
            }

            await c.ExecuteAsync(Comando(
                "DELETE FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = @dichiarazioneId", new { dichiarazioneId }, t, ct));
            return new EsitoDichiarazione.Riuscita(dichiarazioneId, versione);
        }, ct);

    public Task<EsitoDichiarazione> EmettiAsync(Contesto contesto, Guid dichiarazioneId, int versione, CancellationToken ct) =>
        Scrivi(contesto, ErroreDichiarazione.InterventoNonValido, async (c, t) =>
        {
            if (await ControllaAsync(c, t, dichiarazioneId, versione, [StatiDichiarazione.Bozza], ct) is { } esito)
            {
                return esito;
            }

            var bloccanti = (await c.QueryAsync<string>(Comando(
                "SELECT messaggio FROM norma.verifica_dichiarazione(@dichiarazioneId) WHERE bloccante",
                new { dichiarazioneId }, t, ct))).ToList();
            if (bloccanti.Count > 0)
            {
                return new EsitoDichiarazione.Bloccata(bloccanti);
            }

            return await ChiamaAsync(c, t, dichiarazioneId, "SELECT norma.emetti_dichiarazione(@dichiarazioneId, @versione)", new { dichiarazioneId, versione }, ct);
        }, ct);

    public Task<EsitoDichiarazione> RegistraFirmaAsync(Contesto contesto, Guid dichiarazioneId, int versione, Guid documentoId, CancellationToken ct) =>
        Scrivi(contesto, ErroreDichiarazione.DocumentoAllegatoNonValido, async (c, t) =>
            await ControllaAsync(c, t, dichiarazioneId, versione, [StatiDichiarazione.Emessa], ct)
            ?? await ChiamaAsync(c, t, dichiarazioneId, "SELECT norma.registra_firma_dichiarazione(@dichiarazioneId, @versione, @documentoId)",
                new { dichiarazioneId, versione, documentoId }, ct), ct);

    public Task<EsitoDichiarazione> SegnaDepositoAsync(
        Contesto contesto, Guid dichiarazioneId, int versione, DateOnly data, string? protocollo, CancellationToken ct) =>
        Scrivi(contesto, ErroreDichiarazione.DataDepositoNonValida, async (c, t) =>
            await ControllaAsync(c, t, dichiarazioneId, versione, [StatiDichiarazione.Firmata], ct)
            ?? await ChiamaAsync(c, t, dichiarazioneId, "SELECT norma.segna_deposito_dichiarazione(@dichiarazioneId, @versione, @data, @protocollo)",
                new { dichiarazioneId, versione, data, protocollo }, ct), ct);

    public Task<EsitoDichiarazione> AnnullaAsync(Contesto contesto, Guid dichiarazioneId, int versione, string motivo, CancellationToken ct) =>
        Scrivi(contesto, ErroreDichiarazione.MotivoAnnullamentoMancante, async (c, t) =>
            await ControllaAsync(c, t, dichiarazioneId, versione, [StatiDichiarazione.Emessa, StatiDichiarazione.Firmata], ct)
            ?? await ChiamaAsync(c, t, dichiarazioneId, "SELECT norma.annulla_dichiarazione(@dichiarazioneId, @versione, @motivo)",
                new { dichiarazioneId, versione, motivo }, ct), ct);

    // Blocca la riga e controlla esistenza, stato e versione; null se si può procedere.
    private static async Task<EsitoDichiarazione?> ControllaAsync(
        NpgsqlConnection c, NpgsqlTransaction t, Guid dichiarazioneId, int versione, string[] statiAmmessi, CancellationToken ct)
    {
        var attuale = await c.QuerySingleOrDefaultAsync<(string? Stato, int Versione)>(Comando(
            "SELECT stato, versione FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = @dichiarazioneId FOR UPDATE",
            new { dichiarazioneId }, t, ct));
        return attuale.Stato is not { } stato ? new EsitoDichiarazione.NonTrovata()
            : !statiAmmessi.Contains(stato) ? new EsitoDichiarazione.StatoNonConsentito()
            : attuale.Versione != versione ? new EsitoDichiarazione.VersioneSuperata()
            : null;
    }

    // Le funzioni di passaggio di stato restituiscono false se la versione non coincide.
    private static async Task<EsitoDichiarazione> ChiamaAsync(
        NpgsqlConnection c, NpgsqlTransaction t, Guid dichiarazioneId, string sql, object parametri, CancellationToken ct)
    {
        if (!await c.ExecuteScalarAsync<bool>(Comando(sql, parametri, t, ct)))
        {
            return new EsitoDichiarazione.VersioneSuperata();
        }

        var riga = await c.QuerySingleAsync<(int Versione, int? Numero)>(Comando(
            "SELECT versione, numero FROM norma.dichiarazioni_conformita WHERE dichiarazione_conformita_id = @dichiarazioneId",
            new { dichiarazioneId }, t, ct));
        return new EsitoDichiarazione.Riuscita(dichiarazioneId, riga.Versione, riga.Numero);
    }

    private static async Task<IReadOnlyList<VoceDichiarazione>> VociAsync(NpgsqlConnection c, NpgsqlTransaction t, string sql, CancellationToken ct) =>
        [.. await c.QueryAsync<VoceDichiarazione>(Comando(sql, null, t, ct))];

    // Gli errori del database con un significato per chi usa il programma diventano esiti.
    private async Task<EsitoDichiarazione> Scrivi(
        Contesto contesto, ErroreDichiarazione errorePerVincolo, Func<NpgsqlConnection, NpgsqlTransaction, Task<EsitoDichiarazione>> lavoro, CancellationToken ct)
    {
        try
        {
            return await Esegui(contesto, lavoro, ct);
        }
        catch (PostgresException e) when (e.SqlState == StatoNonAmmesso)
        {
            return new EsitoDichiarazione.StatoNonConsentito();
        }
        catch (PostgresException e) when (e.SqlState == ViolazioneChiave)
        {
            return new EsitoDichiarazione.NonValida([errorePerVincolo == ErroreDichiarazione.DocumentoAllegatoNonValido
                ? ErroreDichiarazione.DocumentoAllegatoNonValido
                : ErroreDichiarazione.SoggettoNonValido]);
        }
        catch (PostgresException e) when (e.SqlState == ViolazioneVincolo)
        {
            return new EsitoDichiarazione.NonValida([errorePerVincolo]);
        }
    }

    private Task<T> Esegui<T>(Contesto contesto, Func<NpgsqlConnection, NpgsqlTransaction, Task<T>> lavoro, CancellationToken ct) =>
        db.EseguiAsync(contesto.AziendaId, contesto.UtenteId, lavoro, ct);

    private static CommandDefinition Comando(string sql, object? parametri, NpgsqlTransaction transazione, CancellationToken ct) =>
        new(sql, parametri, transazione, cancellationToken: ct);

    private sealed class RigaScritta
    {
        public Guid Id { get; init; }

        public int Versione { get; init; }
    }
}
