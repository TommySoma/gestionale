namespace Gestionale.Tests.Unit.Schermate;

/// <summary>Risposte fittizie del registro F-Gas (M4b): un climatizzatore con una pompa di calore e due operazioni.</summary>
internal static partial class DatiFittizi
{
    public static readonly Guid PompaDiCalore = Guid.Parse("019ab000-0000-7000-8000-0000000000f0");
    public static readonly Guid GeneratoreSplit = Guid.Parse("019ab000-0000-7000-8000-0000000000f1");
    public static readonly Guid ApparecchiaturaPdc = Guid.Parse("019ab000-0000-7000-8000-0000000000f2");
    public static readonly Guid OperazioneComunicata = Guid.Parse("019ab000-0000-7000-8000-0000000000f3");
    public static readonly Guid OperazioneDaComunicare = Guid.Parse("019ab000-0000-7000-8000-0000000000f4");
    public static readonly Guid InterventoFgas = Guid.Parse("019ab000-0000-7000-8000-0000000000f5");
    public static readonly Guid InterventoControllo = Guid.Parse("019ab000-0000-7000-8000-0000000000f6");
    public static readonly Guid GasR32 = Guid.Parse("019ab000-0000-7000-8000-0000000000f7");
    public static readonly Guid GasR410A = Guid.Parse("019ab000-0000-7000-8000-0000000000f8");

    /// <summary>Corpo dell'ultima scrittura F-Gas: i test lo controllano.</summary>
    public static string? UltimaScritturaFgas { get; private set; }

    private static object? RispondiFgas(HttpRequestMessage richiesta, string percorso)
    {
        var fgas = percorso.StartsWith("/api/fgas/", StringComparison.Ordinal)
            || percorso.EndsWith("/fgas", StringComparison.Ordinal)
            || percorso == $"/api/impianti/{Climatizzatore}"
            || percorso == $"/api/interventi/{InterventoFgas}";
        if (!fgas)
        {
            return null;
        }

        if (richiesta.Method != HttpMethod.Get)
        {
            UltimaScritturaFgas = richiesta.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            return new { id = Guid.NewGuid(), versione = 2 };
        }

        return percorso switch
        {
            "/api/fgas/gas" => new object[]
            {
                new { gasId = GasR32, codice = "HFC-32", designazione = "R32", allegato = "I", gwp = 675m, miscela = false, daVerificare = false },
                new { gasId = GasR410A, codice = "R410A", designazione = "R410A", allegato = "VI", gwp = 2088m, miscela = true, daVerificare = true },
            },
            "/api/fgas/comunicazioni" => Comunicazioni(richiesta.RequestUri!.Query.Contains("daComunicare=false", StringComparison.Ordinal)),
            "/api/fgas/certificazioni" => new object[]
            {
                new { certificazioneId = Guid.Parse("019ab000-0000-7000-8000-0000000000fa"), utenteId = (Guid?)null, utente = (string?)null, tipo = "fgas_impresa", numero = "IMP-PROVA-001", ente = "Organismo di prova", rilasciataIl = "2024-03-01", scadeIl = "2034-03-01", versione = 1 },
                new { certificazioneId = Guid.Parse("019ab000-0000-7000-8000-0000000000fb"), utenteId = (Guid?)TecnicoMarco, utente = "Marco Bianchi", tipo = "fgas_persona", numero = "PER-PROVA-017", ente = "Organismo di prova", rilasciataIl = "2022-05-10", scadeIl = "2032-05-10", versione = 1 },
                new { certificazioneId = Guid.Parse("019ab000-0000-7000-8000-0000000000fc"), utenteId = (Guid?)TecnicoSara, utente = "Sara Neri", tipo = "fgas_persona", numero = "PER-PROVA-022", ente = (string?)null, rilasciataIl = (string?)null, scadeIl = "2026-12-31", versione = 1 },
            },
            _ when percorso == $"/api/impianti/{Climatizzatore}/fgas" => new[] { Apparecchiatura() },
            _ when percorso == $"/api/impianti/{Climatizzatore}" => SchedaClimatizzatore(),
            _ when percorso == $"/api/interventi/{InterventoFgas}" => InterventoRiparazioneFgas(),
            _ => Array.Empty<object>(),
        };
    }

    private static object Apparecchiatura() => new
    {
        apparecchiaturaFgasId = ApparecchiaturaPdc,
        generatoreId = PompaDiCalore,
        generatore = "Pompa di calore (voce di prova) Marca Fittizia Aria 9",
        gasId = GasR410A,
        gas = "R410A",
        allegato = "VI",
        gwp = 2088m,
        gasDaVerificare = true,
        caricaKg = 3.2m,
        caricaInstallazioneKg = 1.2m,
        co2eTonnellate = 6.68m,
        frequenzaMesi = 12,
        ermeticaEtichettata = false,
        edificioResidenziale = true,
        sistemaRilevamento = false,
        codiceUnivoco = "FGAS-PROVA-0001",
        fatturaNumero = "F-PROVA-15",
        fatturaData = "2023-04-02",
        versione = 2,
        operazioni = new object[]
        {
            Operazione(OperazioneComunicata, InterventoControllo, "controllo_perdite", "2026-11-20", false, 0m, "2026-12-20", "2026-11-25"),
            Operazione(OperazioneDaComunicare, InterventoFgas, "riparazione", "2026-12-10", null, 0.8m, "2027-01-09", null),
        },
    };

    private static object Operazione(Guid id, Guid intervento, string tipo, string eseguitoIl, bool? perdita, decimal aggiunto, string termine, string? comunicatoIl) => new
    {
        interventoFgasId = id,
        apparecchiaturaFgasId = ApparecchiaturaPdc,
        interventoId = intervento,
        tipo,
        eseguitoIl,
        perditaRilevata = perdita,
        gasAggiuntoKg = aggiunto,
        gasRecuperatoKg = 0m,
        gasRiciclato = false,
        tecnicoUtenteId = TecnicoMarco,
        tecnico = "Marco Bianchi",
        certificatoTecnico = "PER-PROVA-017",
        certificatoImpresa = "IMP-PROVA-001",
        termineComunicazione = termine,
        comunicatoIl,
        versione = 1,
    };

    private static object[] Comunicazioni(bool tutte)
    {
        var daComunicare = Comunicazione(OperazioneDaComunicare, "riparazione", "2026-12-10", "2027-01-09", null, 0.8m);
        return tutte
            ? [daComunicare, Comunicazione(OperazioneComunicata, "controllo_perdite", "2026-11-20", "2026-12-20", "2026-11-25", 0m)]
            : [daComunicare, Comunicazione(Guid.Parse("019ab000-0000-7000-8000-0000000000f9"), "installazione", "2026-12-01", "2026-12-31", null, 0m)];
    }

    private static object Comunicazione(Guid id, string tipo, string eseguitoIl, string termine, string? comunicatoIl, decimal aggiunto) => new
    {
        interventoFgasId = id,
        versione = 1,
        tipo,
        eseguitoIl,
        termineComunicazione = termine,
        comunicatoIl,
        impiantoId = Climatizzatore,
        operatore = "Rossi Mario",
        codiceFiscale = "RSSMRA80A01D612X",
        partitaIva = (string?)null,
        luogo = "Via dei Platani 12, 50100 Firenze (FI)",
        tipologia = "Pompa di calore (voce di prova)",
        codiceUnivoco = "FGAS-PROVA-0001",
        matricola = "MAT-PROVA-0101",
        installatoIl = "2023-04-02",
        fatturaNumero = "F-PROVA-15",
        fatturaData = "2023-04-02",
        gas = "R410A",
        caricaKg = 3.2m,
        gasAggiuntoKg = aggiunto,
        gasRecuperatoKg = 0m,
        certificatoTecnico = "PER-PROVA-017",
        certificatoImpresa = "IMP-PROVA-001",
        tecnico = "Marco Bianchi",
    };

    private static object SchedaClimatizzatore() => new
    {
        impiantoId = Climatizzatore,
        sedeId = SedeFirenze,
        clienteId = Cliente,
        cliente = "Rossi Mario",
        indirizzo = "Via dei Platani",
        civico = "12",
        cap = "50100",
        comune = "Firenze",
        provincia = "FI",
        tipoImpiantoId = TipoClima,
        tipoImpianto = "Climatizzazione (voce di prova)",
        tipoDaVerificare = true,
        stato = "attivo",
        annoInstallazione = 2023,
        potenzaUtileKw = 9m,
        manutenzioneMesi = 12,
        versione = 2,
        indirizzoDuplicato = false,
        generatori = new object[]
        {
            new
            {
                generatoreId = PompaDiCalore, tipoGeneratoreId = TipoCaldaia, tipoGeneratore = "Pompa di calore (voce di prova)",
                marca = "Marca Fittizia", modello = "Aria 9", matricola = "MAT-PROVA-0101", potenzaKw = 9m, installatoIl = "2023-04-02", versione = 1, matricolaDuplicata = false,
            },
            new
            {
                generatoreId = GeneratoreSplit, tipoGeneratoreId = TipoCaldaia, tipoGeneratore = "Split (voce di prova)",
                marca = "Marca Fittizia", modello = "Mono 3", matricola = "MAT-PROVA-0102", potenzaKw = 3.5m, installatoIl = "2024-06-15", versione = 1, matricolaDuplicata = false,
            },
        },
        riferimentiCatasto = Array.Empty<object>(),
    };

    private static object InterventoRiparazioneFgas() => new
    {
        interventoId = InterventoFgas,
        anno = 2026,
        numero = 98,
        tipo = "riparazione",
        stato = "completato",
        esito = "risolto",
        inizio = "2026-12-10T08:00:00Z",
        fine = "2026-12-10T10:00:00Z",
        tecnicoUtenteId = TecnicoMarco,
        tecnico = "Marco Bianchi",
        impiantoId = Climatizzatore,
        tipoImpianto = "Climatizzazione (voce di prova)",
        generatoreId = PompaDiCalore,
        generatore = "Pompa di calore (voce di prova)",
        clienteId = Cliente,
        cliente = "Rossi Mario",
        indirizzo = "Via dei Platani",
        civico = "12",
        cap = "50100",
        comune = "Firenze",
        provincia = "FI",
        descrizione = "Perdita sul raccordo dell'unità esterna.",
        chiusoIl = "2026-12-10T10:05:00Z",
        versione = 4,
        righe = Array.Empty<object>(),
        totale = 0m,
    };
}
