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

## Dalla 1.1.0 (1/1/2027, anteprima approvata da Giuseppe)
- Uno step può stare senza obiettivo (`Obiettivo` 0), senza data (`Senza`: promemoria, resta finche' non e' fatto) o ripetersi (`Giorni`, un bit per giorno da lunedi'; `Volte` = i giorni in cui e' stato fatto). Chi si ripete non va mai in ritardo. `Datato` = ha i suoi giorni.
- `Oggi.cs`: pagina Oggi e revisione della settimana. Oggi conta step da finire, ritardi e ripetizioni di oggi; i promemoria no.
- `Capisci.cs`: legge «chiamare il tecnico venerdi'», «allenamento ogni giorno», «bolletta il 15 gennaio».
- `Veloce.cs`: scrittura veloce con Ctrl + Alt + T. La combinazione la tiene la copia `--avvisi` o la finestra. Le cose scritte passano da `%LOCALAPPDATA%\Tappe\nuovi`, perche' i dati li salva solo la finestra.
- `Claude.cs`, `Proposta.cs`: «Dividi con Claude» usa Claude Code con l'abbonamento, come Video Creator Studio, e si ferma prima dei crediti extra. Niente entra in Tappe senza che Giuseppe lo approvi.
- Calendario: la fascia di un obiettivo c'e' solo nelle settimane in cui ha uno step o la sua data.
- Prove su Linux: `TAPPE_CLAUDE` = un finto Claude, `--prova-testi` legge frasi da tastiera.

## Dalla 1.1.1
- I testi non si tagliano mai: vanno a capo, in tutte le pagine. Le pagine usano tutta la larghezza.
- Righe degli elenchi (`DueRighe`): sopra la data e i tasti, sotto il nome. In Oggi si vedono tutti gli obiettivi senza un prossimo step, con Aggiungi step, Dividi con Claude e Modifica.

## Dalla 1.1.3
- Finestre larghe 760, con un campo grande per scrivere (fino a 1.000 caratteri): «Cosa vuoi ottenere» per gli obiettivi, «Cosa devi fare» per gli step.
- Nelle righe resta scritto solo il tasto degli step; Dividi con Claude, Modifica ed Elimina sono icone (`Mattoni.ConClaude`, `Matita`, `Cestino`). Il cestino chiede conferma al primo clic.

## Dalla 1.1.5
- La scheda Oggi si chiama «Da fare» ed e' divisa per giorno: ritardi, oggi, poi un titolo per ogni giorno in cui comincia qualcosa. Gli obiettivi fermi stanno in Obiettivi, sotto «Senza un prossimo step». Il conto della scheda resta quello di oggi.
- La matita cambia solo il testo (`Testo`). Le date stanno nel calendario (`Mattoni.Calendario`), eliminare nel cestino. Ripetizioni, obiettivo e avviso di uno step: `FinestraStep`, da «Obiettivo, ripetizioni, avviso» o dal blocco sulla linea del tempo.

## Dalla 1.1.6
- «Da fare» ha una barra: Tutte, Oggi, Completate. «Importanti» scartata da Giuseppe. Completate mostra tutto il fatto, per giorno, 30 giorni alla volta.

## Dalla 1.1.7
- Segue i colori scelti pezzo per pezzo in Forma (`pezzi`): tasti con un significato, schede (fondo, scritta, cerchio, barre, cornice), voci di lato, scelta fra poche voci, tasti affiancati, e fondo e bordo dei riquadri (`Stile.Pezzo`).

## Dalla 1.1.10
- Il nome di uno step non si clicca piu', da nessuna parte. La matita di uno step cambia tutto (testo, obiettivo, date, ripetizioni, avviso): vale piu' di quanto scritto per la 1.1.5. Il calendario c'e' solo dove c'e' gia' una data, per rimandare. Anche le righe della linea del tempo hanno calendario, matita e cestino.

## Dalla 1.1.11
- Linea del tempo rifatta: matita e cestino in fondo a destra, niente calendario nelle righe; parte da questa settimana e mostra da quattro a otto settimane (quelle che servono); numero di ogni giorno, fine settimana piu' chiari, bandierina sulla data dell'obiettivo. Il numero dei giorni nel blocco si vede sempre.

## Dalla 1.1.12
- I trattini degli step si riempiono da sinistra, qualunque step si chiuda.
- Gli step senza data e che si ripetono si riordinano trascinandoli (`RigaMobile`). L'ordine e' quello dell'elenco `Step` nei dati.

## Dalla 1.1.13
- Il cestino non cambia scritta: apre una finestrella di conferma accanto al tasto (`Mattoni.Cestino`). Vale ovunque.
- Sulle righe da riordinare il puntatore resta quello normale.

## Dalla 1.1.14
- Voci di lato: fatti su tutti («5/13») e trattini sotto il nome appena l'obiettivo e' cominciato (`Mattoni.TrattiniLarghi`). Basta uno step fatto e l'obiettivo e' in corso, anche nel Calendario (`StatoDi`).
- Niente piu' divisione «Senza un prossimo step»: un elenco solo, con quelli fermi in fondo.

## Dalla 1.1.15
- Pagina dell'obiettivo: giorni che restano e scadenza in grande, in fondo a destra (la scadenza per ultima). Rossa se e' passata e manca qualche step. Tolta «Da finire entro» sotto il titolo.

## Dalla 1.1.16
- Voci di lato in ordine di scadenza, la piu' vicina in alto; gli obiettivi finiti in fondo.
- Divisore tra giorni che restano e scadenza.
