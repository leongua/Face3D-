# Face3D

Porting del LISP `FACE3D.lsp` (volto wireframe 3D) in un plugin per **AutoCAD**.

Il volto non e' piu' un disegno a schermo del LISP su una griglia di pixel: viene **disegnato nel disegno** come
**linee temporanee** (transient), che ruotano, pulsano e si colorano per profondita'. Le linee non entrano nel
disegno e non si salvano; spariscono chiudendo l'animazione (o il disegno). Con **Congela** il fotogramma corrente
viene scritto come linee **vere** sul layer `FACE3D`.

## Comandi

- `FACE3D` - chiede il punto d'inserimento (Invio = 0,0,0), inquadra il volto (vista Front) e apre il pannello.
- `-FACE3D` - come `FACE3D` con il solo Congela, senza pannello: vedi [Comandi senza finestra](#comandi-senza-finestra).
- `SPACEINVADERS` - inquadra la vista Top e apre il gioco Space Invaders, disegnato sul piano XY con lo stesso
  motore (linee temporanee) sulla stessa `Scena`/`Disegno`.
- `DOOM` - inquadra la vista Front e apre un "Doom" in wireframe (raycasting in prima persona), sempre con lo
  stesso motore di linee temporanee.
- `CENTIPEDE` - inquadra la vista Top e apre il gioco Centipede (millepiedi a catena, funghi e ragno), disegnato
  sul piano XY, sempre con lo stesso motore di linee temporanee.
- `GALAGA` - inquadra la vista Top e apre Galaga (formazioni, picchiate e capi), disegnato sul piano XY, sempre
  con lo stesso motore di linee temporanee.
- `GALAGA8` - versione HD di Galaga con formazione classica, navicella a colori, nemici compatti, sfondo stellare
  animato ed effetti particellari.
- `ARKANOID` - racchetta e palla con 10 livelli di mattoni, vite extra e capsule bonus, disegnati sul piano XY in vista Top.
- `DONKEYKONG` - platform arcade a schermata fissa con quattro fasi: barili, nastri con vasche, ascensori e rivetti (vista Front).

## Pannello

- **Rotazione**: ◀/▶ (giro), ▲/▼ (su/giu'), ↺/↻ (inclina la testa).
- **Vista**: cursore Zoom (scala del modello).
- **Animazione**: cursore Velocita', caselle *Auto-rotazione*, *Colori per profondita'*, *Alone e particelle*.
- **Pausa / Reset / Congela / Chiudi**.

Tasti: `A`/`D` e `←`/`→` ruotano a sinistra/destra, `W`/`S` e `↑`/`↓` su/giu', `Q`/`E` inclinano, `+`/`-` zoom,
`SPAZIO` azzera, `P` pausa, `ESC` chiude.

## Comandi senza finestra

@CMD -FACE3D

Scrive il volto nel disegno come linee vere sul layer `FACE3D`. Fa lo stesso del pulsante **Congela** di [`FACE3D`](#cmd-face3d), senza pannello.

1. `Punto d'inserimento del volto <0,0,0>:` un punto, anche `x,y`; Invio accetta 0,0,0.
2. `Rotazione sinistra/destra in gradi, positivo a destra <0>:` un numero, anche negativo.
3. `Rotazione su/giu' in gradi, positivo in giu' <0>:` un numero, anche negativo.
4. `Inclinazione della testa in gradi, positivo in senso orario <0>:` un numero, anche negativo.
5. `Zoom, da 60 a 500 <200>:` un intero, il campo del cursore Zoom. Fuori campo: messaggio e comando chiuso, disegno invariato.
6. `Colori per profondita' [Si/No] <Si>:` con `No` le linee sono tutte grigie.
7. `Alone e particelle [Si/No] <Si>:` con `No` solo il volto, senza anello, raggi e crocette.

Esc a qualsiasi domanda: "annullato" e il disegno resta com'era. Alla fine una riga con il numero di linee e i valori usati.

Differenze dal pannello:

- Non si chiedono Velocita' e Auto-rotazione: contano solo per l'animazione, qui c'e' un fotogramma solo.
- L'alone e' sempre quello dell'inizio dell'animazione, cosi' lo stesso comando da' sempre le stesse linee. Nel pannello dipende dal momento in cui si preme Congela.
- La vista non si sposta: `FACE3D` inquadra il volto perche' si veda l'animazione, qui resta quella del disegno.

I giochi (`SPACEINVADERS`, `DOOM`, `CENTIPEDE`, `GALAGA`, `GALAGA8`, `ARKANOID`, `DONKEYKONG`) non hanno il comando senza finestra.

## Gioco Space Invaders

Sotto il comando `SPACEINVADERS` c'e' un piccolo gioco che riusa lo stesso motore: `Motore\Invasori.vb` calcola uno
stato puro, `Fotogramma()` restituisce i `Tratto` e `AutoCAD\Disegno.vb` li disegna come transient.

- Formazione originale 5x11 (55 invasori) con sprite a pixel autentici (squid, crab, octopus) a due fotogrammi.
  Punteggi originali: 30 (squid), 20 (crab), 10 (octopus). Il passo accelera man mano che gli invasori diminuiscono.
- Ondate infinite: ogni ondata parte una riga piu' in basso fino alla settima, poi resta alla posizione piu' bassa;
  i 4 bunker vengono ricostruiti a ogni ondata. Se un invasore raggiunge il cannone la partita finisce subito.
- Un solo colpo del giocatore per volta: il secondo non parte finche' il primo non e' sparito. Fino a 3 pallini
  nemici contemporanei, con velocita' e cadenza di fuoco che crescono con ondata e punteggio.
- Quando la navicella viene colpita esplode (raggiera con anello che si espande e cambia colore), con una breve
  pausa del gioco durante l'esplosione.
- 4 bunker distruttibili a blocchi: ogni colpo ne polverizza un pezzo (3x3 blocchi) e i bunker si consumano a vista.
- UFO: appare al 23esimo colpo e poi ogni 25 colpi (se restano almeno 8 invasori), alterna la direzione e vale
  50, 100, 150 o 300 punti secondo la sequenza dei colpi.
- 3 vite e una sola vita extra a 1.500 punti.
- Tasti: ``/`` o `A`/`D` muovono, `SPAZIO` spara, `P` pausa, `R` nuova partita, `ESC` chiude.
- Pannello con pulsanti di movimento (premuti tenuti) e pulsanti *Pausa* / *Nuova* / *Chiudi*.

## Gioco DOOM

Sotto il comando `DOOM` c'e' un porting in miniatura stile Doom, sempre sullo stesso motore: `Motore\Doom.vb` calcola
lo stato e il fotogramma (raycasting + billboard), `AutoCAD\Disegno.vb` disegna i `Tratto` come transient sul piano
XZ (vista Front).

- Raycasting in prima persona: ogni colonna dello schermo e' un raggio che trova il muro piu' vicino e ne disegna
  l'altezza; i muri sono sfumati per distanza, scuriti sui lati, colorati per tipo (normali, porte, porte blu/rossa/
  gialla, interruttore di uscita) e arricchiti da pannelli e giunzioni.
- 3 mappe ampliate a 80x60 celle: E1M1 HANGAR, E1M2 CENTRALE NUCLEARE, E1M3 RAFFINERIA TOSSICA. Le stanze
  sono più ampie e le pattuglie aggiuntive vengono collocate lontano dagli oggetti e dai gruppi già presenti.
  Si passa al livello successivo
  trovando e attivando l'interruttore di uscita `X` con `F` (non serve eliminare tutti i nemici).
- Porte apribili con `F`; le porte colorate richiedono la chiave corrispondente (blu, rossa, gialla). Le chiavi sono
  oggetti da raccogliere; il pannello mostra quali hai.
- Nukage verde che danneggia chi ci cammina sopra; stanze segrete con oggetti bonus e contatore `SEGRETI`.
- 7 armi: pugno, pistola, doppietta, mitragliatrice, lanciarazzi, fucile al plasma e BFG 9000, ognuna con la sua
  munizione (proiettili, cartucce, razzi, cellule), tempo di ricarica e modello in primo piano con vampa e rinculo
  dedicati. I lanciarazzi e il BFG fanno danno ad area; la doppietta spara una rosata di 7 pallini; la pistola e'
  precisa e la mitragliatrice e' rapida a raffica.
- Nemici: zombi, fucilieri, imp, demoni, cacodemoni volanti, baroni e anime perse, con vita, velocita', attacchi
  (colpi istantanei, palle di fuoco/plasma) e caduta di munizioni/armi alla morte. Sono disegnati pieni e ombreggiati,
  con ombra a terra e lampo bianco quando vengono colpiti.
- Campo visivo e linea di vista: ogni nemico guarda in una direzione; vede il giocatore solo dentro il cono frontale
  (circa 145 gradi) e senza muri in mezzo. Gli spari e i danni lo allertano, lo fanno voltare verso il rumore e lo
  portano a investigare l'ultima posizione nota, ma non gli permettono di vedere attraverso i muri. Al massimo tre
  nemici si muovono e attaccano contemporaneamente. Il pavimento usa fughe prospettiche allineate alla mappa e
  nascoste correttamente dietro ai muri.
- Vita (max 100, 200 con la sfera d'anima), armatura verde/blu con assorbimento parziale, zaino per raddoppiare
  i limiti delle munizioni; pickup di vita, armatura, munizioni, armi e chiavi.
- HUD con vita, armatura, munizioni, livello, nemici, arma, chiavi, segreti e faccia che cambia con la salute;
  banner del livello, messaggi e bordo rosso quando si viene colpiti.
- Tasti: `W`/`↑` avanti, `S`/`↓` indietro, `A`/`←` e `D`/`→` per girare, `Q`/`E` strafe, `SHIFT` corre, `F` usa porte e
  interruttori, `1`-`7` armi, `SPAZIO` spara, `P` pausa, `R` nuova partita, `ESC` chiude.
- Mouse: con `M` (o il pulsante *Mouse*) il puntatore viene catturato; spostarlo in orizzontale gira, in verticale
  avanza/indietreggia, il click sinistro spara. `M`, `Pausa`, `ESC` o perdere il fuoco rilasciano il puntatore.
- Pannello con pulsanti di movimento (premuti tenuti), *Usa*, *FUOCO*, pulsanti armi `1`-`7` e *Pausa* / *Nuova* /
  *Chiudi*.

## Gioco CENTIPEDE

Sotto il comando `CENTIPEDE` c'e' un altro gioco sullo stesso motore: `Motore\Centipede.vb` calcola lo stato puro,
`Fotogramma()` restituisce i `Tratto` e `AutoCAD\Disegno.vb` li disegna come transient.

- Struttura arcade: 12 segmenti e ciclo di 12 ondate. L'ondata N ha N teste indipendenti: l'ondata 1 e' una catena
  unica, l'ondata 12 e' composta da 12 teste separate. Ogni testa avanza a scatti, ai bordi scende di una riga e
  inverte la marcia; il corpo segue il percorso della propria testa, fermandosi nella zona bassa.
- Colpire un segmento centrale spezza davvero la catena: la parte posteriore diventa una nuova catena con la propria
  testa. Al posto del segmento nasce un fungo; i funghi colpiti richiedono 4 colpi (1 punto ciascuno) e restano sul
  campo tra un'ondata e l'altra. Morendo il campo viene ripristinato allo stato di inizio ondata e l'ondata riparte.
- Funghi velenosi (viola): la testa che li tocca scende verso il basso. Lo scorpione attraversa la parte alta e
  trasforma in velenosi i funghi che tocca.
- Pulce: scende lasciando funghi e vale 200 punti. Ragno: vale 300, 600 o 900 punti in base alla distanza dal
  giocatore. Scorpione: 1000 punti.
- Collisione a sagome: millepiedi, ragno e pulce uccidono solo se toccano davvero la navicella. Dopo un colpo ci sono
  1,4 secondi di invulnerabilita' con scudo lampeggiante, per evitare morti a catena.
- Grafica: griglia tenue, doppio bordo, funghi colorati con gambo (piu' scuri se danneggiati), millepiedi con zampe e
  teste espressive, navicella con cabina e fiamme del motore.
- 3 vite, vita extra a 12.000 punti. Il passo del millepiedi accelera con le ondate.
- Tasti: ``/`` o `A`/`D` muovono, `SPAZIO` spara, `P` pausa, `R` nuova partita, `ESC` chiude.
- Pannello con pulsanti di movimento (premuti tenuti) e pulsanti *Pausa* / *Nuova* / *Chiudi*.

## Gioco GALAGA

Sotto il comando `GALAGA` c'e' un porting in miniatura di Galaga, sempre sullo stesso motore: `Motore\Galaga.vb`
calcola lo stato puro, `Fotogramma()` restituisce i `Tratto` e `AutoCAD\Disegno.vb` li disegna come transient.

- Formazione originale da 40 nemici: 4 capi (boss), 16 farfalle e 20 api, disposti su 5 file. I 40 nemici entrano
  in 5 gruppi da 8 con uno dei 13 tracciati d'ingresso, poi si sistemano in formazione ondeggiando.
- Struttura a 255 stage: dopo lo stage 255 si riparte da 1. Lo stage 3 e ogni quarto stage successivo (3, 7, 11...)
  sono Challenging Stage: i nemici attraversano il campo in formazioni acrobatiche senza picchiare; se vengono
  distrutti tutti si ottengono 10.000 punti.
- Punteggi: ape 50 (100 in picchiata), farfalla 80 (160), capo 150 (400). Il capo richiede due colpi: il primo lo
  danneggia (colore piu' caldo), il secondo lo distrugge.
- Ogni tanto i nemici si staccano dalla formazione e picchiano verso il cannone sparando, poi rientrano dall'alto
  e tornano al loro posto. La formazione non spara colpi verticali: si spara solo durante l'ingresso e la picchiata.
- Cannone in basso con due colpi per volta, 3 vite, esplosioni e vita extra a 20.000, 70.000 e ogni 70.000 punti.
- Tasti: ``/`` o `A`/`D` muovono, `SPAZIO` spara, `P` pausa, `R` nuova partita, `ESC` chiude.
- Pannello con pulsanti di movimento (premuti tenuti) e pulsanti *Pausa* / *Nuova* / *Chiudi*.

## Gioco GALAGA8 HD

Sotto il comando `GALAGA8` c'e' la versione HD migliorata di Galaga: `Motore\Galaga8.vb` calcola lo stato puro,
`Fotogramma()` restituisce i `Tratto` con rendering più dettagliato e `AutoCAD\Disegno.vb` li disegna come transient.

- Sprite arcade compatti: quattro capi, sedici goei e venti zako in formazione; la navicella del giocatore usa
  una sagoma più leggibile con scafo, cabina e motori a colori distinti.
- Sfondo stellare animato: 100 stelle che brillano ciclicamente, con colori vari (bianco, giallo, azzurro) e nucleo
  bianco per le stelle più luminose.
- Effetti particellari: i pallini del giocatore hanno un effetto glow a tre strati (bianco con sfumatura), i pallini
  nemici hanno un halo rosso e forma a zigzag.
- Esplosioni elaborate: 12 raggi espansivi, anello rotante, 8 particelle secondarie casuali, sfumatura di colore
  (bianco → arancio → rosso) durante l'espansione.
- Meccanica arcade: formazione da 40 nemici, 255 stage, Challenging Stage ogni 4 ondate, punteggi
  originali, picchiate, capi a due colpi, due colpi per volta.
- Ingressi con traiettorie più varie e arrivi più rapidi; le picchiate sono limitate a tre nemici contemporanei
  e i colpi nemici seguono la posizione del giocatore quando vengono sparati. Dopo un colpo la navicella esplode,
  poi rientra con uno scudo temporaneo.
- Tasti: ``/`` o `A`/`D` muovono, `SPAZIO` spara, `P` pausa, `R` nuova partita, `ESC` chiude.
- Pannello con pulsanti di movimento (premuti tenuti) e pulsanti *Pausa* / *Nuova* / *Chiudi*.

## Gioco ARKANOID

Il comando `ARKANOID` apre il classico rompi-mattoni nel disegno CAD, in vista Top. Il motore è in
`Motore\Arkanoid.vb`; il pannello controlla il gioco e `AutoCAD\Disegno.vb` aggiorna i tratti temporanei.

- Racchetta mobile, palla con rimbalzi su pareti e mattoni, riflessione angolare in base al punto d'impatto.
- Dieci livelli con disposizioni diverse e mattoni più resistenti nelle file superiori; la velocità aumenta con i livelli e i rimbalzi.
- Tre vite, una vita extra ogni 10.000 punti e capsule che allargano la racchetta, rallentano la palla o aggiungono una vita.
- Tasti: `A`/`D` o frecce muovono la racchetta, `SPAZIO` lancia la palla, `P` pausa, `R` nuova partita, `ESC` chiude.
- Il pannello include controlli premuti-tenuti, *Lancia*, *Pausa*, *Nuova partita* e *Chiudi*.

## Gioco DONKEY KONG

Il comando `DONKEYKONG` apre un platform arcade a schermata fissa, disegnato sul piano XZ in vista Front.
Le quattro fasi hanno meccaniche distinte: barili e Pauline a 25 m, nastri che spingono e vasche a 50 m, ascensori utilizzabili e fiamme a 75 m, otto rivetti da raccogliere a 100 m.
`Motore\DonkeyKong.vb` gestisce salto, scale, nastri, ascensori, pericoli e obiettivi; il pannello offre i controlli e AutoCAD mostra il wireframe.

- Quattro piattaforme inclinate collegate da scale; si cammina, si sale e si scende, oppure si salta per evitare i barili.
- I barili rotolano e scendono al livello sottostante. Il martello temporaneo li distrugge; saltarli assegna punti.
- Raggiungi Pauline in cima per completare lo stage; cinque stage, tre vite e punteggio.
- Tasti: `A`/`D` o frecce camminano, `W`/`↑` sale, `S`/`↓` scende, `SPAZIO` salta, `P` pausa, `R` nuova partita, `ESC` chiude.

## Migliorie al volto rispetto al LISP

- Cranio liscio a griglia (latitudine/longitudine) invece di linee sparse; mascella e mento rastremati.
- Volto **simmetrico per costruzione**: le curve si definiscono sulla meta' destra e si specchiano.
- Curve morbide (Catmull-Rom) per occhi, sopracciglia, naso, bocca e mandibola.
- Occhi a mandorla con iride e palpebra, naso con ali e narici, bocca con labbra e linea, orecchie con conchiglia.
- Colori **veri (RGB)** con sfumatura continua per profondita' (blu dietro -> ciano -> rosa davanti), invece di
  quattro colori a scatti.

## Struttura

- `Motore\Vettore.vb`  - matematica 3D (rotazioni di Eulero come nel LISP).
- `Motore\Volto.vb`    - il modello del volto (vertice e lati).
- `Motore\Invasori.vb` - logica di Space Invaders e fotogramma wireframe.
- `Motore\Centipede.vb` - logica di Centipede (catena, funghi, ragno) e fotogramma wireframe.
- `Motore\Galaga.vb`    - logica di Galaga (formazione, picchiate, capi) e fotogramma wireframe.
- `Motore\Galaga8.vb`   - logica di Galaga8 HD (formazione classica, sprite compatti, sfondo stellare, particelle) e fotogramma wireframe.
- `Motore\Arkanoid.vb`  - logica di Arkanoid, collisioni, livelli, capsule bonus e fotogramma wireframe.
- `Motore\Doom.vb`     - logica di DOOM (raycasting + billboard) e fotogramma wireframe.
- `Motore\Scena.vb`    - stato dell'animazione, fotogramma colorato, alone.
- `AutoCAD\Disegno.vb`   - disegna/aggiorna le linee temporanee (e le congela).
- `AutoCAD\Comandi.vb`   - i nomi dei comandi; `AutoCAD\ComandiArkanoid.vb` e `AutoCAD\ComandiDonkeyKong.vb` avviano i rispettivi giochi.
- Gli altri comandi (`FACE3D`, `SPACEINVADERS`, `DOOM`, `CENTIPEDE`, `GALAGA`, `GALAGA8`) sono registrati nei relativi file.
- `AutoCAD\ComandiSenzaFinestra.vb` - il comando `-FACE3D`.
- `Finestre\Stile.vb`, `Finestre\FormFace3d.vb`, `Finestre\FormInvasori.vb`, `Finestre\FormDoom.vb`,
  `Finestre\FormCentipede.vb`, `Finestre\FormGalaga.vb`, `Finestre\FormGalaga8.vb` - i pannelli.

## Compilazione

```
dotnet build -c Release            -> bin\Release\Face3D.dll  (caricare con NETLOAD)
dotnet build -c Release -p:AcadDir="D:\AutoCAD 2026"
```
