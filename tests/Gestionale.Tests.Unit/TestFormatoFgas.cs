using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.Servizi;
using Gestionale.Desktop.ViewModels;

namespace Gestionale.Tests.Unit;

public sealed class TestFormatoFgas
{
    private static readonly DateOnly s_oggi = new(2027, 1, 13);

    [Fact]
    public void Comunicazione_comunicata_da_fare_o_in_ritardo()
    {
        Assert.Equal(("Comunicata alla Banca dati il 2 gennaio 2027", false), FormatoFgas.Comunicazione(new(2027, 1, 20), new(2027, 1, 2), s_oggi));
        Assert.Equal(("Da comunicare alla Banca dati entro il 13 gennaio 2027", false), FormatoFgas.Comunicazione(s_oggi, null, s_oggi));
        Assert.Equal(("Termine per la Banca dati superato il 12 gennaio 2027", true), FormatoFgas.Comunicazione(new(2027, 1, 12), null, s_oggi));
    }

    [Fact]
    public void Quantita_e_controllo_in_italiano()
    {
        Assert.Equal("1,25 kg", FormatoFgas.Chili(1.25m));
        Assert.Equal("6,68 t CO₂ eq.", FormatoFgas.Co2e(6.6816m));
        Assert.Equal("Controllo delle perdite ogni 24 mesi", FormatoFgas.Controllo(24));
        Assert.Equal(Testi.NonSoggettaControlloPerdite, FormatoFgas.Controllo(null));
        Assert.Equal("Controllo delle perdite", FormatoFgas.Tipo("controllo_perdite"));
        Assert.Equal("sconosciuto", FormatoFgas.Tipo("sconosciuto"));
    }

    [Fact]
    public void Annullata_o_comunicata_non_si_annulla()
    {
        var aperta = Operazione(comunicatoIl: null, annullatoIl: null);
        Assert.True(FormatoFgas.Riga(aperta, s_oggi, gestisce: true).PuoAnnullare);
        Assert.False(FormatoFgas.Riga(aperta, s_oggi, gestisce: false).PuoAnnullare);
        Assert.False(FormatoFgas.Riga(Operazione(new DateOnly(2027, 1, 5), null), s_oggi, gestisce: true).PuoAnnullare);

        var annullata = FormatoFgas.Riga(Operazione(null, new DateTime(2027, 1, 6, 9, 0, 0, DateTimeKind.Utc)), s_oggi, gestisce: true);
        Assert.False(annullata.PuoAnnullare);
        Assert.False(annullata.TermineSuperato);
        Assert.Equal("Annullata: registrata due volte", annullata.Comunicazione);
    }

    [Fact]
    public void Dettaglio_con_esito_quantita_e_tecnico()
    {
        var riga = FormatoFgas.Riga(Operazione(null, null) with { PerditaRilevata = true, GasAggiuntoKg = 0.5m }, s_oggi, gestisce: true);
        Assert.Equal("Perdita rilevata · aggiunti 0,5 kg · Marco Bianchi (certificato PER-PROVA-017)", riga.Dettaglio);
        Assert.Equal("Controllo delle perdite · 4 gennaio 2027", riga.Titolo);
    }

    private static OperazioneFgas Operazione(DateOnly? comunicatoIl, DateTime? annullatoIl) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "controllo_perdite", new DateOnly(2027, 1, 4), false, 0m, 0m, false, null, null, null,
        Guid.NewGuid(), "Marco Bianchi", "PER-PROVA-017", "IMP-PROVA-001", null, new DateOnly(2027, 2, 3), comunicatoIl, annullatoIl,
        annullatoIl is null ? null : "registrata due volte", 1);
}
