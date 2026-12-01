using Avalonia;
using Avalonia.Controls;
using Gestionale.Desktop.Risorse;

namespace Gestionale.Desktop.Tema;

/// <summary>
/// Colore dei distintivi di stato: <c>t:Distintivo.Stato="{Binding Stato}"</c> sul Border
/// del distintivo gli dà il tono dello stato mostrato. Il testo resta sempre visibile,
/// quindi il colore non è mai l'unico segnale.
/// </summary>
public static class Distintivo
{
    private static readonly string[] s_classi = ["inRegola", "inScadenza", "scaduta", "accento"];

    public static readonly AttachedProperty<string?> StatoProperty =
        AvaloniaProperty.RegisterAttached<Border, string?>("Stato", typeof(Distintivo));

    static Distintivo() => StatoProperty.Changed.AddClassHandler<Border>((bordo, _) => Aggiorna(bordo));

    public static string? GetStato(Border bordo) => bordo.GetValue(StatoProperty);

    public static void SetStato(Border bordo, string? valore) => bordo.SetValue(StatoProperty, valore);

    private static void Aggiorna(Border bordo)
    {
        var classe = Classe(GetStato(bordo));
        foreach (var c in s_classi)
        {
            bordo.Classes.Set(c, c == classe);
        }
    }

    /// <summary>Classe del tono per il testo di uno stato; null per gli stati neutri (bozza, annullato, dismesso).</summary>
    public static string? Classe(string? stato) =>
        stato is null ? null : Toni.Value.TryGetValue(stato, out var classe) ? classe : null;

    // Costruita dai testi tradotti: lo stesso testo ha lo stesso tono in ogni area.
    private static readonly Lazy<Dictionary<string, string>> Toni = new(() =>
    {
        var toni = new Dictionary<string, string>(StringComparer.Ordinal);
        void Tono(string classe, params string[] testi)
        {
            foreach (var testo in testi)
            {
                toni.TryAdd(testo, classe);
            }
        }

        // Concluso o in regola.
        Tono("inRegola",
            Testi.StatoAttivo, Testi.StatoIntervento_completato, Testi.StatoPreventivoAccettato,
            Testi.StatoRapportoFirmato, Testi.StatoRapportoTrasmesso, Testi.StatoBollinoDisponibile,
            Testi.StatoInvioElaborato, Testi.StatoDicoFirmata);
        // Richiede attenzione o un passo in corso.
        Tono("inScadenza",
            Testi.StatoIntervento_da_pianificare, Testi.StatoIntervento_in_corso, Testi.StatoPreventivoScaduto);
        // Esito negativo.
        Tono("scaduta", Testi.StatoPreventivoRifiutato, Testi.StatoRapportoScartato);
        // A metà del percorso: pianificato, emesso, convalidato, caricato.
        Tono("accento",
            Testi.StatoIntervento_pianificato, Testi.StatoPreventivoEmesso, Testi.StatoRapportoConvalidato,
            Testi.StatoBollinoAssegnato, Testi.StatoInvioPreparato, Testi.StatoInvioCaricato, Testi.StatoDicoEmessa);
        return toni;
    });
}
