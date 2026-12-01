using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Gestionale.Api.Endpoint;
using Gestionale.Demo;
using Microsoft.AspNetCore.Mvc.Testing;
using OtpNet;

namespace Gestionale.Tests.Integration;

/// <summary>
/// I dati demo (ADR 0011) si caricano su un database appena migrato passando dai servizi;
/// poi si entra nell'API con le credenziali pubblicate, TOTP del Titolare compreso.
/// </summary>
[Trait("Category", "Integration")]
public sealed class TestDatiDemo : IAsyncLifetime
{
    private readonly DatabaseFixture _database = new();
    private readonly byte[] _chiaveMfa = RandomNumberGenerator.GetBytes(32);
    private WebApplicationFactory<Program>? _fabbrica;

    public async ValueTask InitializeAsync()
    {
        await _database.InitializeAsync();

        _fabbrica = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Database", _database.StringaConnessioneApi);
            b.UseSetting("Autenticazione:ChiaveFirma", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            b.UseSetting("Autenticazione:ChiaveCifraturaMfa", Convert.ToBase64String(_chiaveMfa));
            b.UseSetting("Autenticazione:LimiteRichiesteAccessoAlMinuto", "1000");
        });
    }

    [Fact]
    public async Task CaricaUnaVoltaSolaEPermetteDiEntrareComeTitolareETecnico()
    {
        var ct = TestContext.Current.CancellationToken;

        var primo = await CaricatoreDemo.CaricaAsync(_database.StringaConnessioneApi, _chiaveMfa, TimeProvider.System, TextWriter.Null, ct);
        Assert.Equal(EsitoCaricamento.Caricato, primo);

        // Su un database già inizializzato non tocca nulla.
        var secondo = await CaricatoreDemo.CaricaAsync(_database.StringaConnessioneApi, _chiaveMfa, TimeProvider.System, TextWriter.Null, ct);
        Assert.Equal(EsitoCaricamento.GiaInizializzato, secondo);

        // Titolare: password e codice TOTP calcolato dal segreto pubblicato.
        using var anonimo = Client();
        var accesso = await LeggiAsync<RispostaAccesso>(await anonimo.PostAsJsonAsync(
            "/api/accesso", new { email = CredenzialiDemo.EmailTitolare, password = CredenzialiDemo.Password }, ct));
        Assert.Equal("mfa_richiesto", accesso.Esito);

        using var passaggio = Client(accesso.TokenPassaggio);
        var codice = new Totp(Base32Encoding.ToBytes(CredenzialiDemo.SegretoTotpTitolare)).ComputeTotp(DateTime.UtcNow);
        var verifica = await LeggiAsync<RispostaAccesso>(await passaggio.PostAsJsonAsync("/api/accesso/mfa", new { codice }, ct));
        Assert.Equal("completato", verifica.Esito);

        using var titolare = Client(verifica.Token!.TokenAccesso);
        Assert.Equal(8, await TotaleAsync(titolare, "/api/clienti", ct));
        Assert.Equal(8, await TotaleAsync(titolare, "/api/impianti", ct));
        Assert.Equal(5, await TotaleAsync(titolare, "/api/preventivi", ct));
        Assert.True(await TotaleAsync(titolare, "/api/rapporti-controllo", ct) >= 4, "Le manutenzioni con controllo creano le bozze dei rapporti.");
        Assert.True(await TotaleAsync(titolare, "/api/scadenze?giorni=7", ct) >= 3, "La pagina Oggi deve mostrare scadenze scadute o della settimana.");

        // Tecnico: senza secondo fattore, vede i propri interventi di oggi.
        var tecnico = await LeggiAsync<RispostaAccesso>(await anonimo.PostAsJsonAsync(
            "/api/accesso", new { email = CredenzialiDemo.EmailTecnico, password = CredenzialiDemo.Password }, ct));
        Assert.Equal("completato", tecnico.Esito);

        var fuso = TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome");
        var mezzanotte = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, fuso).Date;
        var inizio = new DateTimeOffset(mezzanotte, fuso.GetUtcOffset(mezzanotte));
        var da = Uri.EscapeDataString(inizio.ToString("O"));
        var a = Uri.EscapeDataString(inizio.AddDays(1).ToString("O"));
        using var clientTecnico = Client(tecnico.Token!.TokenAccesso);
        Assert.Equal(2, await TotaleAsync(clientTecnico, $"/api/interventi?da={da}&a={a}", ct));
    }

    private HttpClient Client(string? token = null)
    {
        var client = (_fabbrica ?? throw new InvalidOperationException("API non avviata.")).CreateClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return client;
    }

    private static async Task<T> LeggiAsync<T>(HttpResponseMessage risposta)
    {
        risposta.EnsureSuccessStatusCode();
        return (await risposta.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<int> TotaleAsync(HttpClient client, string percorso, CancellationToken ct)
    {
        var risposta = await client.GetAsync(percorso, ct);
        risposta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await risposta.Content.ReadAsStringAsync(ct));
        return json.RootElement.GetProperty("totale").GetInt32();
    }

    public async ValueTask DisposeAsync()
    {
        if (_fabbrica is not null)
        {
            await _fabbrica.DisposeAsync();
        }

        await _database.DisposeAsync();
    }
}
