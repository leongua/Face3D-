
# Face3D

Un piccolo **motore di giochi wireframe** per **ZWCAD** e **AutoCAD**. Ogni fotogramma è una lista di linee colorate, che il CAD disegna nel disegno come linee temporanee (transient): non entrano nel disegno e spariscono alla chiusura.

Sul motore girano un volto 3D animato e sette giochi.

## Come è fatto

- **Motore** (`Motore/`, `Face3DMotore/`): la logica di scena e dei giochi. Non conosce il CAD: produce a ogni fotogramma una lista di `Tratto` (due punti e un colore) e la passa a chi implementa `IDisegnatore`.
- **Disegnatore** (`ZWCAD/` o `AutoCAD/`): implementa `IDisegnatore` con le linee temporanee del CAD e registra i comandi. È l'unico strato che dipende dall'API del CAD.
- **Finestre** (`Finestre/`): i pannelli Windows Forms di controllo, anch'essi senza riferimenti al CAD.

Per portare il motore su un altro CAD basta scrivere un nuovo `IDisegnatore` e i comandi.

## Contenuto

| Comando | Cosa fa |
|---|---|
| `FACE3D` | il volto 3D wireframe, con pannello di controllo |
| `-FACE3D` | come sopra, senza finestre: scrive le linee vere sul layer `FACE3D` |
| `SPACEINVADERS` | Space Invaders |
| `DOOM` | raycasting in prima persona |
| `CENTIPEDE` | Centipede |
| `GALAGA`, `GALAGA8` | Galaga e la versione HD |
| `ARKANOID` | racchetta, palla, 10 livelli e capsule bonus |
| `DONKEYKONG` | platform a schermata fissa in quattro fasi |

## Cartelle

- `Face3D-senza-licenza/`: per ZWCAD (net472, 64 bit).
- `Face3D-senza-licenza-autocad/`: per AutoCAD (.NET 10).

Dettagli in `Face3D/LEGGIMI.md`.

## Compilare

Serve il CAD installato (o le sue DLL di riferimento).

    # ZWCAD
    dotnet build Face3D-senza-licenza/Face3D/Face3D.vbproj -c Release
    # un'altra cartella di ZWCAD:
    dotnet build ... -p:ZwcadDir="D:\ZWCAD 2026"

    # AutoCAD
    dotnet build Face3D-senza-licenza-autocad/Face3D/Face3D.vbproj -c Release
    # un'altra cartella di AutoCAD:
    dotnet build ... -p:AcadDir="C:\Program Files\Autodesk\AutoCAD 2026"

La DLL esce in `bin\Release\Face3D.dll`. Si carica nel CAD con `NETLOAD`.
