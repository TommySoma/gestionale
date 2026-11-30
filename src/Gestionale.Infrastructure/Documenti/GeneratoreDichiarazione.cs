using System.Globalization;
using Gestionale.Application.Dichiarazioni;
using Gestionale.Domain.Dichiarazioni;

namespace Gestionale.Infrastructure.Documenti;

/// <summary>
/// PDF della dichiarazione di conformità sul modello dell'allegato I (DM 37/08, come
/// sostituito dal DM 19/05/2010): impresa, impianto, committente e luogo, le quattro
/// voci della dichiarazione, gli allegati, data e due firme a mano (responsabile
/// tecnico e dichiarante), avvertenze per il committente. La relazione sui materiali
/// segue su una pagina sua. Le voci del modello sono quelle del catalogo, con la
/// casella segnata su quella scelta. Una bozza e un annullamento lo dicono in evidenza.
/// </summary>
public sealed class GeneratoreDichiarazione : IGeneratoreDichiarazione
{
    private const string Segnata = "[X]";
    private const string Vuota = "[  ]";
    private const float Rientro = 12;

    private static readonly CultureInfo s_italiano = CultureInfo.GetCultureInfo("it-IT");

    public byte[] Genera(StampaDichiarazione dichiarazione, CatalogoDichiarazioni catalogo)
    {
        ArgumentNullException.ThrowIfNull(dichiarazione);
        ArgumentNullException.ThrowIfNull(catalogo);

        var d = dichiarazione;
        var numero = d.Numero is { } n ? Formato(TestiDocumenti.DicoNumero, n, d.Anno ?? 0) : TestiDocumenti.DicoBozza;
        var pagina = new Impaginatore(TestiDocumenti.Disclaimer);

        pagina.Testo(TestiDocumenti.DicoTitolo, 15, grassetto: true);
        pagina.Testo($"{TestiDocumenti.DicoModello} · {numero}", 9, secondario: true);
        pagina.Spazio(6);

        if (Avviso(d) is { } avviso)
        {
            pagina.Testo(avviso, 11, grassetto: true);
            pagina.Spazio(4);
        }

        Impresa(pagina, d);
        Impianto(pagina, d, catalogo);
        Luogo(pagina, d, catalogo);
        Dichiara(pagina, d);
        Allegati(pagina, d, catalogo);

        pagina.Spazio(8);
        pagina.Testo(TestiDocumenti.DicoDeclina);
        pagina.Spazio(8);
        pagina.Campi([(TestiDocumenti.DicoData, d.DataEmissione is { } data ? Data(data) : TestiDocumenti.DicoNonEmessa)]);
        pagina.Firme(
            Formato(TestiDocumenti.DicoFirmaResponsabile, d.ResponsabileTecnico ?? ""),
            Formato(TestiDocumenti.DicoFirmaDichiarante, d.Dichiarante ?? ""));

        pagina.Sezione(TestiDocumenti.DicoAvvertenze);
        pagina.Testo(TestiDocumenti.DicoAvvertenzeTesto, 9);

        if (d.RelazioneMateriali is { } relazione)
        {
            pagina.NuovaPagina();
            pagina.Testo(TestiDocumenti.DicoRelazioneMateriali, 13, grassetto: true);
            pagina.Testo(Formato(TestiDocumenti.DicoRelazioneDi, numero), 9, secondario: true);
            pagina.Spazio(8);
            foreach (var paragrafo in relazione.Split('\n'))
            {
                pagina.Testo(paragrafo.TrimEnd('\r'));
            }
        }

        return pagina.Pdf($"{TestiDocumenti.DicoTitolo} {numero}", d.RagioneSociale);
    }

    private static string? Avviso(StampaDichiarazione d) => d.Stato switch
    {
        StatiDichiarazione.Bozza => TestiDocumenti.DicoAvvisoBozza,
        StatiDichiarazione.Annullata => Formato(TestiDocumenti.DicoAvvisoAnnullata, d.MotivoAnnullamento ?? ""),
        _ => null,
    };

    private static void Impresa(Impaginatore pagina, StampaDichiarazione d)
    {
        pagina.Sezione(TestiDocumenti.DicoSezioneImpresa);
        pagina.Campi(
        [
            (TestiDocumenti.DicoDichiarante, d.Dichiarante ?? TestiDocumenti.DicoNonIndicato),
            (TestiDocumenti.DicoImpresa, d.RagioneSociale),
            (TestiDocumenti.DicoSettore, d.SettoreAttivita ?? TestiDocumenti.DicoNonIndicato),
            (TestiDocumenti.DicoSede, Indirizzo(d.IndirizzoImpresa, null, d.CapImpresa, d.ComuneImpresa, d.ProvinciaImpresa) ?? TestiDocumenti.DicoNonIndicato),
            (TestiDocumenti.DicoTelefono, d.TelefonoImpresa ?? TestiDocumenti.DicoNonIndicato),
            (TestiDocumenti.DicoPartitaIva, d.PartitaIva ?? TestiDocumenti.DicoNonIndicato),
        ]);
        Scelta(pagina, d.RegistroImpreseNumero is not null,
            Formato(TestiDocumenti.DicoRegistroImprese, d.RegistroImpreseCciaa ?? "…", d.RegistroImpreseNumero ?? "…"));
        Scelta(pagina, d.AlboArtigianiNumero is not null,
            Formato(TestiDocumenti.DicoAlboArtigiani, d.AlboArtigianiProvincia ?? "…", d.AlboArtigianiNumero ?? "…"));
    }

    private static void Impianto(Impaginatore pagina, StampaDichiarazione d, CatalogoDichiarazioni catalogo)
    {
        pagina.Sezione(TestiDocumenti.DicoSezioneImpianto);
        var campi = new List<(string, string)> { (TestiDocumenti.DicoAmbito, $"{d.Ambito}) {d.DescrizioneAmbito}") };
        if (d.TipoGas is { } gas)
        {
            campi.Add((TestiDocumenti.DicoTipoGas, gas));
        }

        if (d.PotenzaImpegnabileKw is { } potenza)
        {
            campi.Add((TestiDocumenti.DicoPotenza, $"{potenza.ToString("0.##", s_italiano)} kW"));
        }

        campi.Add((TestiDocumenti.DicoFineLavori, d.DataFineLavori is { } fine ? Data(fine) : TestiDocumenti.DicoNonIndicato));
        pagina.Campi(campi);

        pagina.Testo(TestiDocumenti.DicoDescrizioneImpianto, 8, grassetto: true, secondario: true);
        pagina.Testo(d.DescrizioneImpianto ?? TestiDocumenti.DicoNonIndicato);
        pagina.Spazio(6);

        pagina.Testo(TestiDocumenti.DicoIntesoCome, 9, grassetto: true);
        foreach (var tipologia in catalogo.Tipologie)
        {
            var scelta = tipologia.Codice == d.Tipologia;
            Scelta(pagina, scelta, scelta && tipologia.RichiedeSpecifica && d.TipologiaSpecifica is { } specifica
                ? Formato(TestiDocumenti.DicoAltroSpecifica, tipologia.Descrizione, specifica)
                : tipologia.Descrizione);
        }
    }

    private static void Luogo(Impaginatore pagina, StampaDichiarazione d, CatalogoDichiarazioni catalogo)
    {
        pagina.Sezione(TestiDocumenti.DicoSezioneLuogo);
        var interno = string.Join(" · ", new[] { d.Scala, d.Piano, d.Interno }.Where(v => v is not null));
        pagina.Campi(
        [
            (TestiDocumenti.DicoCommittente, d.Committente ?? TestiDocumenti.DicoNonIndicato),
            (TestiDocumenti.DicoLuogo, Indirizzo(d.IndirizzoLuogo, d.CivicoLuogo, d.CapLuogo, d.ComuneLuogo, d.ProvinciaLuogo) ?? ""),
            (TestiDocumenti.DicoProprietario, d.Proprietario ?? TestiDocumenti.DicoNonIndicato),
            (TestiDocumenti.DicoScalaPianoInterno, interno.Length > 0 ? interno : "—"),
            (TestiDocumenti.DicoIndirizzoProprietario, d.ProprietarioIndirizzo ?? "—"),
        ]);

        pagina.Testo(TestiDocumenti.DicoUsoEdificio, 9, grassetto: true);
        foreach (var uso in catalogo.UsiEdificio)
        {
            var scelta = uso.Descrizione == d.UsoEdificio;
            Scelta(pagina, scelta, scelta && uso.RichiedeSpecifica && d.UsoSpecifica is { } specifica
                ? Formato(TestiDocumenti.DicoAltroSpecifica, uso.Descrizione, specifica)
                : uso.Descrizione);
        }
    }

    private static void Dichiara(Impaginatore pagina, StampaDichiarazione d)
    {
        pagina.Sezione(TestiDocumenti.DicoSezioneDichiara);
        pagina.Testo(TestiDocumenti.DicoDichiara);
        pagina.Spazio(4);
        Scelta(pagina, d.RispettatoProgetto, Formato(TestiDocumenti.DicoRispettatoProgetto, d.ProgettoRedattoDa ?? "…"));
        Scelta(pagina, d.SeguitaNormaTecnica, Formato(TestiDocumenti.DicoSeguitaNorma, d.NormeTecniche ?? "…"));
        Scelta(pagina, d.MaterialiIdonei, TestiDocumenti.DicoMaterialiIdonei);
        Scelta(pagina, d.ControlloEsitoPositivo, TestiDocumenti.DicoControllo);
    }

    // Gli obbligatori del modello tutti, segnati se presenti; i facoltativi solo quelli indicati.
    private static void Allegati(Impaginatore pagina, StampaDichiarazione d, CatalogoDichiarazioni catalogo)
    {
        pagina.Sezione(TestiDocumenti.DicoSezioneAllegati);
        pagina.Testo(TestiDocumenti.DicoAllegatiObbligatori, 9, grassetto: true);
        foreach (var tipo in catalogo.TipiAllegato.Where(t => t.Obbligo != RegoleDichiarazioni.TipoAllegatoFacoltativo))
        {
            Scelta(pagina, d.Allegati.Any(a => a.TipoAllegato == tipo.Codice && a.Presente), tipo.Descrizione);
        }

        pagina.Spazio(4);
        pagina.Testo(TestiDocumenti.DicoAllegatiFacoltativi, 9, grassetto: true);
        var facoltativi = d.Allegati.Where(a => a.TipoAllegato == RegoleDichiarazioni.TipoAllegatoFacoltativo && a.Presente).ToList();
        if (facoltativi.Count == 0)
        {
            pagina.Testo(TestiDocumenti.DicoNessunFacoltativo, secondario: true, rientro: Rientro);
        }

        foreach (var allegato in facoltativi)
        {
            Scelta(pagina, true, allegato.Descrizione ?? allegato.DescrizioneTipo);
        }
    }

    private static void Scelta(Impaginatore pagina, bool segnata, string testo) =>
        pagina.Testo($"{(segnata ? Segnata : Vuota)} {testo}", rientro: Rientro);

    private static string? Indirizzo(string? via, string? civico, string? cap, string? comune, string? provincia)
    {
        if (via is null && comune is null)
        {
            return null;
        }

        var strada = string.Join(" ", new[] { via, civico }.Where(v => !string.IsNullOrWhiteSpace(v)));
        var citta = string.Join(" ", new[] { cap, comune, provincia is null ? null : $"({provincia})" }.Where(v => !string.IsNullOrWhiteSpace(v)));
        return string.Join(", ", new[] { strada, citta }.Where(v => v.Length > 0));
    }

    private static string Data(DateOnly data) => data.ToString("d MMMM yyyy", s_italiano);

    private static string Formato(string modello, params object[] valori) => string.Format(s_italiano, modello, valori);
}
