# STATO DEI LAVORI

Aggiornato il 25/12/2026. Serve a ripartire senza la conversazione. La storia sta in `TRAMA.md`, i testi in `DIALOGHI.md`, lo storico in `ROADMAP.md`.

## Dove siamo

- **GitHub `master` (`1e88c3ec`)**: versione stabile da 28 giorni. Paese percorribile, chiesa, negozi, setta, discorsi, specchio, braccia, vespina, apecar, quarantena. Provata in Unity.
- **`master` locale**: come sopra, più la trama del Natale. L'integratore può portarci `integrazione` per provarla in Unity.
- **`integrazione`** (worktree `.claude/worktrees/integrazione`): il Natale di dieci giorni, in corso di innesto e prova. NON pubblicare finché i quattro finali non funzionano in Unity.

## Rami da unire, in quest'ordine

| Ramo | Contenuto | Stato |
|---|---|---|
| `worktree-agent-a5548f3bbc477ff40` | Prologo «Anna», nove quadri | affidato all'integratore |
| `worktree-agent-aac5894cfd26425cc` | Giornata di Giulia, chiusura anticipata, ricette giocabili | affidato all'integratore |
| `worktree-agent-a6d6e03d7e694195d` | Modelli di Natale, tavola, macelleria aliena | affidato all'integratore |
| `worktree-agent-a180853392b2724df` | Testi riscritti (anti-slop), `TRAMA.md` ripulita | finito, unire dopo la consegna dell'integratore |
| `worktree-agent-a8a3fc7d5eab8aac2` | Interfaccia: scontrino, televideo, comunicati col timbro | finito, unire dopo |
| `worktree-agent-afa2832bb07d5b86c` | Texture, insegne, usura | in corso: interni accettati, muri esterni da rifare |
| `worktree-agent-ad5d389b663d3e1ac` | Personaggi differenziati (`Aspetto.cs`) | in corso |

Alla fusione di `TRAMA.md` tenere la versione ripulita e aggiungere quanto manca dalle decisioni qui sotto.

## Agenti attivi

- Integratore `ad1713a098be1fc61`: unico a usare Unity. Innesta le scene in `GameFlow.cs`, unisce i primi tre rami, prova prologo e finali.
- Modelli 3D `afa2832bb07d5b86c`, personaggi `ad5d389b663d3e1ac`.

## Prossimi passi

1. Consegna dell'integratore: partita dal prologo ai quattro finali senza errori.
2. **Spostamenti fisici** (agente nuovo, vedi sotto).
3. Unire testi, interfaccia, personaggi, modelli. Poi «Cuoci il mondo nella scena», committare i `.meta` nuovi.
4. Guardare in Unity: prologo, Novena, pranzo, passeggiata, macello, finali, cartellini a 1 m, scontrino del mattino, personaggi nelle sedute.
5. Pubblicare su `master`.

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
- Varco nel muretto di Via Volta, testo della lapide della chiesa.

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
