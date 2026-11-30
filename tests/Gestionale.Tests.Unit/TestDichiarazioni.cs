using Gestionale.Application.Dichiarazioni;
using Gestionale.Domain.Anagrafica;
using Gestionale.Domain.Dichiarazioni;
using Gestionale.Infrastructure.Documenti;
using UglyToad.PdfPig;

namespace Gestionale.Tests.Unit;

public sealed class TestDichiarazioni
{
    private static readonly DateOnly s_oggi = new(2027, 1, 13);

    private static readonly DatiDichiarazione s_vuota = new(
        "nuovo_impianto", null, null, null, null, null, null, null, null, null, null, null, null,
        false, null, false, null, false, false, null, null, null, null, false);

    [Fact]
    public void Una_bozza_nasce_su_un_impianto_con_lettera_c_o_e()
    {
        var (dati, errori) = RegoleDichiarazioni.Valida(new DatiNuovaDichiarazione(Guid.NewGuid(), null, " E) ", " Nuovo_Impianto "));
        Assert.Empty(errori);
        Assert.Equal(("e", "nuovo_impianto"), (dati.Ambito, dati.Tipologia));

        Assert.Equal(
            [ErroreDichiarazione.ImpiantoMancante, ErroreDichiarazione.AmbitoNonValido, ErroreDichiarazione.TipologiaNonValida],
            RegoleDichiarazioni.Valida(new DatiNuovaDichiarazione(null, null, "a", " ")).Errori);
    }

    [Fact]
    public void Il_contenuto_ha_testi_potenza_e_data_nei_limiti()
    {
        var (dati, errori) = RegoleDichiarazioni.Valida(s_vuota with { UsoEdificio = " Civile ", NormeTecniche = "  " }, s_oggi);
        Assert.Empty(errori);
        Assert.Equal(("civile", null), (dati.UsoEdificio, dati.NormeTecniche));

        Assert.Equal(
            [ErroreDichiarazione.TestoTroppoLungo, ErroreDichiarazione.PotenzaNonValida, ErroreDichiarazione.DataFineLavoriFutura],
            RegoleDichiarazioni.Valida(s_vuota with { Scala = new string('x', 501), PotenzaImpegnabileKw = 0, DataFineLavori = s_oggi.AddDays(1) }, s_oggi).Errori);
    }

    [Fact]
    public void Solo_i_facoltativi_hanno_descrizione_e_si_ripetono()
    {
        var (allegati, errori) = RegoleDichiarazioni.Valida(
        [
            new DatiAllegato(" Schema_Impianto ", false, Guid.NewGuid(), null),
            new DatiAllegato("facoltativo", true, null, "Foto del vano"),
            new DatiAllegato("facoltativo", true, null, "Libretto"),
        ]);
        Assert.Empty(errori);
        Assert.True(allegati[0].Presente);
        Assert.Equal("schema_impianto", allegati[0].TipoAllegato);

        Assert.Equal(
            [ErroreDichiarazione.TipoAllegatoNonValido, ErroreDichiarazione.DescrizioneAllegatoNonValida, ErroreDichiarazione.AllegatoDuplicato],
            RegoleDichiarazioni.Valida(
            [
                new DatiAllegato(null, true, null, null),
                new DatiAllegato("progetto", true, null, "non ammessa"),
                new DatiAllegato("progetto", true, null, null),
            ]).Errori);
    }

    [Fact]
    public void Un_iscrizione_ha_sia_la_provincia_sia_il_numero()
    {
        Assert.Empty(RegoleAnagrafica.Valida(new DatiIscrizioni(null, null, " Firenze ", "FI-1", null, null)).Errori);
        Assert.Equal(
            [ErroreAnagrafica.IscrizioneIncompleta, ErroreAnagrafica.IscrizioneTroppoLunga],
            RegoleAnagrafica.Valida(new DatiIscrizioni(new string('x', 201), null, null, "FI-1", null, null)).Errori);
    }
}

/// <summary>Il PDF della dichiarazione generato davvero e riletto con PdfPig. Dati fittizi; una copia finisce tra gli artefatti della CI.</summary>
public sealed class TestPdfDichiarazione
{
    private static readonly CatalogoDichiarazioni s_catalogo = new()
    {
        Tipologie =
        [
            new() { Codice = "nuovo_impianto", Descrizione = "Nuovo impianto" },
            new() { Codice = "trasformazione", Descrizione = "Trasformazione" },
            new() { Codice = "altro", Descrizione = "Altro", RichiedeSpecifica = true },
        ],
        UsiEdificio =
        [
            new() { Codice = "civile", Descrizione = "Civile" },
            new() { Codice = "altri_usi", Descrizione = "Altri usi", RichiedeSpecifica = true },
        ],
        TipiAllegato =
        [
            new() { Codice = "relazione_materiali", Descrizione = "Relazione con le tipologie dei materiali utilizzati", Obbligo = "sempre" },
            new() { Codice = "schema_impianto", Descrizione = "Schema dell'impianto realizzato", Obbligo = "progetto" },
            new() { Codice = "facoltativo", Descrizione = "Allegato facoltativo", Obbligo = "facoltativo" },
        ],
    };

    private static StampaDichiarazione Dichiarazione(string stato, int? numero) => new()
    {
        Anno = numero is null ? null : 2027,
        Numero = numero,
        Stato = stato,
        DataEmissione = numero is null ? null : new DateOnly(2027, 1, 13),
        MotivoAnnullamento = stato == "annullata" ? "Committente errato (prova)" : null,
        Ambito = "e",
        DescrizioneAmbito = "Impianti di distribuzione e utilizzazione del gas",
        Tipologia = "nuovo_impianto",
        DescrizioneImpianto = "Caldaia a condensazione da 24 kW con distribuzione in rame (prova)",
        TipoGas = "Gas canalizzato della 2a famiglia",
        RagioneSociale = "Termoidraulica Alfa Srl (fittizia)",
        SettoreAttivita = "Impianti termici",
        IndirizzoImpresa = "Via delle Prove 1",
        CapImpresa = "50100",
        ComuneImpresa = "Firenze",
        ProvinciaImpresa = "FI",
        PartitaIva = "01234567897",
        RegistroImpreseCciaa = "Firenze",
        RegistroImpreseNumero = "FI-000000",
        Committente = "Rossi Mario",
        Proprietario = "Rossi Mario",
        IndirizzoLuogo = "Via dei Platani",
        CivicoLuogo = "12",
        CapLuogo = "50100",
        ComuneLuogo = "Firenze",
        ProvinciaLuogo = "FI",
        Piano = "2",
        UsoEdificio = "Altri usi",
        UsoSpecifica = "Ufficio",
        SeguitaNormaTecnica = true,
        NormeTecniche = "UNI di prova",
        MaterialiIdonei = true,
        ControlloEsitoPositivo = true,
        RelazioneMateriali = "Tubazioni in rame con raccordi a pressare.\nValvola di intercettazione a sfera (prova).",
        DataFineLavori = new DateOnly(2027, 1, 12),
        Dichiarante = "Mario Rossi",
        ResponsabileTecnico = "Luca Bianchi",
        Allegati =
        [
            new() { TipoAllegato = "relazione_materiali", Presente = true },
            new() { TipoAllegato = "facoltativo", Presente = true, Descrizione = "Libretto di impianto (prova)" },
        ],
    };

    [Fact]
    public void La_dichiarazione_emessa_segue_il_modello_con_le_voci_scelte()
    {
        var pdf = new GeneratoreDichiarazione().Genera(Dichiarazione("emessa", 3), s_catalogo);
        Salva(pdf, "dichiarazione-di-conformita.pdf");

        var testo = Testo(pdf);

        Assert.Contains("n. 3/2027", testo, StringComparison.Ordinal);
        Assert.Contains("[X] Nuovo impianto", testo, StringComparison.Ordinal);
        Assert.Contains("[ ] Trasformazione", testo, StringComparison.Ordinal);
        Assert.Contains("[X] Altri usi: Ufficio", testo, StringComparison.Ordinal);
        Assert.Contains("Gas canalizzato della 2a famiglia", testo, StringComparison.Ordinal);
        Assert.Contains("Camera di commercio di Firenze, n. FI-000000", testo, StringComparison.Ordinal);
        Assert.Contains("[X] seguito la norma tecnica applicabile: UNI di prova", testo, StringComparison.Ordinal);
        Assert.Contains("[ ] rispettato il progetto", testo, StringComparison.Ordinal);
        Assert.Contains("[ ] Schema dell'impianto realizzato", testo, StringComparison.Ordinal);
        Assert.Contains("[X] Libretto di impianto (prova)", testo, StringComparison.Ordinal);
        Assert.Contains("13 gennaio 2027", testo, StringComparison.Ordinal);
        Assert.Contains("Luca Bianchi", testo, StringComparison.Ordinal);
        Assert.Contains("Valvola di intercettazione", testo, StringComparison.Ordinal);
        Assert.Contains("Documento generato dal gestionale come supporto alla compilazione", testo, StringComparison.Ordinal);
        Assert.DoesNotContain("Bozza", testo, StringComparison.Ordinal);
    }

    [Fact]
    public void La_bozza_e_l_annullata_lo_dicono_in_evidenza()
    {
        var bozza = Testo(new GeneratoreDichiarazione().Genera(Dichiarazione("bozza", null), s_catalogo));
        var annullata = Testo(new GeneratoreDichiarazione().Genera(Dichiarazione("annullata", 3), s_catalogo));

        Assert.Contains("Bozza: non è ancora emessa", bozza, StringComparison.Ordinal);
        Assert.Contains("da emettere", bozza, StringComparison.Ordinal);
        Assert.Contains("Dichiarazione annullata: Committente errato (prova)", annullata, StringComparison.Ordinal);
    }

    private static string Testo(byte[] pdf)
    {
        using var documento = PdfDocument.Open(pdf);
        return string.Join(" ", documento.GetPages().Select(p => string.Join(" ", p.GetWords().Select(w => w.Text))));
    }

    private static void Salva(byte[] pdf, string nome)
    {
        var cartella = Path.Combine(AppContext.BaseDirectory, "schermate");
        Directory.CreateDirectory(cartella);
        File.WriteAllBytes(Path.Combine(cartella, nome), pdf);
    }
}
