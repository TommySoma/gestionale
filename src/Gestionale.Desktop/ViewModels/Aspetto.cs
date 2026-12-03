using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gestionale.Desktop.Servizi;
using Gestionale.Desktop.Tema;

namespace Gestionale.Desktop.ViewModels;

/// <summary>Una palette tra cui scegliere, con l'anteprima disegnata nei suoi colori.</summary>
public sealed partial class VocePalette(Palette palette) : ObservableObject
{
    public Palette Palette { get; } = palette;

    public string Nome => Palette.Nome;

    [ObservableProperty]
    public partial bool Scelta { get; set; }
}

/// <summary>
/// Modalità chiara o scura e palette dei colori. Ogni scelta vale subito, così si vede
/// l'effetto senza confermare; Chiudi lascia le cose come sono.
/// </summary>
public sealed partial class AspettoViewModel : DialogoViewModel
{
    private readonly PreferenzaTema _tema;

    public AspettoViewModel(ShellViewModel shell, PreferenzaTema tema) : base(shell)
    {
        _tema = tema;
        Palette = [.. CatalogoPalette.Tutte.Select(p => new VocePalette(p) { Scelta = p == tema.Palette })];
    }

    public IReadOnlyList<VocePalette> Palette { get; }

    public bool ModalitaSistema
    {
        get => _tema.Corrente == CodiciTema.Sistema;
        set => ScegliModalita(value, CodiciTema.Sistema);
    }

    public bool ModalitaChiara
    {
        get => _tema.Corrente == CodiciTema.Chiaro;
        set => ScegliModalita(value, CodiciTema.Chiaro);
    }

    public bool ModalitaScura
    {
        get => _tema.Corrente == CodiciTema.Scuro;
        set => ScegliModalita(value, CodiciTema.Scuro);
    }

    [RelayCommand]
    private void ScegliPalette(VocePalette voce)
    {
        _tema.ImpostaPalette(voce.Palette.Codice);
        foreach (var altra in Palette)
        {
            altra.Scelta = altra == voce;
        }
    }

    // Un pulsante già premuto che si ripreme manda false: la scelta resta quella di prima.
    private void ScegliModalita(bool premuto, string codice)
    {
        if (premuto)
        {
            _tema.Imposta(codice);
        }

        OnPropertyChanged(nameof(ModalitaSistema));
        OnPropertyChanged(nameof(ModalitaChiara));
        OnPropertyChanged(nameof(ModalitaScura));
    }

    protected override Task<string?> EseguiAsync() => Task.FromResult<string?>(null);
}
