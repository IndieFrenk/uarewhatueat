# ROADMAP

Prossimo ciclo di sviluppo [Paese e bottega](PAESE_E_BOTTEGA.md).

Stato al 26/12/2026. Le voci sotto sono in parte storiche: per i lavori in corso vale `STATO.md`. Legenda: [x] fatto, [~] fatto in parte, [ ] da fare.

## Motore

**Unity 6 (6000.2.6f2) con URP**, confermato. Alternative valutate: Godot 4 (leggero, ma si perderebbero codice, scena, asset Kenney/FSP e il flusso Rider) e Unreal 5 (troppo pesante per un gestionale con un tocco di horror, C++/Blueprint senza vantaggi qui). Unity ha già controller in prima persona, fisica degli oggetti, NavMesh e TextMesh, e l'editor è collegato via MCP. Nota: la pipeline è URP, non HDRP.

Verifiche senza aprire l'editor:
- `dotnet build tools/CompileCheck`: compila `Assets/src` contro le DLL di Unity.
- `dotnet run --project tools/LogicTests`: test della logica pura in `Assets/src/Core` (marchio, soldi, notti, finali).

## Architettura

- `Assets/src/Core`: logica pura senza UnityEngine (`GameState`, `MarkRules`, `Economy`, `Villager`, `Product`). Testabile.
- `Assets/src/Game`: sistemi Unity (mondo, clienti, flusso della giornata, dialoghi, atmosfera). `WorldAnchors` collega il mondo ai sistemi.
- `Assets/src/UI`: UI costruita da codice (`UIKit`: notifiche, menu a scelte).
- Il mondo si costruisce da codice (`GameBootstrap` + `WorldBuilder`) partendo da `negozio_layout.json`, così la scena non va montata a mano. Il menu «uarewhatueat/Cuoci il mondo nella scena» lo salva dentro `Game.unity` (mesh e materiali generati in `Game_Mondo.asset`) per vederlo e ritoccarlo nell'editor; in Play `GameBootstrap` non lo ricostruisce. Dopo modifiche a `WorldBuilder` va ricotto (perde i ritocchi a mano).

## Gioco: funzionalità essenziali
Fase 0, contratti (Opus):
- [x] Motore scelto, strumenti di verifica, contratti condivisi (`Core`, `WorldAnchors`, `Interactable`, `UIKit`).

Fase 1, sistemi base:
- [x] Regole del marchio, soldi senza bancarotta, presa notturna casuale e graduale, con test.
- [x] Catalogo prodotti anni 90 in lire (naturale, industriale, dolci, alcol, fumo) e paesani con abitudini.
- [x] Mondo costruito da codice: negozio da `negozio_layout.json`, casa, bar, passaggi tra i luoghi, scena di gioco.
- [x] Flusso della giornata: orologio fermo nei momenti di respiro, fasi (mattina, negozio, pranzo, negozio, sera, bar, notte), 7 giorni.
- [x] HUD: ora, giorno, soldi, prompt di interazione, notifiche.

Fase 2, gameplay:
- [x] Clienti: entrano, prendono prodotti dagli scaffali, fanno la fila, pagano alla cassa se il prezzo va bene. Quello che comprano finisce nella loro dieta.
- [x] Ordini al camion: menu nel magazzino, consegna la mattina dopo, industriale in offerta.
- [x] Dialoghi: bar la sera, cospirazionista, TG del mattino, avvertire i paesani (deriso), pezzi della scritta e decifrazione.
- [x] Figlia: cena scelta dal padre, dolci di nascosto, segnali (carte di caramelle, marchio sbiadito). Specchio per vedere la propria fronte.
- [x] Atmosfera: luci che tremolano, nebbia, la luce sopra la valle nelle notti di presa, vuoti lasciati dai presi.

Fase 3, chiusura:
- [x] Finali (perdita, salvo da soli, salvezza condivisa, amaro) e schermata finale.
- [x] Primo playtest nell'editor: menu «uarewhatueat/Crea scena di gioco», apri `Assets/Scenes/Game.unity`, Play. Giocati 7 giorni fino al finale, corretti Vittorio e Lucia mai attivi (id vs ruolo), segnali di Giulia coperti dal toast, finale se viene preso il padre, prompt E doppio.
- [~] Bilanciamento in `GlobalConfig`, giro completo di 7 giorni: Vittorio prendibile dalla notte 4, bere al bar facoltativo, caffè, offrire da bere 3000 lire, spese fisse 25000 lire/giorno, merce del camion col prezzo base, orologio che corre al bar, notte più buia. Da ritarare giocando con mouse e tastiera.
- [x] Includere lo shader «Universal Render Pipeline/Lit» e «Universal Render Pipeline/Terrain Lit» tra quelli sempre inclusi prima di fare una build (il mondo usa `Shader.Find`).
- [x] Tasto N ignorato con menu aperto/input bloccato.

Comandi in gioco: WASD e mouse, E usa e prende, clic sinistro posa, clic destro lancia, P prezzo dell'oggetto in mano, N passa alla fase dopo nei momenti di respiro, J quaderno degli indizi.

## Modelli 3D e mondo (cartella `design/modelli-3d`)
- [x] v1: schema di negozio, personaggi, paese, prodotti.
- [x] v2: texture procedurali, rilievo simulato, molto più dettaglio.
- [x] v3: punti ricevuti da Francesco il 16/11:
  - [x] Personaggi: controllo delle sovrapposizioni di mesh (`strumenti/controlla_mesh.py`) e correzione delle facce complanari (cinture, suole, grembiuli, fusciacca, spalle).
  - [ ] Personaggi: Francesco cerca i modelli. Quelli attuali restano segnaposto e **non vengono salvati come file** nella repo. Rimettere il marchio come decal sui modelli nuovi.
  - [x] Banco affettati dettagliato: vetrina con vassoi, mortadella e formaggi, prosciutto su morsa con coltello, bilancia con display, affettatrice (lama, protezione, carrello, affilatoio, manopola), carta oleata, coltelliera, prosciutti e salami appesi.
  - [x] Paese da codice (VillageDressing): chiesa con campanile, macelleria, fioraio, tabacchi, osteria, fontana, panchine, monumento, cabina SIP, auto, insegne; negozio esterno a due piani.
  - [x] Prodotti riconoscibili (ProductLook): bottiglie, scatole, sacchetti, salumi, etichette per industriale.
  - [~] Canolo Nuovo (RC) ricostruito sulla planimetria reale: rilievo EU-DEM, 148 edifici con la sagoma vera girati verso la strada, strade, recinti, bosco, serra, laghetto, chiesa «Madonna della Neve». In corso: Terrain da `dati/canolo_quote.json` e sagome edifici fuori dalla piazza.
    - [ ] Confermare quali edifici sono negozio, macelleria, osteria e negozio di piante (oggi scelti per vicinanza al centro).
    - [ ] Rifinire: tetti diversi per forma, balconi, muri a secco, vegetazione varia (castagni, ulivi), illuminazione notturna del paese.
    - [ ] Rilievo più fitto vicino al centro (oggi circa 15 m) e strade che seguono il terreno con scarpate.
- [x] v4: negozio con spazio per muoversi dietro il banco e la cassa e una parte di magazzino.
  - [x] Negozio largo 6 m (era 5): corridoio di 1 m dietro banco affettati e cassa, passaggio di 80 cm tra i due, porta del magazzino in fondo al corridoio.
  - [x] Magazzino 6 x 3,5 m: scaffali metallici con scatole, bancali con carico, sacchi, congelatore, carrello a mano, scrivania con registro, serranda per le consegne.
  - [x] Visore: camminata in prima persona (W A S D, frecce a schermo) con collisioni. `obj_v4/negozio_layout.json` elenca posizioni e ingombri per ricostruire il negozio in Unity.
  - [ ] Magazzino completo (cella frigorifera, zona carico e scarico) e scale verso un eventuale piano superiore.
  - [ ] Porte e passaggi interattivi: flap del banco, porta del magazzino apribile.
- [ ] Texture dipinte a mano al posto di quelle procedurali.
- [ ] Rielaborare i modelli per renderli meno «cozy» (usura, luci fredde, asimmetrie).
- [~] Cabina telefonica interattiva sul viale. Restano ufficio postale, scuola, cimitero e funivia dismessa.

## Unity
- [~] Importare `.obj` e texture (`obj_v3/`): importati in `Assets/Resources/Models/v3` (caricati con Resources.Load) con texture (ObjMaterialFix), da sostituire alle primitive.
- [~] Mappa di gioco = Canolo Nuova vera (`Assets/src/Game/World/Canolo.cs`, dati e layout in `Resources/canolo_nuova.json` da `design/modelli-3d/strumenti/canolo_nuova.py`): niente piazza finta; area compatta con bottega (Alimentari da Anna) sul tratto di Viale Europa all'incrocio con Via Manzoni, casa ocra del protagonista accanto, chiosco-bar di fronte, parco giochi, cedri e pineta fitta dietro il chiosco. Terrain 5 km con collider, barriere invisibili, marciapiedi con collider. Scena ricotta e riaperta con i modelli v5. Verifiche visive in Play su Viale Europa, incrocio e piazzale. Restano quote periferiche, percorribilità a piedi e profilazione su hardware di riferimento.
- [~] Pipeline URP. PostFx gestisce vignetta, grana e stile PS1 opzionale. Atmosphere gestisce la nebbia. Resta lo shader di usura.
- [x] Controllo «uarewhatueat/Verifica mondo» dopo la riapertura di Game.unity. Risolti 966 riferimenti a materiali mancanti. Verificati 5 lampioni e 8 materiali emissivi in Play.
- [x] Viale Europa con caditoie, crepe e foglie, margine incolto di Via Manzoni, 11 collider per auto, panchine e pali. Nebbia continua al minuto e luce notturna dall’alto.
- [~] Misurate le chiamate di disegno in Play a 1920×1080 alle 7 del primo giorno. Sul viale (4, −5.7) da 4.849 a 4.001, in pineta (2.6, −21) da 2.253 a 1.815. Campioni di singoli fotogrammi. Restano i tempi CPU/GPU in build.
- [~] Provata la luce esterna del chiosco alle 20. Aggiunti i volumi di tavoli e sedie. Restano la varietà delle chiome in prima fila e la passeggiata notturna completa.
- [ ] Sostituire i segnaposto dei personaggi con i modelli scelti.

## Canolo Nuova, controllo degli esterni del 23/12/2026

- [x] Arredi per 86 ingressi nei 58 modelli residenziali di nuova/edifici e per le 15 case del viale. Le case periferiche del vecchio set canolo restano da rifinire. Le coordinate locali delle porte vengono da canolo_nuova_edifici.py.
- [x] Bacheca del parco con pianta ricavata dalle strade del layout, cabina SIP e interazione alla fontana. Bacheca e cabina sono aggiunte narrative. Telefono e fontana usano testo, senza nuovi effetti sonori.
- [x] Rimossi gli edifici generici sovrapposti a chiesa e panificio, riallineate le schiere, distanziati i cavalletti, liberata la serra dai pini, separati sedie e tavolini, spostata l’insegna sopra la tenda del forno.
- [x] Eseguire `uv run --python 3.13 --with shapely design/modelli-3d/strumenti/verifica_paese.py` dopo la rigenerazione. Verificate 3.461 impronte senza intersezioni superiori a 0,015 m². Il test copre le impronte principali e gli inviluppi degli arredi agli ingressi. Restano da ispezionare a vista i dettagli interni ai modelli, gli elementi lineari, le chiome e gli sporti.
- [x] Sentiero della Neve fino al sagrato e alla vetrina del forno. Percorso di gioco con due fogli da trascrivere nel quaderno. I due edifici si visitano dall'esterno.
- [ ] Verificare sulle case periferiche le quote delle soglie e il costo dei modelli residenziali a dettaglio pieno.

## Materiali e atmosfera di Canolo, profilo PC

- [x] SurfaceDetail genera in cottura normal map e maschere condivise a 128 px. Il rosso contiene la metallicità, il verde l'occlusione e l'alfa la levigatezza (1 meno la rugosità). Le normali del pacchetto terreno hanno precedenza. Dopo la riapertura di Game.unity sono attivi 521 materiali con le tre mappe e 29 materiali del fogliame.
- [x] Ombre direzionali morbide e SSAO sul profilo PC, bloom HDR di lampioni e finestre, ACES con compensazione notturna. Foliage simula la trasmissione nelle foglie sottili e il bordo Fresnel.
- [x] ValleyMist integra 12 campioni per pixel fino a 48 m, con profondità di scena, ombra del sole e due lampioni vicini. GlobalConfig.mistStrength a zero disattiva lo strato volumetrico. La foschia di base rimane.
- [x] Laghetto con riflesso planare a 512 × 288 entro 90 m dalla superficie visibile, Fresnel e caustiche procedurali sui fondali bassi. Verificata la rimozione della camera di riflessione tornando al viale.
- [ ] Profilare i tempi GPU su PC in build, soprattutto nebbia, ombre e camera secondaria. Verificare a parte il profilo Mobile e rifinire la geometria delle rive.

## HUD della bottega e prova della settimana
- [x] Orologio e giorno corrente senza durata complessiva. Scontrino durante i turni e la pausa pranzo. Quaderno a spirale, TG, dialoghi in scena e contabilità su carta termica.
- [x] Esc apre pausa e comandi. I menu congelano anche movimento e attesa dei clienti. Verificato con un cliente in coda e ripresa alla cassa.
- [x] In negozio il tempo si ferma nei menu. Il registro conserva il totale alla riapertura. Verificati in Play 5 pezzi di pane, 5.600 lire addebitate alla consegna e ordine azzerato.
- [x] Prova accelerata in Unity con salvataggi attivi, TG e serate in casa. Seme 5 solo nel test, finale «Salvi, ma soli» di domenica con 7 indizi. Verificati anche la ripresa al secondo giorno, due sconfitte anticipate e il riavvio a lunedì.

## Risveglio, personaggi e movimento
- [x] Salvataggio automatico al risveglio. Verificata la ripresa del giorno 2 con 66 prodotti, prezzo personalizzato, indizio e ordine in attesa.
- [x] Prima versione delle figure articolate, glifi originali sul viso e nel quaderno. Camera senza oscillazione in casa e mouse senza inerzia.
- [x] Scaffali con ripiani separati. In Play tutti i 66 prodotti iniziali sono raggiungibili dal corridoio con il raggio di presa. Verificate presa e posa del pane.
- [x] Controllati i 132 percorsi orientati tra i punti della bottega rispetto ai quattro ingombri di ShopRoute. Resta da controllare il passaggio simultaneo di più clienti.
- [x] Verificate 3.461 impronte in pianta con verifica_paese.py. Il test esclude dettagli e intersezioni inferiori alla soglia dello script.
- [x] Figure procedurali con palpebre, sguardo, dettagli del volto e falcata rivista. Giulia alza il viso verso il giocatore.
- [ ] Verificare la visuale con mouse fisico.

## Controlli del 24/12/2026
- [x] Ricotta la scena dopo la rimozione delle recinzioni che tagliavano il passaggio. Il generatore riporta 2.448 mesh combinate e 802.244 triangoli dei modelli. Il sentiero viene aggiunto all'avvio.
- [x] In Play, prova automatica con CharacterController in andata e ritorno fino al forno, 3.492 spostamenti di circa 9,5 cm. Corretto il dislivello del sagrato.
- [x] Soglia degli alimentari sgombra dopo lo spostamento del tavolino, della sedia e dei vasi. Provati ingresso e uscita tra la strada e il negozio. Nessuna compenetrazione oltre 1 mm tra i 19 nuovi volumi degli arredi. Ripetuto il controllo di presa di tutti i 66 articoli.
- [x] Vento e richiami in paese, ronzio negli interni, passi e campanello. Verificati in Play i livelli degli ambienti tra interno ed esterno.
- [x] Il menu di pausa indica l'ultimo risveglio salvato con successo. Provati annullamento, ripresa e conferma di uscita. Ripetuta la settimana accelerata fino al finale e verificato il riavvio senza residui di salvataggio.

## Paese, bosco, cassa e luci (25/12/2026)
- [x] Un solo passo dentro e fuori casa: 1,5 m/s, corsa 2,4, niente oscillazione, mouse smorzato. Da confermare con mouse e tastiera.
- [x] Paese infittito fuori dal centro: 502 costruzioni nuove (`case_nuove.py`, chiave `case` di `canolo_nuova.json`), 12 modelli nuovi, strade senza buchi. Le vie nuove si vedono ma non si percorrono: le barriere dell'area giocabile sono quelle di prima.
- [x] Bosco (`Bosco.cs`, `Understory.cs`): quattro specie, felci, sottobosco, LOD. Attorno al paese e' generato: i boschi di OpenStreetMap stanno oltre 400 m a sud.
- [x] Lampioni con cono di luce nella nebbia volumetrica, orizzonte fuso con la foschia.
- [x] Chiosco e interno del bar senza sovrapposizioni (`controlla_bar.py`).
- [x] Cassa con tagli in lire, resto e quadratura, prezzatrice con visore, scadenze. In Play provata una vendita con importo esatto.
- [ ] Provare in Play: resto da dare, resto sbagliato, cliente che se ne va, prezzatrice, chiusura serale, scadenze, vecchi salvataggi.
- [x] Routine dei paesani, chiosco, trattoria, chiesa: viste in Play. Restano messa della domenica, finestre notturne e mattina dopo una presa.
- [ ] Bilanciamento: scadenze e domanda sensibile al prezzo non sono simulate da WeekTests.
- [ ] Prestazioni in build: sul viale, di notte, 14 ms per fotogramma a 1080p nell'editor e circa 5.900 chiamate di disegno.

## Dal GDD di luglio (26/12/2026)
- [x] Quaderno degli acquisti, libretto dei crediti, banco del taglio, consigli al cliente, vetrina, colazione, conta di Caterina, libro dei morti.
- [ ] Provarli con mouse e tastiera e ritarare: `clientiAlTaglio`, `attesaAlTaglio`, `clientiACredito` in `GlobalConfig`.

## Da fare ancora
- [ ] Ripetere la settimana in tempo reale con mouse e tastiera e verificare in gioco gli altri percorsi narrativi.
- [x] Prova di magazzino (playtest-2): la porta era chiusa dalla scrivania (20 cm dietro il varco), scrivania spostata, varco 1,1 m, cardine a ovest, zona di scarico tra i bancali con registro ordini sulla scrivania. Presa e posa provate con i metodi veri di PlayerInteraction. Ancora da provare con mouse e tastiera veri.
- [x] Ritarate le spese e i margini: camion con sconto industriale 40% e ricarico naturale 12% (`GlobalConfig`). Sette giorni giocati da un bot: solo naturale = a pareggio (+4,6k lire/giorno dopo i fissi), molto industriale = +100k al giorno ma la figlia viene presa. Nota: il prezzo +20% dal menu P è sempre accettato, aggiungerebbe 20% al naturale senza rischio.
- [x] Cartellini sul ripiano e nel mirino, anteprima URP di posa. Verificate le etichette prima e dopo la presa del pane. Dopo un nuovo export di v4 eseguire `python design/modelli-3d/strumenti/ripiani_unity.py` prima della cottura per lasciare liberi i ripiani giocabili.
- [x] WeekTests confronta gli stessi 400 semi senza vendite, con dolci a scaffale e serate in casa. Padre e figlia arrivano alla fine in 109 casi con la precedente cena casalinga, 305 con pasta e frutta, 82 alternando le cene e 6 con i soli confezionati. Le simulazioni isolano la cena e non stimano il successo dei giocatori.

## Build Windows del 24/12/2026
- [x] Windows x64, scena Game, build locale riuscita con 0 errori e 0 avvisi. Tolta l'inclusione forzata di URP Lit da GraphicsSettings. I materiali della scena conservano le varianti utilizzate. Il passaggio ForwardLit dei frammenti è sceso da 589.824 a 64 varianti nel log di compilazione.
- [x] Due avvii dell'eseguibile fino al primo lunedì. Il primo in modalità batch ha registrato un messaggio di Unity sulla durata di un'allocazione temporanea. Al secondo avvio con grafica D3D11 a 1280×720 il messaggio non si è ripetuto. I processi di prova sono stati fermati dopo l'avvio.
- [ ] Ripetere una partita in build con controlli fisici, registrare i tempi dei frame e confrontare luci e materiali con Play. Prima di pubblicare, impostare nome del prodotto e autore e prevedere la migrazione dei salvataggi dalla cartella di prova.

## Dati e licenze
- Mappa: © OpenStreetMap contributors (ODbL). Quote: EU-DEM 25 m. Vedi `design/modelli-3d/dati/LEGGIMI.md`.
- I kit Kenney in `Assets/Prefab` sono CC0. Da verificare le licenze di `suburban` e `ResortTown` prima della distribuzione.
