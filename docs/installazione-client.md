# Installare il client desktop

Il client desktop si installa sul computer di chi lavora in ufficio o sul campo e si collega al server del gestionale. Per provarlo senza un server, avvia prima la [demo locale](../README.md#demo-locale).

> Il software aiuta a compilare i documenti: la firma e la responsabilità restano a chi li firma. I valori normativi delle voci di prova vanno verificati sui testi ufficiali.

## Quale file scaricare

Dalla pagina [Releases](https://github.com/TommySoma/gestionale/releases) del progetto:

| Sistema | File |
| --- | --- |
| Windows 10 e 11 (64 bit) | `Gestionale-win-x64-Setup.exe` |
| macOS su Apple Silicon (M1 e successivi) | `Gestionale-osx-arm64-Setup.pkg` |
| macOS su Intel | `Gestionale-osx-x64-Setup.pkg` |

Gli altri file della release (`.nupkg`, `releases.*.json`, versioni portable) servono agli aggiornamenti o a chi non vuole installare.

## Perché il sistema mostra un avviso

Gli installer non hanno una firma digitale a pagamento: è un progetto open source con licenza MIT. Windows e macOS mostrano quindi un avviso la prima volta. Il codice è pubblico, e gli installer li costruisce GitHub Actions dal codice del repository: si può controllare il workflow `rilascio.yml` e il log della compilazione.

### Windows (SmartScreen)

1. Apri `Gestionale-win-x64-Setup.exe`.
2. Se compare "Windows ha protetto il PC", fai clic su **Ulteriori informazioni**.
3. Fai clic su **Esegui comunque**.

L'installazione non chiede privilegi di amministratore: il programma va nella cartella dell'utente, con un collegamento sul desktop e nel menu Start. Se il computer usa Smart App Control o un criterio aziendale che blocca i programmi senza firma, Windows non mostra il pulsante: in quel caso serve l'aiuto di chi gestisce il computer.

### macOS (Gatekeeper)

1. Apri il file `.pkg`. macOS dice che non può verificare lo sviluppatore: fai clic su **OK** (o **Fine**).
2. Apri **Impostazioni di sistema > Privacy e sicurezza** e scorri fino a **Sicurezza**.
3. Accanto al messaggio sull'installer bloccato fai clic su **Apri comunque** e conferma con la password del Mac.
4. Segui l'installazione. La prima volta che apri il gestionale potrebbe servire di nuovo **Apri comunque**, sempre in **Privacy e sicurezza**.

## Primo avvio

1. Nella schermata di accesso controlla l'**indirizzo del server**. Con la demo locale è `http://localhost:5225`, già impostato.
2. Entra con email e password. Il Titolare e l'Amministratore di sistema configurano il secondo fattore con un'app di autenticazione al primo accesso; nella demo il Titolare ha già il segreto pubblicato nel README.

Le credenziali di accesso restano nel portachiavi del sistema (Gestione credenziali di Windows, Portachiavi di macOS), mai in un file.

## Disinstallare

- **Windows:** Impostazioni > App > App installate > Gestionale impianti > Disinstalla.
- **macOS:** trascina Gestionale impianti dalla cartella Applicazioni al Cestino.

La disinstallazione lascia le preferenze non segrete (server, ultima email, tema) in `impostazioni.json`, nella cartella `Gestionale impianti` dentro `%AppData%` su Windows e dentro `~/Library/Application Support` su macOS: si può cancellare a mano. Per togliere anche la sessione salvata nel portachiavi del sistema, esci dal menu utente prima di disinstallare.
