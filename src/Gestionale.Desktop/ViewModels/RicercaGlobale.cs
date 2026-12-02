using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gestionale.Desktop.Risorse;

namespace Gestionale.Desktop.ViewModels;

/// <summary>Un risultato della ricerca globale: gruppo, testo principale, dettaglio e come aprirlo.</summary>
public sealed record RisultatoRicerca(string Gruppo, string Titolo, string Dettaglio, Func<Task> Apri)
{
    /// <summary>Il primo risultato di ogni gruppo ne mostra il titolo sopra di sé.</summary>
    public bool PrimoDelGruppo { get; init; }
}

/// <summary>
/// La casella in cima alla finestra: cerca insieme clienti, impianti e preventivi con le
/// ricerche che l'API ha già, quindi con gli stessi permessi e le stesse restrizioni
/// "solo propri" delle liste. Parte da due caratteri, dopo una breve pausa nella scrittura.
/// </summary>
public partial class RicercaGlobaleViewModel(ShellViewModel shell) : ViewModelBase
{
    /// <summary>Caratteri minimi per cercare.</summary>
    public const int MinimoCaratteri = 2;

    /// <summary>Risultati per gruppo: chi cerca un elemento preciso lo trova fra i primi.</summary>
    public const int PerGruppo = 5;

    private static readonly TimeSpan s_pausa = TimeSpan.FromMilliseconds(300);

    private CancellationTokenSource? _ricerca;

    public ObservableCollection<RisultatoRicerca> Risultati { get; } = [];

    /// <summary>Dice cosa si può cercare con i permessi di chi è entrato.</summary>
    public string Suggerimento { get; } = Etichetta(shell);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Aperta))]
    public partial string? Testo { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Aperta), nameof(Vuota))]
    public partial bool Cercato { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Aperta))]
    public partial string? Errore { get; set; }

    /// <summary>Il riquadro dei risultati è visibile dopo una ricerca, finché il testo resta.</summary>
    public bool Aperta => Cercato && (Testo?.Trim().Length ?? 0) >= MinimoCaratteri;

    public bool Vuota => Cercato && Risultati.Count == 0 && Errore is null;

    public string MessaggioVuoto => string.Format(CultureInfo.CurrentCulture, Testi.RicercaNessunRisultato, Testo?.Trim());

    public bool Attiva => shell.VedeClienti || shell.VedeImpianti || shell.VedePreventivi;

    partial void OnTestoChanged(string? value)
    {
        _ricerca?.Cancel();
        Cercato = false;
        if ((value?.Trim().Length ?? 0) < MinimoCaratteri)
        {
            Risultati.Clear();
            return;
        }

        _ricerca = new CancellationTokenSource();
        _ = DopoLaPausaAsync(_ricerca.Token);
    }

    private async Task DopoLaPausaAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(s_pausa, ct);
            await CercaAsync(ct);
        }
        catch (OperationCanceledException)
        {
            // Si è continuato a scrivere: conta solo l'ultima ricerca.
        }
    }

    /// <summary>Cerca subito il testo scritto; la casella la chiama dopo la pausa.</summary>
    public async Task CercaAsync(CancellationToken ct = default)
    {
        var testo = Testo?.Trim();
        if (testo is null || testo.Length < MinimoCaratteri)
        {
            return;
        }

        // Le tre ricerche partono insieme; ognuna solo se il ruolo la permette.
        var clienti = shell.VedeClienti ? shell.Api.CercaClientiAsync(testo, null, 1, PerGruppo, ct) : null;
        var impianti = shell.VedeImpianti ? shell.Api.CercaImpiantiAsync(testo, null, null, 1, PerGruppo, ct) : null;
        var preventivi = shell.VedePreventivi ? shell.Api.CercaPreventiviAsync(testo, null, null, 1, PerGruppo, ct) : null;

        var trovati = new List<RisultatoRicerca>();
        string? errore = null;

        if (clienti is not null)
        {
            var r = await clienti;
            errore ??= r.Valore is null ? r.Messaggio : null;
            trovati.AddRange(Gruppo(Testi.NavClienti, (r.Valore?.Elementi ?? []).Select(c => new RisultatoRicerca(
                Testi.NavClienti,
                c.NomeVisualizzato,
                string.Join(" · ", new[] { TipiCliente.Nome(c.Tipo), c.ComunePrincipale }.Where(v => !string.IsNullOrEmpty(v))),
                () => shell.ApriClienteAsync(c.ClienteId)))));
        }

        if (impianti is not null)
        {
            var r = await impianti;
            errore ??= r.Valore is null ? r.Messaggio : null;
            trovati.AddRange(Gruppo(Testi.NavImpianti, (r.Valore?.Elementi ?? []).Select(i => new RisultatoRicerca(
                Testi.NavImpianti,
                $"{i.Cliente} · {i.TipoImpianto}",
                FormatoImpianti.Indirizzo(i.Indirizzo, i.Civico, null, i.Comune, i.Provincia),
                () => shell.ApriImpiantoAsync(i.ImpiantoId)))));
        }

        if (preventivi is not null)
        {
            var r = await preventivi;
            errore ??= r.Valore is null ? r.Messaggio : null;
            trovati.AddRange(Gruppo(Testi.NavPreventivi, (r.Valore?.Elementi ?? []).Select(p => new RisultatoRicerca(
                Testi.NavPreventivi,
                $"{FormatoCommerciale.Numero(p.Numero, p.Anno)} · {p.Cliente}",
                p.Oggetto,
                () => shell.ApriPreventivoAsync(p.PreventivoId)))));
        }

        ct.ThrowIfCancellationRequested();
        Risultati.Clear();
        foreach (var t in trovati)
        {
            Risultati.Add(t);
        }

        Errore = errore;
        Cercato = true;
        OnPropertyChanged(nameof(Vuota));
        OnPropertyChanged(nameof(MessaggioVuoto));
    }

    private static IEnumerable<RisultatoRicerca> Gruppo(string nome, IEnumerable<RisultatoRicerca> elementi) =>
        elementi.Select((e, i) => e with { Gruppo = nome, PrimoDelGruppo = i == 0 });

    [RelayCommand]
    private async Task ApriAsync(RisultatoRicerca risultato)
    {
        Chiudi();
        await risultato.Apri();
    }

    /// <summary>Invio apre il primo risultato.</summary>
    [RelayCommand]
    private async Task ApriPrimoAsync()
    {
        if (Risultati.Count == 0)
        {
            await CercaAsync();
        }

        if (Risultati.FirstOrDefault() is { } primo)
        {
            await ApriAsync(primo);
        }
    }

    /// <summary>Esc o l'apertura di un risultato svuotano la casella.</summary>
    [RelayCommand]
    private void Chiudi()
    {
        Testo = null;
        Errore = null;
    }

    private static string Etichetta(ShellViewModel shell)
    {
        var cosa = new List<string>();
        if (shell.VedeClienti)
        {
            cosa.Add(Testi.RicercaClienti);
        }

        if (shell.VedeImpianti)
        {
            cosa.Add(Testi.RicercaImpianti);
        }

        if (shell.VedePreventivi)
        {
            cosa.Add(Testi.RicercaPreventivi);
        }

        return cosa.Count switch
        {
            0 => Testi.RicercaNonDisponibile,
            1 => string.Format(CultureInfo.CurrentCulture, Testi.RicercaCerca, cosa[0]),
            _ => string.Format(CultureInfo.CurrentCulture, Testi.RicercaCerca,
                string.Join(", ", cosa.Take(cosa.Count - 1)) + " " + Testi.RicercaE + " " + cosa[^1]),
        };
    }
}
