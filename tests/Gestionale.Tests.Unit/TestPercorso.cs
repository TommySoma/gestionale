using Gestionale.Desktop.Risorse;
using Gestionale.Desktop.ViewModels;

namespace Gestionale.Tests.Unit;

/// <summary>Percorso a passi in cima alle schede di rapporti e dichiarazioni.</summary>
public sealed class TestPercorso
{
    [Fact]
    public void Il_rapporto_convalidato_ha_due_passi_raggiunti_su_quattro()
    {
        var passi = Percorso.Rapporto("convalidato");

        Assert.Equal([Testi.StatoRapportoBozza, Testi.StatoRapportoConvalidato, Testi.StatoRapportoFirmato, Testi.StatoRapportoTrasmesso],
            passi.Select(p => p.Nome));
        Assert.Equal([true, true, false, false], passi.Select(p => p.Raggiunto));
        Assert.Equal(1, passi.ToList().FindIndex(p => p.Corrente));
        Assert.True(passi[0].Primo);
        Assert.False(passi[1].Primo);
    }

    [Fact]
    public void Il_rapporto_scartato_lo_dice_nell_ultimo_passo_e_l_annullato_non_ha_percorso()
    {
        var scartato = Percorso.Rapporto("scartato");
        Assert.Equal(Testi.StatoRapportoScartato, scartato[^1].Nome);
        Assert.True(scartato[^1].Corrente);
        Assert.All(scartato, p => Assert.True(p.Raggiunto));

        Assert.Empty(Percorso.Rapporto("annullato"));
    }

    [Fact]
    public void Il_deposito_compare_solo_quando_e_richiesto()
    {
        Assert.Equal(3, Percorso.Dichiarazione("firmata", depositoRichiesto: false, depositataIl: null).Count);

        var daDepositare = Percorso.Dichiarazione("firmata", depositoRichiesto: true, depositataIl: null);
        Assert.Equal(Testi.PassoDepositata, daDepositare[^1].Nome);
        Assert.False(daDepositare[^1].Raggiunto);
        Assert.True(daDepositare[2].Corrente);

        var depositata = Percorso.Dichiarazione("firmata", depositoRichiesto: true, depositataIl: new DateOnly(2027, 1, 20));
        Assert.True(depositata[^1].Raggiunto);
        Assert.True(depositata[^1].Corrente);

        Assert.Empty(Percorso.Dichiarazione("annullata", depositoRichiesto: true, depositataIl: null));
    }
}
