# Fonti e licenze audio

| Cosa | Fonte | Licenza |
|---|---|---|
| `Assets/Resources/Audio/**` (effetti, ambienti, interfaccia) | sintetizzati da `design/audio/effetti.py` | originali del gioco |
| `Assets/Resources/Audio/musica/**` | composti e suonati da `design/audio/musica.py` | originali del gioco |
| `musica/novena` | «Tu scendi dalle stelle», Alfonso Maria de' Liguori (1696-1787); melodia letta da [Wikipedia](https://it.wikipedia.org/wiki/Tu_scendi_dalle_stelle) | melodia di pubblico dominio; seconda voce, bordoni ed esecuzione originali |
| `musica/organo_domenica` | «Rorate caeli», gregoriano; trascrizione [GregoBase 4406](https://gregobase.net/chant/4406), CC0 | melodia di pubblico dominio, arrangiamento originale |
| `musica/canto_*` | «Veni, veni Emmanuel», gregoriano; trascrizione [GregoBase 7426](https://gregobase.net/chant/7426), CC0 | melodia di pubblico dominio, arrangiamento originale |
| `musica/mezzanotte_*` | «Adeste fideles», J. F. Wade (1711-1786); [Mutopia](https://www.mutopiaproject.org/ftp/WadeJF/adeste_fideles/adeste_fideles.ly), Public Domain | melodia e armonia di pubblico dominio, arrangiamento originale |
| Letture di Don Mario | Bibbia Diodati (1649) e Vulgata, pubblico dominio, con grafia ammodernata | il testo CEI è protetto e non è usato |
| Voci dei personaggi (versi a sillabe) | sintetizzate nel gioco (`Voce`) | originali del gioco |
| `Assets/Resources/CanoloAudio/*.wav` (vento, stanza, passi, campanello di prima) | già presenti nel progetto: **origine non documentata nei file esaminati** | da chiarire; servono solo come riserva se mancano i suoni nuovi |

Strumenti: Python, NumPy, SciPy (BSD), ffmpeg con libvorbis (solo per codificare e misurare).
Regola: un canto è libero 70 anni dopo la morte dell'autore (L. 633/1941, art. 25); una registrazione ha diritti suoi, quindi qui è tutto risuonato per sintesi. I canti liturgici italiani moderni sono protetti: non usarli.
