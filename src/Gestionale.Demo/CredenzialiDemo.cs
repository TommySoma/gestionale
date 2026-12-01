namespace Gestionale.Demo;

/// <summary>
/// Credenziali pubbliche della demo (ADR 0011): sono scritte nel README, quindi
/// valgono solo su un database di prova e mai in produzione.
/// </summary>
public static class CredenzialiDemo
{
    /// <summary>La stessa password per tutti gli utenti demo.</summary>
    public const string Password = "prova-il-gestionale";

    /// <summary>Segreto TOTP del Titolare in Base32 (20 byte), da aggiungere a un'app di autenticazione.</summary>
    public const string SegretoTotpTitolare = "DEMOGESTIONALEIMPIANTITERMICI234";

    public const string EmailTitolare = "titolare@termo-demo.example";
    public const string EmailAmministrativo = "ufficio@termo-demo.example";
    public const string EmailResponsabileTecnico = "responsabile@termo-demo.example";
    public const string EmailTecnico = "tecnico@termo-demo.example";
    public const string EmailSecondoTecnico = "tecnico2@termo-demo.example";
    public const string EmailSolaLettura = "consulente@termo-demo.example";
}
