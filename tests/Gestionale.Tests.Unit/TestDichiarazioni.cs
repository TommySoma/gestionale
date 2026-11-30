using Gestionale.Domain.Anagrafica;
using Gestionale.Domain.Dichiarazioni;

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
