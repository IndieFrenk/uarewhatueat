# STATO DEI LAVORI

Aggiornato il 26/12/2026. Serve a ripartire senza la conversazione. La storia sta in `TRAMA.md`, i testi in `DIALOGHI.md`, lo storico in `ROADMAP.md`.

## Dove siamo (26/12/2026)

Tutto è in `master`. Le correzioni della prima prova di Francesco (`NOTE_PROVA_1.md`) sono fatte: tasti configurabili (`UI/Tasti.cs`), prologo riscritto in dieci quadri, persone con giunti morbidi e volti scolpiti (`Tessuto.cs`, `Viso.cs`), casa con bagno e camera, TV con due canali, primo giorno guidato dai pensieri (`Core/PrimoGiorno.cs`), giorno lungo il doppio, clienti in aumento, consegne chiare dal giorno 2, cibo dai kit (`Game/Cibo.cs`, `Docs/CIBO_ASSET.md`), archi di mattoni, passi secondo il terreno, urti dei mezzi.

**Testi:** `TESTI.docx` li ha tutti, con foto e contesto (contesti in `tools/Testi/contesti.json`, foto in `tools/Testi/foto`; serve python-docx; l'indice lo riempie `tools/Testi/indice.ps1`). Francesco corregge lì; poi `python tools/Testi/testi.py applica` li rimette nel codice, si compila e si rilancia `estrai`. Non rigenerarlo mentre lui lo sta correggendo: perderebbe le modifiche.

**Provato in Unity** con azioni chiamate da codice: prologo intero, pausa e salto nel prologo, stanze di casa, TV, bottega, chiesa, primo cliente, vespa in curva e contro i muretti, menu. **Non provato:** mouse e tastiera veri, consegne fino alla porta, dieci giorni di fila coi tempi nuovi, ascolto dei passi.

Difetto minore noto: il giorno 2, se il prodotto chiesto per la consegna è finito, la consegna non si può chiudere e il pensiero la ricorda fino a sera.

## Prossimi passi

1. Francesco prova la build nuova e corregge `TESTI.docx`.
2. Francesco ascolta i suoni vecchi e decide se togliere `Assets/Resources/CanoloAudio`.
3. Misurare le prestazioni nella build. `ResortTown` non ha un file di licenza: verificare da dove viene o toglierlo.

## Decisioni di Francesco

- Dieci giorni, 16-25 dicembre 1996, epilogo il 26. Novena ogni sera.
- **Gli spostamenti sono fisici, mai scelte.** Si esce di casa e si va a piedi, in vespina o in apecar. Bottega: si gira il cartello APERTO o CHIUSO. Sera: suona la campana, se dai la mano a Giulia viene con te, e conta dove vai davvero (chiesa, bar, ex cinema). Scuola: la accompagni. Notte: torni a casa e vai a letto. Via il tasto N e i teletrasporti tra le fasi. Resta la dissolvenza breve sulle porte degli interni (da confermare).
- Anna, la moglie, è morta di malattia. Padre e figlia iniziano col simbolo in fronte grazie a come cucinava lei; lo perdono col dolore. Il compito del padre è essere più forte.
- Cinque ricette: pane (Rosa), maccheroni al ferretto con sugo di capra (Rocco), stocco alla mammolese (Salvatore), cicoria e fagioli (Assunta), nacatole (Nonna Caterina). Il 23 le nacatole, il 24 le zeppole salate. Farina e lievito madre da Rosa.
- Tempo con Giulia la sera o chiudendo prima, senza guadagnare. Bambini sempre meno, mai mostrato né spiegato.
- La lista con le foto esiste solo nella macelleria aliena, nel finale. Giulia non si vede mai mentre le succede qualcosa. Niente sangue né corpi.
- Quattro finali: La passeggiata, Il primo della lista, La tavola, La tavola lunga. Tutti chiudono in nero con YOU ARE WHAT YOU EAT.
- Passo unico: 1,5 m/s, corsa 2,4, nessuna oscillazione della camera.
- Il centro del paese (x -62..58, z -100..14) è approvato: non cambia senza il suo sì. Mostrargli il confronto delle texture.
- Personaggi: lo stile piace, vanno differenziati uno per uno.
- Il marchio in fronte è stato ridisegnato simmetrico: i vecchi segni a uncino ricordavano simboli nazisti, non riusarli.
- Setta: piaceri del mondo come via alla purificazione, tema solo alluso, solo adulti, Giulia esclusa.

## Domande aperte per Francesco

- Nome del protagonista (ora «Tu»). L'insegna dice «ALIMENTARI DA ANNA»: va bene?
- Farina «del frantoio» o del mulino? Nei testi è «macinata a pietra».
- Nomi della setta: Le Fronti Pulite, Fratello Elia, Signora Nives.
- Tabella dei dieci giorni, quarantena che tace le sparizioni e segreti dei quattro paesani minori: segnati [proposta] in `TRAMA.md`.
- Idee: disegno sul frigo con un bambino in meno, lievito con un nome, Nina che chiede di restare a cena.
- Testo della lapide della chiesa.

## Difetti noti

- Sugli schermi 21:9 dialoghi e fogli sono piccoli. Volantino della setta senza foglio da leggere. Evidenziazione marrone nei dialoghi fuori stile. Nel televideo una riga può uscire dal riquadro e il pulsante «Spegni» è marrone.
- La porta d'ingresso della bottega ha un'anta fusa nel modello: i clienti la attraversano.
- Alcune schiere di case hanno lunghi muri senza finestre (`canolo_nuova_edifici.py`, condizione `'sfrangiata'`).
- Alternare cena vera e confezionata era troppo indulgente: obiettivo 60-70% di finali salvi.
- Non ancora provati con mouse e tastiera veri.

## Regole di lavoro

- Agenti: massimo 6, Sonnet; se non basta, Opus. Unity a uno solo per volta, gli altri in worktree.
- Verifiche: `dotnet build tools/CompileCheck`, `dotnet run --project tools/LogicTests`.
- `git add -A`, nessun file oltre 100 MB: il mondo cotto è diviso in più file `Game_Mondo*.asset`.
- La chiave API non ha credito e non serve: da cancellare e revocare.

## Scene a giocatore libero (25/12/2026)

Novena, messa della domenica, ex cinema e pranzo di Natale non sono più filmati: niente `Regia.Inizia`, si usa `ScenaViva` (in `NovenaScena.cs`) e `Cose.Panca` per sedersi. Restano guidati la passeggiata finale, gli epiloghi e il prologo. **Provati in Unity il 25/12** (azioni chiamate da codice, non con tastiera e mouse): Novena dall'ingresso all'uscita, ex cinema da seduti, pranzo fino alla passeggiata. **Non provati:** messa della domenica, uscita e rientro a messa in corso, arrivo in ritardo, mezzanotte. I test si dividono in gruppi: `LogicTests.dll Balance`, `LogicTests.dll Natale Giornata`.

## Revisione finale Opus 5.6 (25/12/2026): pubblicabile

Bloccanti trovati e corretti: neve sul pavimento della bottega, corda/cartella/casco viola nella build, indizio di Nives su Giulia (ora il camionista guarda la pancia al padre). Muri viola risolti con la ricottura (89204440).
Corretti dopo: bacheca della chiesa senza volti (la lista con le foto sta solo nel finale), messa di mezzanotte dalle 22:30, Anna coi capelli lunghi, nuvolette senza parole orfane, niente chiacchiere in chiesa, nome del programma «You Are What You Eat» (il salvataggio vecchio viene copiato).
Aperti minori: TV spenta quando il testo dice accesa.
Non provati: ex cinema giorni 6-9, mezzi, bar di sera, quaderno, prologo intero, partita vera di dieci giorni con tastiera e mouse.
Nome del paese: Serranivera (deciso il 25/12/2026), sostituito in testi, insegne, lapide e crediti. Vecchi suoni in `CanoloAudio`: Francesco li ascolta da `Docs/Audio/ascolta.html` e decide.

## Fine settimana (ramo finesettimana)
- Sabato 21 solo mattina, domenica 22 chiuso; gita a funghi, Giulia che si allontana, rifugio: Core/Gita.cs, Game/Natale/FineSettimana.cs, modelli da design/modelli-3d/strumenti/funghi.py.
- Solo compilato e provato nei test logici: in Unity vanno guardati posizioni (funghi -10,88; radura -30,106; casotto -52,108), spiraglio, figure e alberi addosso. Prove: menu «Sabato nel bosco» e «Rifugio».
## Coerenza della mappa (25/12/2026)

Corretti: scalinata accanto al bar (ora porta a un sentiero e all'area pic-nic nella pineta), ingresso del parco da Via Manzoni, neve lungo i cordoli e sul piazzale del bar, finestre di casa, vaso al pranzo, lenzuolo della setta davanti a una finestra. Aperti: Via Volta finisce contro la ringhiera del viale (aspetta la decisione sul varco); la neve a terra copre solo il centro (x -62..60, z -80..38); lunghi muri ciechi in periferia.

## Fine settimana e mappa (25/12/2026, notte)
- Funghi (73,92), radura (107,106), casotto (119,124): bosco vero a nord-est. Confine spostato a z 150 (`canolo_nuova.json`, `Isolamento.Perimetro`). Percorso a piedi verificato con ricerca su griglia.
- Provato in Unity (azioni da codice): arrivo nel bosco, scena dello spiraglio, Giulia nella radura, organo della domenica, Adeste a mezzanotte. **Non provato:** la gita dall'inizio alla fine a mano (proposta a pranzo, raccolta, allontanamento, abbraccio, pasta coi funghi), battute di Vittorio e Don Mario dopo il rifugio.
- Rampa del bar: ora porta a un sentiero e a un'area pic-nic. Foto in `design/confronti/mappa` e `design/confronti/bosco`.
- Deciso da Francesco: Via Volta aperta sul viale (due varchi in `canolo_nuova.json`), varco del parco e sentiero del pic-nic approvati. Vecchi suoni `CanoloAudio`: li deve ancora ascoltare.

## La bottega come arma (26/12/2026)

Cinque idee riprese dal GDD di luglio («We are what we eat» sul Desktop), adattate alla regola di oggi: si salva chi mangia sano.
Regole in `Core/Registro.cs` (test `Registro`), scena in `Game/BancoTaglio.cs` e `Game/Vetrina.cs`.

- **Quaderno [J] > «Chi compra cosa»:** per ogni paesano gli ultimi giorni di spesa e com'era la fronte. In fondo il libretto dei crediti. Riporta i fatti, non li spiega.
- **Banco del taglio:** il cliente chiede da uno a tre etti; si tiene premuto E sull'affettatrice, si legge il peso, si incarta. Il listino è al chilo, un pezzo intero vale 1 kg.
- **Parole al cliente** (E su di lui al banco o alla cassa): «Prenda questo, invece», «È finito» / «Questo non te lo posso dare», «Offre la casa». Una volta per visita ciascuna. Conta la fiducia; le bugie ripetute si scoprono.
- **È già successo:** la conta di Nonna Caterina (dal giorno 4) e il libro dei morti in chiesa (1656, 1817, 1996), dal giorno 4 e se Don Mario si fida.
- **Altro:** credito sul libretto, vetrina che attira, colazione di Giulia.

Provato in Unity con azioni chiamate da codice, **non con mouse e tastiera**: in particolare tenere premuto E per affettare. Il bilanciamento non è stato rifatto giocando.
Limite noto: dalla strada il vetro è opaco e il prodotto in vetrina non si vede.
Non ripresi: 40 giorni, ricercatore, dottoressa, mensa.

## Errori trovati leggendo tutti i testi: corretti (26/12/2026)
- Agenti ai posti di blocco: battute gentili il 20 e 21, dure dal 22 (`Blocchi.Parla`).
- Comunicati: il 16 nell'avviso del risveglio; 17, 18 e 19 dalla radio di una finestra quando apre la bottega, dopo gli altri avvisi (`GameFlow.Radio`); dal 20 dall'altoparlante. Tutti restano nel quaderno.
- Quaderno di Anna: pagina «Come si fanno» coi cinque procedimenti.
- Giulia: risponde secondo la cena vera (`Natale.UltimoPasto`, traccia `pasto:giorno:tipo` in Clues); la fronte si confronta con la notte prima (`Natale.SegnoCambiato`).
- Accordi: chiuso/chiusa, uno/più spariti, 1 pezzo, brindisi al bar senza «lui».
- Finale della passeggiata: torna la prima frase di Elia. Nuvolette disegnate dopo la nebbia, che le sbiadiva.
- Restano senza uso i racconti di `Endings.Body` (sostituiti dalle scene): non si mostrano di proposito.

