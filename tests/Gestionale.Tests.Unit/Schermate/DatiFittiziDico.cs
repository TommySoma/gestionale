namespace Gestionale.Tests.Unit.Schermate;

/// <summary>
/// Risposte fittizie delle dichiarazioni di conformità (DM 37/08, ADR 0009): una bozza
/// nata dalla manutenzione chiusa, con dati da completare, e una firmata da depositare.
/// </summary>
internal static partial class DatiFittizi
{
    public static readonly Guid DicoBozza = Guid.Parse("019ab000-0000-7000-8000-0000000000d0");
    public static readonly Guid DicoFirmata = Guid.Parse("019ab000-0000-7000-8000-0000000000d1");
    public static readonly Guid DicoDepositata = Guid.Parse("019ab000-0000-7000-8000-0000000000d2");
    public static readonly Guid Titolare = Guid.Parse("019ab000-0000-7000-8000-0000000000d3");
    public static readonly Guid CertificatoRequisiti = Guid.Parse("019ab000-0000-7000-8000-0000000000d4");
    public static readonly Guid SchemaPdf = Guid.Parse("019ab000-0000-7000-8000-0000000000d5");

    /// <summary>Percorso e corpo dell'ultima scrittura sulle dichiarazioni: i test li controllano.</summary>
    public static List<(string Percorso, string? Corpo)> ScrittureDico { get; } = [];

    private static object? RispondiDico(HttpRequestMessage richiesta, string percorso)
    {
        var dico = percorso.StartsWith("/api/dichiarazioni", StringComparison.Ordinal)
            || percorso.StartsWith("/api/azienda/certificati-requisiti", StringComparison.Ordinal)
            || percorso == "/api/azienda/iscrizioni";
        if (!dico)
        {
            return null;
        }

        if (richiesta.Method != HttpMethod.Get)
        {
            var corpo = richiesta.Content is null or MultipartFormDataContent
                ? null
                : richiesta.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            lock (ScrittureDico)
            {
                ScrittureDico.Add((percorso, corpo));
            }

            return percorso switch
            {
                "/api/dichiarazioni" => new { id = DicoBozza, versione = 1, numero = (int?)null },
                "/api/azienda/iscrizioni" => new { id = Azienda, versione = 4 },
                _ when percorso.StartsWith("/api/azienda/certificati-requisiti", StringComparison.Ordinal) => Certificato(),
                _ when percorso.EndsWith("/emissione", StringComparison.Ordinal) => new { id = DicoBozza, versione = 6, numero = 4 },
                _ => new { id = Guid.Parse(percorso.Split('/')[3]), versione = 5, numero = (int?)null },
            };
        }

        var query = richiesta.RequestUri!.Query;
        return percorso switch
        {
            "/api/dichiarazioni/catalogo" => Catalogo(),
            "/api/dichiarazioni/firmatari" => new object[]
            {
                new { utenteId = Titolare, nome = "Paolo Gialli", titolare = true, responsabileTecnico = true },
                new { utenteId = TecnicoMarco, nome = "Marco Bianchi", titolare = false, responsabileTecnico = true },
            },
            "/api/dichiarazioni" when query.Contains($"interventoId={InterventoChiuso}", StringComparison.Ordinal) => new[] { SintesiBozza() },
            "/api/dichiarazioni" when query.Contains($"impiantoId={Caldaia}", StringComparison.Ordinal) => new[] { SintesiFirmata(), SintesiBozza() },
            "/api/dichiarazioni" when query.Contains("Id=", StringComparison.Ordinal) => Array.Empty<object>(),
            "/api/dichiarazioni" => new[] { SintesiFirmata(), SintesiBozza(), SintesiDepositata() },
            "/api/azienda/certificati-requisiti" => new[] { Certificato() },
            _ when percorso == $"/api/dichiarazioni/{DicoBozza}" => Bozza(),
            _ when percorso == $"/api/dichiarazioni/{DicoFirmata}" => Firmata(),
            _ when percorso == $"/api/dichiarazioni/{DicoFirmata}/documenti" => new[]
            {
                DocumentoPdf(SchemaPdf, "documento", "schema-impianto-firenze.pdf"),
                DocumentoPdf(Guid.Parse("019ab000-0000-7000-8000-0000000000d6"), "dichiarazione_firmata", "dichiarazione-2027-0003-firmata.pdf"),
            },
            _ => Array.Empty<object>(),
        };
    }

    private static object Catalogo() => new
    {
        ambiti = new object[]
        {
            Voce("c", "Impianti di riscaldamento, di climatizzazione, di condizionamento e di refrigerazione", gestito: true),
            Voce("d", "Impianti idrici e sanitari", gestito: false),
            Voce("e", "Impianti per la distribuzione e l'utilizzazione di gas", gestito: true),
        },
        tipologie = new object[]
        {
            Voce("nuovo_impianto", "Nuovo impianto"),
            Voce("trasformazione", "Trasformazione"),
            Voce("ampliamento", "Ampliamento"),
            Voce("manutenzione_straordinaria", "Manutenzione straordinaria"),
            Voce("altro", "Altro"),
        },
        usiEdificio = new object[] { Voce("civile", "Civile"), Voce("commercio", "Commercio"), Voce("industriale", "Industriale"), Voce("altri_usi", "Altri usi") },
        tipiGas = new object[] { Voce("gas_naturale", "Gas naturale"), Voce("gpl", "GPL") },
        tipiAllegato = new object[]
        {
            Voce("progetto", "Progetto ai sensi degli articoli 5 e 7", obbligo: "progetto"),
            Voce("relazione_materiali", "Relazione con le tipologie dei materiali utilizzati", obbligo: "sempre"),
            Voce("schema_impianto", "Schema dell'impianto realizzato", obbligo: "progetto"),
            Voce("certificato_requisiti", "Copia del certificato di riconoscimento dei requisiti tecnico-professionali", obbligo: "sempre"),
            Voce("facoltativo", "Allegato facoltativo", obbligo: "facoltativo"),
        },
    };

    private static object Voce(string codice, string descrizione, bool gestito = true, string? obbligo = null) => new
    {
        codice,
        descrizione,
        gestito,
        richiedeSpecifica = codice is "altro" or "altri_usi",
        richiedeProgetto = codice is "nuovo_impianto" or "trasformazione" or "ampliamento",
        depositoProposto = codice is "nuovo_impianto" or "trasformazione" or "ampliamento",
        obbligo,
        fonte = "DM 37/08",
    };

    private static object Sintesi(Guid id, int? numero, string tipologia, string stato, string? fine, bool deposito, string? termine, string? depositata, int versione) => new
    {
        dichiarazioneConformitaId = id,
        anno = numero is null ? (int?)null : 2027,
        numero,
        impiantoId = Caldaia,
        interventoId = id == DicoBozza ? (Guid?)InterventoChiuso : null,
        ambito = "c",
        tipologia,
        stato,
        committente = "Rossi Mario",
        luogo = "Via dei Platani 12, 50100 Firenze (FI)",
        dataFineLavori = fine,
        emessaIl = numero is null ? null : "2027-01-02T10:00:00Z",
        depositoRichiesto = deposito,
        termineDeposito = termine,
        depositataIl = depositata,
        versione,
    };

    private static object SintesiBozza() => Sintesi(DicoBozza, null, "trasformazione", "bozza", "2027-01-11", true, null, null, 3);

    private static object SintesiFirmata() => Sintesi(DicoFirmata, 3, "nuovo_impianto", "firmata", "2026-12-18", true, "2027-01-17", null, 7);

    private static object SintesiDepositata() => Sintesi(DicoDepositata, 1, "manutenzione_straordinaria", "firmata", "2026-11-03", true, "2026-12-03", "2026-11-20", 8);

    private static object Bozza() => Dettaglio(
        DicoBozza, null, InterventoChiuso, "trasformazione", "bozza", null, null, null, 3,
        [
            Allegato("progetto", "Progetto ai sensi degli articoli 5 e 7", "progetto", false, null, null),
            Allegato("relazione_materiali", "Relazione con le tipologie dei materiali utilizzati", "sempre", true, null, null),
            Allegato("certificato_requisiti", "Copia del certificato di riconoscimento dei requisiti tecnico-professionali", "sempre", false, null, null),
        ],
        [
            new { codice = "certificato_requisiti", bloccante = true, messaggio = "Manca la copia del certificato dei requisiti tecnico-professionali." },
            new { codice = "progetto_o_schema", bloccante = true, messaggio = "Per una trasformazione serve il progetto oppure lo schema dell'impianto realizzato." },
            new { codice = "uso_edificio", bloccante = true, messaggio = "Indica l'uso dell'edificio." },
            new { codice = "norme_tecniche", bloccante = false, messaggio = "Non sono indicate le norme tecniche applicate." },
        ]);

    private static object Firmata() => Dettaglio(
        DicoFirmata, 3, null, "nuovo_impianto", "firmata", "2027-01-02T10:00:00Z", "2027-01-04T15:30:00Z", null, 7,
        [
            Allegato("relazione_materiali", "Relazione con le tipologie dei materiali utilizzati", "sempre", true, null, null),
            Allegato("schema_impianto", "Schema dell'impianto realizzato", "progetto", true, SchemaPdf, "schema-impianto-firenze.pdf"),
            Allegato("certificato_requisiti", "Copia del certificato di riconoscimento dei requisiti tecnico-professionali", "sempre", true, CertificatoRequisiti, "certificato-requisiti-prova.pdf"),
        ],
        []);

    private static object Dettaglio(
        Guid id, int? numero, Guid? interventoId, string tipologia, string stato, string? emessa, string? firmata, string? depositata, int versione,
        object[] allegati, object[] verifica) => new
        {
            dichiarazioneConformitaId = id,
            anno = numero is null ? (int?)null : 2027,
            numero,
            impiantoId = Caldaia,
            interventoId,
            ambito = "c",
            tipologia,
            tipologiaSpecifica = (string?)null,
            descrizioneImpianto = "Caldaia a condensazione murale (voce di prova) con sostituzione del generatore e adeguamento dello scarico fumi.",
            tipoGas = (string?)null,
            potenzaImpegnabileKw = (decimal?)null,
            committenteClienteId = Cliente,
            committente = "Rossi Mario",
            proprietarioClienteId = Cliente,
            proprietario = "Rossi Mario",
            proprietarioIndirizzo = "Via dei Platani 12, 50100 Firenze (FI)",
            luogo = "Via dei Platani 12, 50100 Firenze (FI)",
            scala = (string?)null,
            piano = "1",
            interno = "3",
            usoEdificio = numero is null ? null : "civile",
            usoSpecifica = (string?)null,
            rispettatoProgetto = false,
            progettoRedattoDa = (string?)null,
            seguitaNormaTecnica = true,
            normeTecniche = numero is null ? null : "UNI 7129-3:2023 (riferimento di prova)",
            materialiIdonei = true,
            controlloEsitoPositivo = true,
            relazioneMateriali = "Generatore a condensazione, tubazioni in multistrato, raccordi a pressare (voci di prova).",
            dataFineLavori = numero is null ? "2027-01-11" : "2026-12-18",
            dichiaranteUtenteId = (Guid?)Titolare,
            responsabileTecnicoId = (Guid?)TecnicoMarco,
            stato,
            emessaIl = emessa,
            documentoFirmatoId = firmata is null ? (Guid?)null : Guid.Parse("019ab000-0000-7000-8000-0000000000d6"),
            firmataIl = firmata,
            depositoRichiesto = true,
            termineDeposito = numero is null ? null : "2027-01-17",
            depositataIl = depositata,
            protocolloDeposito = (string?)null,
            annullataIl = (string?)null,
            motivoAnnullamento = (string?)null,
            versione,
            allegati,
            verifica,
        };

    private static object Allegato(string tipo, string descrizione, string obbligo, bool presente, Guid? documentoId, string? nome) => new
    {
        dicoAllegatoId = Guid.NewGuid(),
        tipoAllegato = tipo,
        descrizioneTipo = descrizione,
        obbligo,
        presente,
        documentoId,
        nomeDocumento = nome,
        descrizione = (string?)null,
    };

    private static object Certificato() => DocumentoPdf(CertificatoRequisiti, "certificato_requisiti", "certificato-requisiti-prova.pdf");

    private static object DocumentoPdf(Guid id, string categoria, string nome) => new
    {
        documentoId = id,
        categoria,
        nomeOriginale = nome,
        tipoMime = "application/pdf",
        dimensione = 182_340L,
        descrizione = (string?)null,
        creatoIl = "2027-01-04T15:30:00Z",
        creatoDa = "Paolo Gialli",
        versione = 1,
    };
}
