using Gestionale.Desktop.Risorse;

namespace Gestionale.Desktop.ViewModels;

/// <summary>Un passo del percorso di un documento: raggiunto (con la spunta) o ancora da fare.</summary>
public sealed record PassoPercorso(string Nome, bool Raggiunto, bool Corrente, bool Primo);

/// <summary>
/// Percorso a passi di rapporti di controllo e dichiarazioni di conformità, mostrato in cima
/// alla scheda: dice a colpo d'occhio a che punto è il documento. Un documento annullato
/// non ha percorso: lo dice già l'avviso dell'annullamento.
/// </summary>
public static class Percorso
{
    public static IReadOnlyList<PassoPercorso> Rapporto(string stato)
    {
        // Scartato dal SIERT: il quarto passo è raggiunto, ma con il suo esito.
        var passi = new[] { Testi.StatoRapportoBozza, Testi.StatoRapportoConvalidato, Testi.StatoRapportoFirmato,
            stato == "scartato" ? Testi.StatoRapportoScartato : Testi.StatoRapportoTrasmesso };
        var corrente = stato switch
        {
            "bozza" => 0,
            "convalidato" => 1,
            "firmato" => 2,
            "trasmesso" or "scartato" => 3,
            _ => -1,
        };
        return Passi(passi, corrente);
    }

    public static IReadOnlyList<PassoPercorso> Dichiarazione(string stato, bool depositoRichiesto, DateOnly? depositataIl)
    {
        var passi = new List<string> { Testi.StatoDicoBozza, Testi.StatoDicoEmessa, Testi.StatoDicoFirmata };
        if (depositoRichiesto)
        {
            passi.Add(Testi.PassoDepositata);
        }

        var corrente = stato switch
        {
            FormatoDichiarazioni.Bozza => 0,
            FormatoDichiarazioni.Emessa => 1,
            FormatoDichiarazioni.Firmata => depositoRichiesto && depositataIl is not null ? 3 : 2,
            _ => -1,
        };
        return Passi(passi, corrente);
    }

    private static IReadOnlyList<PassoPercorso> Passi(IReadOnlyList<string> nomi, int corrente) =>
        corrente < 0 ? [] : [.. nomi.Select((nome, i) => new PassoPercorso(nome, i <= corrente, i == corrente, i == 0))];
}
