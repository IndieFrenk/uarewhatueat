# Analisi del gioco per l'audio

I percorsi `file:riga` sono relativi ad `Assets/src`.

## Genere, epoca, tono
Gestionale di bottega in prima persona (Unity 6, URP) con un tocco di horror. Paese di montagna calabrese (Canolo), anni 90, dieci giorni: dal 16 al 25 dicembre. L'inquietudine cresce dentro la routine: niente stacchi da survival.

## Ritmo della giornata
Un'ora di gioco dura circa un minuto (`GlobalConfig.timeScale = 60`, modulato da `TimeManager.Rate`).

| Momento | Fase (`GameState.Phase`) | Suono |
|---|---|---|
| 7:00 risveglio, appello, TV | `Morning` | casa quasi muta, TG |
| apertura fino alle 12:30 | `ShopMorning` | campanello, mani, cassa |
| pausa | `Lunch` | esterno |
| 15:30 fino alle 20:00 | `ShopAfternoon` | come il mattino, luce che cala |
| campana, Novena, bar, ex cinema, casa | `Evening`, `Bar` | la sera è il luogo dove si va |
| conti | `Night` | silenzio, chitarra |
| finale | `Ending` | scene |

## Luoghi e acustica
Il luogo si legge con `GameFlow.LuogoDi(posizione)` (`Game/GameFlow.cs:74`): le stanze sono isole oltre x = 3000. Bottega e magazzino stanno invece nel mondo (`x` 0-6, `z` 0-11,5, `Game/VillageSound.cs:102`).

| Luogo | Riverbero consigliato (RT60) | Note |
|---|---|---|
| Strada | quasi nullo, neve assorbente | echi solo nei vicoli |
| Bottega 6×11,5×3 m | 0,5 s | piastrelle, scaffali che diffondono |
| Casa | 0,4 s | legno, stoffe |
| Bar | 0,6 s | |
| Chiesa | 2,5-3 s | pietra |
| Ex cinema | 1,3 s | sala grande, tende |
| Macello | 1,8 s, brillante | piastrelle e acciaio |

## Stati a cui la musica può reagire
| Stato | Cosa leggere |
|---|---|
| Fase e giorno | `GameState.Current.Phase`, `.Day`; eventi `PhaseChanged`, `VillagerTaken`, `DayEnding` (`Core/GameState.cs:47-52`) |
| Negozio aperto | `GlobalConfig.Instance.isShopOpen` |
| Affollamento | `NPCManager.Queue.Count`, `.Active.Count` (`NPCManager.cs:12-13`); il riferimento all'istanza va esposto |
| Quarantena | `Quarantena.Livello(giorno)` (0-4) e `Quarantena.Attiva(giorno)` (`Core/Mese.cs:32-36`) |
| Ora e campana | `GlobalConfig.Instance.currentHour/currentMinute`, `GameFlow.Campana` |
| Scene | `Regia.InScena`, `NovenaScena.InCorso`, `PranzoScena.InCorso`, `CucinaInsieme.InCorso` |
| Giocatore | `Cose.Seduto`, `Mezzo.Guidato`, `UIKit.MenuOpen`, `Door.Occupata`, `PerMano.Tenuta` |

Prologo: `Prologo` non ha una proprietà pubblica «attivo»; la musica va agganciata dentro `Prologo.Suona` (`Game/Prologo.cs:262`).

## La messa
È a giocatore libero (`Game/Natale/NovenaScena.cs:96-135`). La frase importante esce quando ci si siede da più di 2 secondi o a metà funzione (`Giornata.OraDellaFrase`). La musica deve abbassarsi sotto `ScenaViva.Di` (righe 108-134) senza fermare il giocatore.

## Silenzi
- Dopo una presa (`Game/Atmosphere.cs:198`): resta solo il ronzio, poi niente.
- Passeggiata finale, la neve che copre tutto (`Game/Natale/PasseggiataScena.cs:128-142`).
- Macello, dopo il colpo (`Game/Natale/FinaleScena.cs:133-135`) e prima del titolo.
- Ultimo quadro del prologo, `TerzoPiatto`: la musica si ferma (`Game/Prologo.cs:717`).
- Specchio; frase della predica; pranzo di Natale se il piatto è rifiutato.
- Cane lontano: presente i primi giorni, poi sparisce.

## Audio già presente

| Dove | Cosa | Decisione | Motivo |
|---|---|---|---|
| `Game/VillageSound.cs` + `Resources/CanoloAudio` | vento, stanza, 2 passi, campanello, campana sintetizzata | **sostituire** file e campana, **tenere** la logica (passo ogni 0,84 m, miscela dentro/fuori) | un solo materiale e 2 varianti, niente neve; nessuna provenienza dei file annotata |
| `Game/Atmosphere.cs:205` | `cfg.humClip` | **sostituire** | il campo è vuoto in configurazione; è il suono più importante dell'horror |
| `Game/Natale/Musica.cs` | zampogna e coro, botti | **sostituire** | sinusoidi in ciclo di 16 s; il botto è riusato per due cose diverse |
| `Game/PrologoMusica.cs` | tema di Anna, 6 variazioni | **migliorare** | la melodia originale è il leitmotiv; timbri e spazio sono da rifare in file |
| `Game/Mezzi.cs:140-169` | motore, urto, clacson | **sostituire** con file, tenere il pilotaggio di pitch e volume | onde grezze |
| `Game/Fumetto.cs:183` + `Core/Voce.cs` | versi delle nuvolette | **tenere** | legati a ogni paesano e al ritmo del testo; vanno solo instradati su Voci |
| `Game/ChiesaScena.cs:190` `Brano()` | ballabile del giradischi e richiamo | **sostituire** | 8 s di sinusoidi, sempre uguale |
| `Game/Blocchi.cs:129` `Voce()` | comunicato da megafono | **migliorare** | l'idea senza parole funziona; servono formanti, ding iniziale, eco di strada |
| `Game/Prologo.cs:105` `tin` | rintocco | **sostituire** | un file con varianti (`mani/posa_vetro` o piatto) |

## Rischi
1. **Nessuna sorgente esistente usa i gruppi del mixer** (`Suono.Gruppo` è usato solo dall'interfaccia): i cursori non avrebbero effetto su musica, passi, voci e mezzi. Vanno instradate tutte. `Resources/Audio` e il mixer al momento non esistono in questo ramo.
2. **`AudioListener.volume`** è scritto dalle scene (`FinaleScena.cs:20-114`, `PasseggiataScena.cs:70-214`, azzerato in `Regia.cs:225`): abbassa anche l'interfaccia. Non usarlo per le opzioni; se un suono deve sopravvivere al nero serve `ignoreListenerVolume`.
3. **`Time.timeScale = 0`** a ogni menu e dialogo (`UI/UIKit.cs:143`): dissolvenze con `unscaledDeltaTime`; effetti di mondo in pausa, musica e interfaccia no. TG, conti e registro sono menu: il loro audio deve suonare lo stesso.
4. **Scene ricaricate** (`Game/GameFlow.cs:64`, `Game/Natale/Prove.cs:8`): gli oggetti `DontDestroyOnLoad` non devono raddoppiare e la musica va fermata a mano.
5. **Molte sorgenti insieme**: clienti e paesani che camminano e parlano, altoparlanti, fedeli che rispondono in coro. Limite consigliato: 3 passi altrui, 1 coro unico invece di una voce a testa, 1 altoparlante (il codice ne suona già solo uno).
6. **`VillageSound` usa volumi fissi** (vento .58, stanza .68): vanno ritarati dopo la sostituzione dei file.
7. **Spostamenti dentro/fuori istantanei** (`Door.Place`): ambienti e riverbero devono incrociarsi durante la dissolvenza da 0,35 s.
8. **Urto dei prodotti lanciati**: `ShopItem` non ha `OnCollisionEnter`, va aggiunto per `mani/impatto`.
9. **Superfici**: non esiste un sistema di materiali del terreno; serve un raggio verso il basso con nome o posizione del collider. Nella bottega non c'è neve.
