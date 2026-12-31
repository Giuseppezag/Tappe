# Tappe
App Windows di Giuseppe: macro obiettivi divisi in step fissati nel tempo. Fatta seguendo `IPForma\FORMA\PROGRAMMAZIONE\NUOVA-APP.md`.
- `App.xaml`, `Vcs/`, `TastiFinestra.cs`, `Pezzi.cs`: copiati da Forma 1.0.7 senza ritocchi. Per cambiare aspetto si parte da li'.
- `Mattoni.cs`: pezzi di Tappe costruiti con quelli di Forma. `Linea` e `Blocco` (la linea del tempo) in Forma non c'erano.
- `MainWindow.cs` barra e schede, `Pagine.cs` le schermate, `Finestre.cs` le finestre e il campo per scegliere un giorno.
- `Dati.cs`: dati in `%LOCALAPPDATA%\Tappe\dati.json`, con `.bak` e una copia al giorno (le ultime 14) in `IPForma\TAPPE\Copie`. Indietro e avanti passano tutti da `Dati.Cambia`.
- `Avvisi.cs`: un avviso al giorno dalle 8. Con «Parti con Windows» gira una copia senza finestra (`--avvisi`). `--prova-avviso` ne manda uno di prova.
- `Installa.cs`, `Aggiorna.cs`: come in Forma. Aggiornamenti da `IPForma\TAPPE\PROGRAMMAZIONE\Aggiornamento\Tappe-update-1.0.N.exe`.

## Scelte di Giuseppe (31/12/2026)
- Schede in alto alte 40 (versione sua in Forma).
- Voci di lato: pallino con lo stato e numero. Pagina vuota: titolo a puntini. Nome «Tappe» «per ora va bene».

- Calendario: una fascia per ogni obiettivo, dal giorno in cui e' nato alla sua data (bandierina), sopra i suoi step.
- Schede in alto: numero, cerchio e barra con l'avanzamento vero. Regole nei conti di `Dati.cs` (`ContoOggi`, `ContoObiettivi`, `ContoMese`). Oggi = step che finiscono oggi e ritardi, non quelli lunghi in corso.
- «I tuoi obiettivi» ha a destra quanti sono.
- Mai svuotare e rifare cio' che e' a schermo: lampeggia. Le pagine passano da `Mostra` (scambio a pagina disegnata), le schede cambiano aspetto sul posto.

## Compilare (.NET 10, anche senza Windows)
`dotnet publish -c Release -r win-arm64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:Version=1.0.N -o out`

Per provarla su Linux: `dotnet build`, Xvfb, e `TAPPE_OGGI=2026-12-31` per fissare il giorno.

## Dalla 1.0.4
- Sistema grafico di Microsoft (WinUI 3) al posto di Uno. Si compila con `strumenti/pub.sh` del repository Forma. `Tappe.csproj` (Uno) resta solo per le prove su Linux.
- `Stile.cs`: segue da sola i componenti scelti in Forma (`IPForma\FORMA\scelte.json` e `varianti.json`). Ogni pezzo nuovo va creato passando da li'.
