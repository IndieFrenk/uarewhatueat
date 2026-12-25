# Direzione sonora

Basi: `01_teoria.md`, `riferimenti.md`, `analisi_gioco.md`, `TRAMA.md`. Ogni scelta ha il suo motivo.

## L'idea: il vero respira, il confezionato ronza

Il gioco dice che sei quello che mangi. L'audio lo dice prima delle parole, con due famiglie di suoni che non si mescolano mai.

| | IL VERO (Anna, il paese, la chiesa, la cucina) | IL CONFEZIONATO (camion, merendine, neon, setta) |
|---|---|---|
| Materiali | legno, ferro, pietra, lana, brace, pane | plastica, cellophane, latta sottile, neon, trasformatori |
| Tempo | respira, mai a griglia (scarto 5-20 ms) | esatto, metronomico |
| Intonazione | naturale, sul bordone di Re | temperata, in La bemolle: il tritono di Re |
| Timbri | chitarra battente, organetto, zampogna, lira, tamburello | tastiera economica, campanellini, ronzio di rete a 50/100 Hz |
| Spazio | stanze vere, riverbero corto e scuro | asciutto, vicino, senza stanza |

**Motivo:** il giocatore impara a sentire la differenza senza che nessuno la spieghi, ed è un indizio in più per salvarsi. I campanellini natalizi, cliché da pubblicità, qui stanno solo dalla parte sbagliata.

## L'orrore è una sottrazione

Niente violini stridenti, battiti di cuore, sussurri, urla o colpi improvvisi. Man mano che la gente viene presa, **il paese perde suoni**: meno cani, meno stoviglie dietro le finestre, meno voci, meno risposte in chiesa. Alla vigilia restano neve, vento e una campana. **Motivo:** un'assenza la noti da solo, e fa più paura di un effetto; costa anche meno voci.

Regola dura: mai un suono addosso a Giulia mentre le succede qualcosa. Nella passeggiata finale il mondo si spegne (vento, poi passi, poi niente) e resta solo il fondo.

## Musica

- **Centro:** Re. Il tema di Anna esiste già (valzer in Re, 8 battute): resta l'unico leitmotiv e non si riscrive.
- **Tempo comune:** 84 BPM in 3/4 (una battuta 2,143 s). Tutti gli strati durano 24 battute, 51,43 s: si accendono e spengono senza mai perdere il passo.
- **Strati:** *base* (chitarra battente e bordone), *ritmo* (tamburello e organetto: bottega aperta e affollata), *tensione* (lira ad arco e ronzio a 50 Hz che batte col bordone: sere, sparizioni, marchio che sbiadisce).
- **Modi:** misolidio di giorno, dorico la sera, frigio quando la tensione è alta. Cambia la terza o la seconda, il Re non si muove mai.
- **Bottega:** la musica è rada. 51 s di musica, poi 40-90 s di soli ambienti. **Motivo:** fatica d'ascolto; nei gestionali il difetto più citato è il loop breve e continuo.
- **Novena:** zampogna e ciaramella diegetiche su «Tu scendi dalle stelle»: da noi la novena fa quelle note (Francesco, 25/12/2026). Melodia di pubblico dominio, arrangiamento nostro.
- **Chiesa:** organo sul «Rorate caeli» la domenica; i fedeli cantano «Veni, veni Emmanuel», sempre in meno; «Adeste fideles» a mezzanotte, che si riempie con chi hai salvato.
- **Setta:** motivetto a 120 BPM esatti in La bemolle, allegro, da tastiera. Non è stonato: è fuori posto.
- **Menu:** tema di Anna rallentato, con lunghi vuoti, sopra vento e neve.
- **Macelleria aliena:** nessuna musica. Solo celle frigo, neon e gocce, tutto in La bemolle.

## Spazi (riverbero)

| Luogo | T60 | Carattere |
|---|---|---|
| Strada con la neve | 0,2 s | secco, acuti spenti: la neve assorbe |
| Bottega | 0,35 s | legno e scaffali pieni |
| Casa | 0,4 s | piccola, scura |
| Chiesa | 2,2 s | pietra: più è vuota, più risuona |
| Ex cinema | 0,9 s | moquette, bassi gonfi |
| Macelleria aliena | 1,4 s | piastrelle, brillante |

Il riverbero del luogo sta nel gioco, non nei file: i suoni si salvano asciutti.

## Silenzio

Mai silenzio digitale: c'è sempre un fondo, almeno 20 dB sotto gli effetti. Silenzi scritti: il primo secondo dopo la frase di Don Mario; la cucina quando si guarda il posto di Anna; dopo il bianco nella passeggiata; il nero prima del titolo.

## Mix

Priorità: 1 parole e versi dei personaggi; 2 gesti della mano (prendere, posare, cassa); 3 avvisi del mondo (campanello, campana, altoparlante); 4 passi; 5 musica; 6 ambienti.

- Mix finale -23 LUFS ±2, picco vero sotto -1 dBTP (fonti in `01_teoria.md`).
- Le voci abbassano la musica di 6 dB e gli ambienti di 3 dB (attacco 80 ms, rilascio 600 ms).
- Volumi dei file per famiglia (LUFS sul suono ripetuto): gesti -24, interfaccia -28, passi -30, ambienti -34, musica -26.
- I 2-5 kHz sono dei gesti e dell'interfaccia: gli ambienti lì stanno bassi.
- Al massimo 32 voci reali; i suoni frequenti hanno un limite di 4 istanze.

## Decisioni prese da solo

| Scelta | Motivo |
|---|---|
| Tutto sintetizzato, nessun campione | niente licenze e coerenza con la grafica low-poly dipinta; il limite è il realismo di voci e folla, che restano stilizzate |
| Voci: restano i versi a sillabe esistenti | riconoscibili per personaggio e già legati alla bocca |
| Nessun suono di dolore, sangue o carne | la trama non mostra: l'audio non deve tradirla |
| Le scene che usano `AudioListener.volume` restano com'erano | sono dissolvenze di regia; i volumi del giocatore passano dal mixer |
