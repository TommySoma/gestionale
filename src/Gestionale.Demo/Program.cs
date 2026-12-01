using Gestionale.Demo;

// Carica l'azienda fittizia della demo (ADR 0011) su un database appena migrato.
// Stringa di connessione come app_api e chiave di cifratura dei secondi fattori:
// le stesse dell'API, dalla riga di comando o dalle variabili d'ambiente.
const string VariabileDatabase = "GESTIONALE_DEMO_DB";
const string VariabileChiave = "GESTIONALE_DEMO_CHIAVE_MFA";

var stringaConnessione = args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable(VariabileDatabase);
var chiave = args.Length > 1 ? args[1] : Environment.GetEnvironmentVariable(VariabileChiave);

if (string.IsNullOrWhiteSpace(stringaConnessione) || string.IsNullOrWhiteSpace(chiave))
{
    Console.Error.WriteLine(
        $"Servono la stringa di connessione come app_api e la chiave di cifratura MFA dell'API (Base64, 32 byte): " +
        $"passale come argomenti o nelle variabili {VariabileDatabase} e {VariabileChiave}.");
    return 2;
}

byte[] chiaveMfa;
try
{
    chiaveMfa = Convert.FromBase64String(chiave);
}
catch (FormatException)
{
    Console.Error.WriteLine("La chiave di cifratura MFA non è in Base64.");
    return 2;
}

if (chiaveMfa.Length != 32)
{
    Console.Error.WriteLine("La chiave di cifratura MFA deve essere di 32 byte.");
    return 2;
}

var esito = await CaricatoreDemo.CaricaAsync(stringaConnessione, chiaveMfa, TimeProvider.System, Console.Out, CancellationToken.None);
switch (esito)
{
    case EsitoCaricamento.GiaInizializzato:
        Console.WriteLine("Il database ha già un'azienda: dati demo non caricati.");
        return 0;
    default:
        Console.WriteLine();
        Console.WriteLine("Dati demo caricati. Solo per prova: password e segreto TOTP sono pubblici.");
        Console.WriteLine($"  Titolare:  {CredenzialiDemo.EmailTitolare}  password {CredenzialiDemo.Password}");
        Console.WriteLine($"             segreto TOTP {CredenzialiDemo.SegretoTotpTitolare}");
        Console.WriteLine($"  Tecnico:   {CredenzialiDemo.EmailTecnico}  password {CredenzialiDemo.Password}");
        return 0;
}
