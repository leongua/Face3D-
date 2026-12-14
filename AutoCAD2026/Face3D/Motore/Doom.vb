' Doom.vb: un "Doom" in wireframe, costruito SOPRA lo stesso motore di Face3D.
' E' un raycasting in prima persona (stile Doom/Wolfenstein) reso con le sole linee: ogni colonna dello schermo e' un
' raggio che trova il muro piu' vicino e ne disegna l'altezza; nemici, palle di fuoco e oggetti sono billboard
' (figure di linee) disegnate con l'ordinamento per profondita' e l'occlusione dei muri.
' Lo "schermo" e' il piano XZ del disegno (vista Front): X a destra, Z in alto, Y = 0.
' Livello Motore: nessun riferimento a AutoCAD, le linee le disegna chi implementa IDisegnatore.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic

Namespace Face3D

    ''' <summary>Lo stato di una partita a DOOM.</summary>
    Public Enum StatoDoom
        InCorso
        Perso
        Vinto
    End Enum

    ''' <summary>Raycasting in prima persona in wireframe: stato del gioco e calcolo del fotogramma.</summary>
    Public NotInheritable Class Doom

        ' --- schermo (piano XZ del disegno) ---
        Public Const SW As Double = 1600.0
        Public Const SH As Double = 900.0
        Private Const NC As Integer = 400
        Private Const PianoFov As Double = 0.66
        Private Const ConoVisione As Double = 0.30
        Private Const RaggioUdito As Double = 18.0
        Private Const MemoriaAllarme As Double = 8.0
        Private Const MaxNemiciAttivi As Integer = 3
        Private Const ScalaMappa As Integer = 2

        ' --- mappe ---
        ' '#' muro, '.' pavimento, 'n' nukage (danneggia), 's' segreto
        ' 'P' partenza, 'D' porta, 'K' porta blu, 'R' porta rossa, 'Y' porta gialla, 'X' interruttore di uscita
        ' Nemici: 'Z' zombi, 'G' fuciliere, 'I' imp, 'M' demone, 'C' cacodemone, 'B' barone, 'L' anima persa
        ' Vita: '+' bonus, 'h' stimpack, 'H' medikit, 'O' sfera d'anima
        ' Armatura: 'a' bonus, 'A' verde, 'U' blu
        ' Munizioni: 'b' caricatore, 'c' scatola proiettili, 'q' cartucce, 'Q' scatola cartucce,
        '             'r' razzo, 't' scatola razzi, 'e' cellula, 'E' pacco cellule, 'x' zaino
        ' Armi: '3' doppietta, '4' mitragliatrice, '5' lanciarazzi, '6' fucile al plasma, '7' BFG 9000
        ' Chiavi: 'k' blu, 'v' rossa, 'w' gialla
        Private Shared ReadOnly Mappe As String()() = New String()() {
            New String() {
                "########################################",
                "##.A...#################################",
                "##.+.s.##############.................##",
                "####D################.................##",
                "##...............3.##..HI.............##",
                "##.................##.................##",
                "##...nnnnnnnnnnn...##.........G.......##",
                "##...nnnnnnnnnnn...##.................##",
                "##...nnnnnnZnnnn......................##",
                "##...nnnnnnnnnnnZ..##.................##",
                "##.q...............##.................##",
                "##.................##.............I...##",
                "######D##############...c.............##",
                "#####...#############.................##",
                "#####...########################D#######",
                "#####...####################.........###",
                "#####...####################..b......###",
                "#####.Z.####################..Z......X##",
                "#####...####################.........###",
                "#####...####################.........###",
                "#####...####################.........###",
                "######D#################################",
                "##.........#############################",
                "##.........#############################",
                "##.b.......#############################",
                "##.......h.#############################",
                "##..P......#############################",
                "##.........#############################",
                "########################################",
                "########################################"
            },
            New String() {
                "########################################",
                "#################################.s4..##",
                "##...........######################D####",
                "##...........########..................#",
                "##........Z..########....3....Z...c....#",
                "##...........########...I..A...........#",
                "##.P......Z....q.b........nnnnnnnnn....#",
                "##...........########.....nnnnnnnnn....#",
                "#####D###############.M...nnnnnnnnn..Z.#",
                "####...##############.....nnnnnnnnn....#",
                "####...##############.....nnnInnn+n....#",
                "####...##############.....nnnnnnnnn....#",
                "####...##############....Z.....G....q..#",
                "####...##############..................#",
                "####...#######################...#######",
                "#####D########################...#######",
                "##..........##################...#######",
                "##.....h....##################...#######",
                "##.......G..###################K########",
                "##..k.......##############............##",
                "##.......b..##############............##",
                "##..........##############.H..........##",
                "##########################............X#",
                "##########################.........Q..##",
                "##########################............##",
                "##########################............##",
                "########################################",
                "########################################",
                "########################################",
                "########################################"
            },
            New String() {
                "########################################",
                "########################################",
                "########################################",
                "##.q...............Q.#####.............#",
                "##......I............#####..U..........#",
                "##...nnnnnnnnnnnn....#####..Z..........X",
                "##...nnnnnnnnnnnn....#####........B....#",
                "##...nnnnnnnnnnnn.M.............r......#",
                "##...nnnnnnnnnnnn.......Y..............#",
                "##...nnnnnnnnnnnn..........I...........#",
                "##...nnnnnnnnnInn....#####...........Q.#",
                "##.H.................#####.............#",
                "##.................c.#####....C........#",
                "#####D############...#####.............#",
                "####...###########bG.#####.......M.....#",
                "####...###########...#####.............#",
                "####...############D######.b........I..#",
                "####...########.H.......##.............#",
                "####...########.........##..M........H.#",
                "####...########.........##.............#",
                "####...########....w....##.............#",
                "#####D#########.......Q.#########D######",
                "##.A.......###################........##",
                "##......b..###################...s....##",
                "##.........###################..5.r...##",
                "##......Z..###################.....H..##",
                "##..P...h..###################...t....##",
                "##.........#############################",
                "########################################",
                "########################################"
            }
        }

        Private Shared ReadOnly NomiMappe As String() = New String() {
            "E1M1: HANGAR",
            "E1M2: CENTRALE NUCLEARE",
            "E1M3: RAFFINERIA TOSSICA"
        }

        ' --- armi (indice della proprieta' Arma) ---
        Private Const ARMA_PUGNO As Integer = 0
        Private Const ARMA_PISTOLA As Integer = 1
        Private Const ARMA_DOPPIETTA As Integer = 2
        Private Const ARMA_MITRAGLIATRICE As Integer = 3
        Private Const ARMA_LANCIARAZZI As Integer = 4
        Private Const ARMA_PLASMA As Integer = 5
        Private Const ARMA_BFG As Integer = 6

        Private Enum TipoNemico
            Zombie = 0
            Fuciliere = 1
            Imp = 2
            Demone = 3
            Cacodemone = 4
            Barone = 5
            AnimaPersa = 6
        End Enum

        Private Enum TipoOggetto
            VitaBonus = 0
            Stimpack = 1
            Medikit = 2
            Anima = 3
            ArmaturaBonus = 4
            ArmaturaVerde = 5
            ArmaturaBlu = 6
            Clip = 7
            ScatolaProiettili = 8
            Cartucce = 9
            ScatolaCartucce = 10
            Razzo = 11
            ScatolaRazzi = 12
            Cellula = 13
            PaccoCellule = 14
            Zaino = 15
            Fucile = 16
            Mitragliatrice = 17
            Lanciarazzi = 18
            FucilePlasma = 19
            Bfg = 20
            ChiaveBlu = 21
            ChiaveRossa = 22
            ChiaveGialla = 23
        End Enum

        Private Structure Nemico
            Public X As Double
            Public Y As Double
            Public Vivo As Boolean
            Public Vita As Double
            Public Tipo As TipoNemico
            Public Fuoco As Double
            Public Lampi As Double
            Public Morte As Double
            Public Angolo As Double
            Public AllarmeTempo As Double
            Public UltimoX As Double
            Public UltimoY As Double
        End Structure


        Private Structure Palla
            Public X As Double
            Public Y As Double
            Public Z As Double
            Public Vx As Double
            Public Vy As Double
            Public Vz As Double
            Public Danno As Double
            Public Tipo As Integer      ' 0 fuoco, 1 plasma verde, 2 plasma blu, 3 razzo, 4 plasma, 5 BFG
        End Structure

        Private Structure Oggetto
            Public X As Double
            Public Y As Double
            Public Tipo As TipoOggetto
            Public Preso As Boolean
        End Structure

        Private Structure Botto
            Public X As Double
            Public Y As Double
            Public Tempo As Double
            Public Raggio As Double
        End Structure

        Private Structure Particella
            Public X As Double
            Public Y As Double
            Public Z As Double
            Public Vx As Double
            Public Vy As Double
            Public Vz As Double
            Public Tempo As Double
            Public Tipo As Integer      ' 0 scintilla, 1 sparkle, 2 fumo
            Public Colore As Integer
        End Structure

        Private Structure CellaLiquida
            Public X As Double
            Public Y As Double
        End Structure

        Private Structure Billboard
            Public X As Double
            Public Y As Double
            Public Prof As Double
            Public Tipo As Integer      ' 0 nemico, 1 palla, 2 colpo, 3 oggetto, 4 esplosione
            Public Indice As Integer
            Public Quota As Double
        End Structure

        Private ReadOnly _nemici As New List(Of Nemico)
        Private ReadOnly _palle As New List(Of Palla)
        Private ReadOnly _colpi As New List(Of Palla)
        Private ReadOnly _oggetti As New List(Of Oggetto)
        Private ReadOnly _esplosioni As New List(Of Botto)
        Private ReadOnly _particelle As New List(Of Particella)
        Private ReadOnly _liquidi As New List(Of CellaLiquida)
        Private ReadOnly _porteAperte As New HashSet(Of String)
        Private ReadOnly _segretiPresi As New HashSet(Of String)
        Private ReadOnly _armi(ARMA_BFG) As Boolean
        Private ReadOnly _zbuf(399) As Double
        Private ReadOnly _rnd As New Random()

        Private _mappa As String() = Mappe(0)

        Private _px As Double = 1.5
        Private _py As Double = 1.5
        Private _angolo As Double
        Private _avanti As Double
        Private _strafe As Double
        Private _gira As Double
        Private _correndo As Boolean
        Private _lato As Integer
        Private _muroTipo As Char = "#"c
        Private _flash As Double
        Private _lampo As Double
        Private _lampoColore As Integer
        Private _ricarica As Double
        Private _segno As Double
        Private _vampa As Double
        Private _vampaTipo As Integer
        Private _rinculo As Double
        Private _tempo As Double
        Private _banner As Double
        Private _transizione As Double
        Private _messaggio As String = ""
        Private _messaggioTempo As Double
        Private _tempoNukage As Double
        Private _armaturaBlu As Boolean
        Private _zaino As Boolean

        Public Property Salute As Double = 100.0
        Public Property Armatura As Double
        Public Property Proiettili As Integer = 50
        Public Property Cartucce As Integer
        Public Property Razzi As Integer
        Public Property Cellule As Integer
        Public Property Uccisi As Integer
        Public Property Stato As StatoDoom = StatoDoom.InCorso
        Public Property Livello As Integer = 1
        Public Property Arma As Integer = ARMA_PISTOLA
        Public Property ChiaveBlu As Boolean
        Public Property ChiaveRossa As Boolean
        Public Property ChiaveGialla As Boolean
        Public Property SegretiTrovati As Integer
        Public Property SegretiTotali As Integer

        Public ReadOnly Property Messaggio As String
            Get
                Return _messaggio
            End Get
        End Property

        Public ReadOnly Property TotaleLivelli As Integer
            Get
                Return Mappe.Length
            End Get
        End Property

        Public ReadOnly Property NomeLivello As String
            Get
                Dim n = Livello - 1
                If n >= 0 AndAlso n < NomiMappe.Length Then Return NomiMappe(n)
                Return "LIVELLO " & Livello.ToString()
            End Get
        End Property

        Public Property HaiDoppietta As Boolean
            Get
                Return _armi(ARMA_DOPPIETTA)
            End Get
            Set(value As Boolean)
                _armi(ARMA_DOPPIETTA) = value
                If value AndAlso Arma = ARMA_PISTOLA Then Arma = ARMA_DOPPIETTA
            End Set
        End Property

        ''' <summary>Nome dell'arma in uso.</summary>
        Public ReadOnly Property NomeArma As String
            Get
                Select Case Arma
                    Case ARMA_PUGNO : Return "PUGNO"
                    Case ARMA_PISTOLA : Return "PISTOLA"
                    Case ARMA_DOPPIETTA : Return "DOPPIETTA"
                    Case ARMA_MITRAGLIATRICE : Return "MITRAGLIATRICE"
                    Case ARMA_LANCIARAZZI : Return "LANCIARAZZI"
                    Case ARMA_PLASMA : Return "FUCILE AL PLASMA"
                    Case Else : Return "BFG 9000"
                End Select
            End Get
        End Property

        ''' <summary>Munizioni disponibili per l'arma in uso.</summary>
        Public ReadOnly Property Munizioni As Integer
            Get
                Return MunizioniArma(Arma)
            End Get
        End Property

        Public Sub New()
            NuovaPartita()
        End Sub

        ''' <summary>Numero di nemici ancora vivi.</summary>
        Public ReadOnly Property NemiciVivi As Integer
            Get
                Dim n = 0
                For Each e In _nemici
                    If e.Vivo Then n += 1
                Next
                Return n
            End Get
        End Property

        ' =====================================================================
        ' input
        ' =====================================================================

        Public Sub Avanti()
            _avanti = 1.0
        End Sub

        Public Sub Indietro()
            _avanti = -1.0
        End Sub

        Public Sub FermaAvanti()
            _avanti = 0.0
        End Sub

        Public Sub StrafeSx()
            _strafe = -1.0
        End Sub

        Public Sub StrafeDx()
            _strafe = 1.0
        End Sub

        Public Sub FermaStrafe()
            _strafe = 0.0
        End Sub

        Public Sub GiraSx()
            _gira = -1.0
        End Sub

        Public Sub GiraDx()
            _gira = 1.0
        End Sub

        Public Sub FermaRotazione()
            _gira = 0.0
        End Sub

        Public Sub IniziaCorsa()
            _correndo = True
        End Sub

        Public Sub FermaCorsa()
            _correndo = False
        End Sub

        Public Sub FermaComandi()
            _avanti = 0.0
            _strafe = 0.0
            _gira = 0.0
            _correndo = False
        End Sub

        ''' <summary>Gira di un angolo (radianti) e si sposta avanti (passo positivo) o indietro, con controllo dei muri.</summary>
        Public Sub MuoviSguardo(dAngolo As Double, passo As Double)
            If Stato <> StatoDoom.InCorso Then Return

            _angolo += dAngolo
            NormalizzaAngolo()

            If passo = 0.0 Then Return
            Dim dx = Math.Cos(_angolo), dy = Math.Sin(_angolo)
            Dim verso = If(passo > 0.0, 1.0, -1.0)
            Dim resta = Math.Abs(passo)
            Const pezzo As Double = 0.22
            While resta > 0.0
                Dim q = If(resta > pezzo, pezzo, resta)
                resta -= q
                Dim nx = _px + dx * q * verso
                Dim ny = _py + dy * q * verso
                If Libero(nx, _py, RaggioGioc) Then _px = nx
                If Libero(_px, ny, RaggioGioc) Then _py = ny
            End While
        End Sub

        ''' <summary>Spara con l'arma in uso.</summary>
        Public Sub Spara()
            If Stato <> StatoDoom.InCorso OrElse _transizione > 0.0 Then Return
            If _ricarica > 0.0 Then Return

            Select Case Arma
                Case ARMA_PUGNO
                    _ricarica = 0.42
                    _rinculo = 0.55
                    _vampa = 0.0
                    _vampaTipo = 0
                    AttaccaCorpoACorpo()
                Case ARMA_PISTOLA
                    If Not Consuma(ARMA_PISTOLA, 1) Then Return
                    ColpoIstantaneo(10.0, 0.018)
                    _ricarica = 0.34
                    _rinculo = 0.85
                    _vampa = 0.06
                    _vampaTipo = 1
                Case ARMA_DOPPIETTA
                    If Not Consuma(ARMA_DOPPIETTA, 1) Then Return
                    For i = 1 To 7
                        ColpoIstantaneo(9.0, 0.20)
                    Next
                    _ricarica = 0.95
                    _rinculo = 1.65
                    _vampa = 0.12
                    _vampaTipo = 2
                Case ARMA_MITRAGLIATRICE
                    If Not Consuma(ARMA_MITRAGLIATRICE, 1) Then Return
                    ColpoIstantaneo(10.0, 0.055)
                    _ricarica = 0.105
                    _rinculo = 0.48
                    _vampa = 0.045
                    _vampaTipo = 3
                Case ARMA_LANCIARAZZI
                    If Not Consuma(ARMA_LANCIARAZZI, 1) Then Return
                    LanciaProiettile(3, 11.0, 90.0)
                    _ricarica = 1.0
                    _rinculo = 1.75
                    _vampa = 0.10
                    _vampaTipo = 4
                Case ARMA_PLASMA
                    If Not Consuma(ARMA_PLASMA, 1) Then Return
                    LanciaProiettile(4, 20.0, 22.0)
                    _ricarica = 0.10
                    _rinculo = 0.50
                    _vampa = 0.055
                    _vampaTipo = 5
                Case ARMA_BFG
                    If Not Consuma(ARMA_BFG, 40) Then Return
                    LanciaProiettile(5, 18.0, 500.0)
                    _ricarica = 1.4
                    _rinculo = 2.10
                    _vampa = 0.18
                    _vampaTipo = 6
            End Select
            AllertaNemici(If(Arma = ARMA_PUGNO, 5.0, RaggioUdito))
        End Sub

        Private Function Consuma(arma As Integer, quanto As Integer) As Boolean
            If MunizioniArma(arma) < quanto Then
                MostraMessaggio("SENZA MUNIZIONI")
                _ricarica = 0.35
                Return False
            End If
            Dim a = Clamp(arma, ARMA_PISTOLA, ARMA_BFG)
            Select Case a
                Case ARMA_PISTOLA, ARMA_MITRAGLIATRICE
                    Proiettili -= quanto
                Case ARMA_DOPPIETTA
                    Cartucce -= quanto
                Case ARMA_LANCIARAZZI
                    Razzi -= quanto
                Case ARMA_PLASMA, ARMA_BFG
                    Cellule -= quanto
            End Select
            Return True
        End Function

        Private Function MunizioniArma(a As Integer) As Integer
            Select Case a
                Case ARMA_PUGNO
                    Return 0
                Case ARMA_PISTOLA, ARMA_MITRAGLIATRICE
                    Return Proiettili
                Case ARMA_DOPPIETTA
                    Return Cartucce
                Case ARMA_LANCIARAZZI
                    Return Razzi
                Case ARMA_PLASMA, ARMA_BFG
                    Return Cellule
                Case Else
                    Return 0
            End Select
        End Function

        Private Sub AllertaNemici(raggio As Double)
            For i = 0 To _nemici.Count - 1
                Dim n = _nemici(i)
                If Not n.Vivo Then Continue For
                Dim dx = _px - n.X, dy = _py - n.Y
                Dim d = Math.Sqrt(dx * dx + dy * dy)
                If d > raggio Then Continue For
                n.AllarmeTempo = MemoriaAllarme
                n.UltimoX = _px
                n.UltimoY = _py
                If d > 0.01 Then n.Angolo = Math.Atan2(dy, dx)
                _nemici(i) = n
            Next
        End Sub

        Private Sub AttaccaCorpoACorpo()
            Dim dx = Math.Cos(_angolo), dy = Math.Sin(_angolo)
            Dim migliore = -1
            Dim miglioreD = 1.45
            For i = 0 To _nemici.Count - 1
                Dim n = _nemici(i)
                If Not n.Vivo Then Continue For
                Dim rx = n.X - _px, ry = n.Y - _py
                Dim d = Math.Sqrt(rx * rx + ry * ry)
                If d > miglioreD OrElse d < 0.01 Then Continue For
                Dim ux = rx / d, uy = ry / d
                If ux * dx + uy * dy < 0.72 Then Continue For
                If Not Vista(_px, _py, dx, dy, d - 0.1) Then Continue For
                migliore = i
                miglioreD = d
            Next
            If migliore >= 0 Then
                DannoNemico(migliore, 8.0 + _rnd.NextDouble() * 12.0)
                _segno = 0.12
            End If
        End Sub

        Private Sub ColpoIstantaneo(danno As Double, apertura As Double)
            Dim ang = _angolo + (_rnd.NextDouble() - 0.5) * apertura
            Dim dx = Math.Cos(ang), dy = Math.Sin(ang)
            Dim migliore = -1
            Dim miglioreD = 44.0

            For i = 0 To _nemici.Count - 1
                Dim n = _nemici(i)
                If Not n.Vivo Then Continue For
                Dim rx = n.X - _px, ry = n.Y - _py
                Dim proj = rx * dx + ry * dy
                If proj <= 0.15 OrElse proj >= miglioreD Then Continue For
                Dim perp = Math.Abs(rx * dy - ry * dx)
                If perp > RaggioNemico + 0.10 Then Continue For
                If Not Vista(_px, _py, dx, dy, proj - 0.10) Then Continue For
                migliore = i
                miglioreD = proj
            Next

            If migliore >= 0 Then
                DannoNemico(migliore, danno * (0.75 + _rnd.NextDouble() * 0.5))
                _segno = 0.10
            Else
                Dim d = Math.Min(DistanzaMuro(_px, _py, dx, dy), 44.0)
                If d < 44.0 Then
                    Dim sx = _px + dx * (d - 0.05), sy = _py + dy * (d - 0.05)
                    _esplosioni.Add(New Botto() With {.X = sx, .Y = sy, .Tempo = 0.16, .Raggio = 0.18})
                    ' scintille quando si colpisce il muro
                    For j = 0 To 4
                        Dim angSpark = _rnd.NextDouble() * Math.PI * 2.0
                        Dim vel = 2.0 + _rnd.NextDouble() * 3.0
                        _particelle.Add(New Particella() With {
                            .X = sx, .Y = sy, .Z = 0.0,
                            .Vx = Math.Cos(angSpark) * vel, .Vy = Math.Sin(angSpark) * vel, .Vz = 1.0 + _rnd.NextDouble() * 2.0,
                            .Tempo = 0.25 + _rnd.NextDouble() * 0.15,
                            .Tipo = 0,
                            .Colore = &HFFF080
                        })
                    Next
                End If
            End If
        End Sub

        Private Sub LanciaProiettile(tipo As Integer, velocita As Double, danno As Double)
            Dim dx = Math.Cos(_angolo), dy = Math.Sin(_angolo)
            _colpi.Add(New Palla() With {.X = _px + dx * 0.40, .Y = _py + dy * 0.40, .Z = 0.0,
                                         .Vx = dx * velocita, .Vy = dy * velocita, .Vz = 0.0,
                                         .Danno = danno, .Tipo = tipo})
        End Sub

        ''' <summary>Usa (apre porte, interruttori) la cella davanti al giocatore.</summary>
        Public Sub Usa()
            If Stato <> StatoDoom.InCorso OrElse _transizione > 0.0 Then Return

            Dim dx = Math.Cos(_angolo), dy = Math.Sin(_angolo)
            Dim cx = CInt(Math.Floor(_px + dx * 0.85))
            Dim cy = CInt(Math.Floor(_py + dy * 0.85))
            Dim ch = Cella(cx, cy)
            Dim k = ChiaveCella(cx, cy)
            If _porteAperte.Contains(k) Then Return

            Select Case ch
                Case "D"c
                    ApriPorta(cx, cy, "PORTA APERTA")
                Case "K"c
                    If ChiaveBlu Then ApriPorta(cx, cy, "CHIAVE BLU USATA") Else MostraMessaggio("TI SERVE LA CHIAVE BLU")
                Case "R"c
                    If ChiaveRossa Then ApriPorta(cx, cy, "CHIAVE ROSSA USATA") Else MostraMessaggio("TI SERVE LA CHIAVE ROSSA")
                Case "Y"c
                    If ChiaveGialla Then ApriPorta(cx, cy, "CHIAVE GIALLA USATA") Else MostraMessaggio("TI SERVE LA CHIAVE GIALLA")
                Case "X"c
                    _transizione = 1.5
                    MostraMessaggio("INTERRUTTORE DI USCITA")
            End Select
        End Sub

        Private Sub ApriPorta(x As Integer, y As Integer, testo As String)
            Dim tipo = Cella(x, y)
            For yy = y - 1 To y + 1
                For xx = x - 1 To x + 1
                    If Cella(xx, yy) = tipo Then _porteAperte.Add(ChiaveCella(xx, yy))
                Next
            Next
            MostraMessaggio(testo)
        End Sub

        Public Sub SelezionaArma(n As Integer)
            If n < ARMA_PUGNO OrElse n > ARMA_BFG Then Return
            If n = ARMA_PUGNO OrElse _armi(n) Then Arma = n
        End Sub

        Public Sub SelezionaPistola()
            SelezionaArma(ARMA_PISTOLA)
        End Sub

        Public Sub SelezionaDoppietta()
            SelezionaArma(ARMA_DOPPIETTA)
        End Sub

        Public Sub ProssimaArma()
            For i = 1 To ARMA_BFG
                Dim n = (Arma + i) Mod (ARMA_BFG + 1)
                If n = ARMA_PUGNO OrElse _armi(n) Then
                    Arma = n
                    Return
                End If
            Next
        End Sub

        Public Sub ArmaPrecedente()
            For i = 1 To ARMA_BFG
                Dim n = (Arma - i + (ARMA_BFG + 1) * 2) Mod (ARMA_BFG + 1)
                If n = ARMA_PUGNO OrElse _armi(n) Then
                    Arma = n
                    Return
                End If
            Next
        End Sub

        ''' <summary>Ricomincia da capo: livello 1, pistola, vita e munizioni piene.</summary>
        Public Sub NuovaPartita()
            _avanti = 0.0
            _strafe = 0.0
            _gira = 0.0
            _correndo = False
            _flash = 0.0
            _lampo = 0.0
            _ricarica = 0.0
            _segno = 0.0
            _vampa = 0.0
            _vampaTipo = 0
            _rinculo = 0.0
            _tempo = 0.0
            _transizione = 0.0
            _messaggio = ""
            _messaggioTempo = 0.0
            _tempoNukage = 0.0

            Salute = 100.0
            Armatura = 0.0
            _armaturaBlu = False
            Proiettili = 50
            Cartucce = 0
            Razzi = 0
            Cellule = 0
            _zaino = False
            Uccisi = 0
            Livello = 1
            Arma = ARMA_PISTOLA
            ChiaveBlu = False
            ChiaveRossa = False
            ChiaveGialla = False
            For i = 0 To ARMA_BFG
                _armi(i) = False
            Next
            _armi(ARMA_PISTOLA) = True

            CaricaLivello(1)
        End Sub

        ''' <summary>Carica il livello indicato (1..TotaleLivelli): mappa, nemici, oggetti e stato.</summary>
        Private Sub CaricaLivello(n As Integer)
            If n < 1 Then n = 1
            If n > Mappe.Length Then n = Mappe.Length
            Livello = n
            _mappa = EspandiMappa(Mappe(n - 1))

            _nemici.Clear()
            _palle.Clear()
            _colpi.Clear()
            _oggetti.Clear()
            _esplosioni.Clear()
            _particelle.Clear()
            _liquidi.Clear()
            _porteAperte.Clear()
            _segretiPresi.Clear()
            _angolo = 0.0
            _ricarica = 0.0
            _flash = 0.0
            _lampo = 0.0
            _segno = 0.0
            _vampa = 0.0
            _vampaTipo = 0
            _rinculo = 0.0
            _tempo = 0.0
            _tempoNukage = 0.0
            _transizione = 0.0
            _messaggio = ""
            _messaggioTempo = 0.0
            _banner = 2.8
            SegretiTrovati = 0
            SegretiTotali = 0
            ChiaveBlu = False
            ChiaveRossa = False
            ChiaveGialla = False
            Stato = StatoDoom.InCorso

            Dim partenza = False
            For r = 0 To _mappa.Length - 1
                Dim riga = _mappa(r)
                For c = 0 To riga.Length - 1
                    Dim ch = riga(c)
                    Dim cx = c + 0.5
                    Dim cy = r + 0.5
                    Select Case ch
                        Case "P"c
                            _px = cx
                            _py = cy
                            partenza = True
                        Case "n"c
                            _liquidi.Add(New CellaLiquida() With {.X = cx, .Y = cy})
                        Case "s"c
                            SegretiTotali += 1
                        Case "Z"c, "G"c, "I"c, "M"c, "C"c, "B"c, "L"c
                            Dim t = TipoDaChar(ch)
                            _nemici.Add(New Nemico() With {.X = cx, .Y = cy, .Vivo = True,
                                                           .Vita = VitaNemico(t), .Tipo = t})
                        Case Else
                            Dim ot = OggettoDaChar(ch)
                            If ot >= 0 Then
                                _oggetti.Add(New Oggetto() With {.X = cx, .Y = cy,
                                                                 .Tipo = CType(ot, TipoOggetto), .Preso = False})
                            End If
                    End Select
                Next
            Next

            If Not partenza Then
                _px = 1.5
                _py = 1.5
            End If

            AggiungiNemiciDistribuiti()

            For i = 0 To _nemici.Count - 1
                Dim nem = _nemici(i)
                Dim verso = Math.Atan2(_py - nem.Y, _px - nem.X)
                nem.Angolo = verso + (((i * 37) Mod 11) - 5) * 0.36
                nem.UltimoX = nem.X
                nem.UltimoY = nem.Y
                nem.AllarmeTempo = 0.0
                _nemici(i) = nem
            Next
        End Sub

        ''' <summary>Raddoppia lo spazio tra le stanze senza duplicare oggetti o nemici.</summary>
        Private Shared Function EspandiMappa(originale As String()) As String()
            Dim larghezza = 0
            For Each riga In originale
                larghezza = Math.Max(larghezza, riga.Length)
            Next

            Dim espansa(originale.Length * ScalaMappa - 1) As String
            For y = 0 To originale.Length - 1
                Dim sorgente = originale(y).PadRight(larghezza, "#"c)
                Dim sopra(larghezza * ScalaMappa - 1) As Char
                Dim sotto(larghezza * ScalaMappa - 1) As Char
                For x = 0 To sopra.Length - 1
                    sopra(x) = "."c
                    sotto(x) = "."c
                Next

                For x = 0 To larghezza - 1
                    Dim c = sorgente(x)
                    Dim xx = x * ScalaMappa
                    Select Case c
                        Case "#"c, "n"c, "D"c, "K"c, "R"c, "Y"c, "X"c
                            sopra(xx) = c
                            sopra(xx + 1) = c
                            sotto(xx) = c
                            sotto(xx + 1) = c
                        Case "."c
                            ' Il pavimento libero riempie l'intera cella ampliata.
                        Case Else
                            ' Partenza, segreti, nemici, armi e munizioni restano singoli.
                            sopra(xx) = c
                    End Select
                Next

                espansa(y * ScalaMappa) = New String(sopra)
                espansa(y * ScalaMappa + 1) = New String(sotto)
            Next
            Return espansa
        End Function

        ''' <summary>Aggiunge pattuglie in sale libere, lontane dalla partenza e dai gruppi già presenti.</summary>
        Private Sub AggiungiNemiciDistribuiti()
            Dim tipi As TipoNemico()
            Select Case Livello
                Case 1
                    tipi = {TipoNemico.Zombie, TipoNemico.Fuciliere, TipoNemico.Zombie}
                Case 2
                    tipi = {TipoNemico.Zombie, TipoNemico.Imp, TipoNemico.Fuciliere, TipoNemico.Zombie}
                Case Else
                    tipi = {TipoNemico.Zombie, TipoNemico.Imp, TipoNemico.Zombie}
            End Select

            For Each tipo In tipi
                Dim miglioreX = -1.0
                Dim miglioreY = -1.0
                Dim migliorPunteggio = -1.0
                For y = 1 To _mappa.Length - 2 Step ScalaMappa
                    For x = 1 To _mappa(y).Length - 2 Step ScalaMappa
                        If _mappa(y)(x) <> "."c Then Continue For
                        Dim wx = x + 0.5, wy = y + 0.5
                        If Not Libero(wx, wy, RaggioNemico) Then Continue For

                        Dim distanzaMinima = Math.Sqrt((_px - wx) * (_px - wx) + (_py - wy) * (_py - wy))
                        For Each nemico In _nemici
                            Dim dx = nemico.X - wx, dy = nemico.Y - wy
                            distanzaMinima = Math.Min(distanzaMinima, Math.Sqrt(dx * dx + dy * dy))
                        Next
                        If distanzaMinima < 7.0 Then Continue For

                        Dim vicinoOggetto = False
                        For Each oggetto In _oggetti
                            Dim dx = oggetto.X - wx, dy = oggetto.Y - wy
                            If dx * dx + dy * dy < 16.0 Then
                                vicinoOggetto = True
                                Exit For
                            End If
                        Next
                        If vicinoOggetto Then Continue For
                        For Each liquido In _liquidi
                            Dim dx = liquido.X - wx, dy = liquido.Y - wy
                            If dx * dx + dy * dy < 12.25 Then
                                vicinoOggetto = True
                                Exit For
                            End If
                        Next
                        If vicinoOggetto Then Continue For

                        If distanzaMinima > migliorPunteggio Then
                            migliorPunteggio = distanzaMinima
                            miglioreX = wx
                            miglioreY = wy
                        End If
                    Next
                Next

                If miglioreX >= 0.0 Then
                    _nemici.Add(New Nemico With {
                        .X = miglioreX,
                        .Y = miglioreY,
                        .Vivo = True,
                        .Vita = VitaNemico(tipo),
                        .Tipo = tipo,
                        .UltimoX = _px,
                        .UltimoY = _py
                    })
                End If
            Next
        End Sub

        ''' <summary>Passa al livello successivo, o vince se era l'ultimo.</summary>
        Private Sub AvanzaLivello()
            If Livello < TotaleLivelli Then
                CaricaLivello(Livello + 1)
            Else
                Stato = StatoDoom.Vinto
                MostraMessaggio("EPISODIO COMPLETATO")
            End If
        End Sub

        ' =====================================================================
        ' parametri di gioco
        ' =====================================================================

        Private Const VelMov As Double = 3.0
        Private Const VelGira As Double = 2.2
        Private Const RaggioGioc As Double = 0.28
        Private Const RaggioNemico As Double = 0.30
        Private Const RaggioImpatto As Double = 0.45

        ' =====================================================================
        ' avanzamento
        ' =====================================================================

        ''' <summary>Fa avanzare il gioco di dt secondi.</summary>
        Public Sub Avanza(dt As Double)
            If dt <= 0.0 Then Return
            If dt > 0.10 Then dt = 0.10

            Dim dec = dt
            If _flash > 0.0 Then _flash = Math.Max(_flash - dec, 0.0)
            If _lampo > 0.0 Then _lampo = Math.Max(_lampo - dec, 0.0)
            If _ricarica > 0.0 Then _ricarica = Math.Max(_ricarica - dec, 0.0)
            If _segno > 0.0 Then _segno = Math.Max(_segno - dec, 0.0)
            If _vampa > 0.0 Then _vampa = Math.Max(_vampa - dec, 0.0)
            If _rinculo > 0.0 Then _rinculo = Math.Max(_rinculo - dec * 5.5, 0.0)
            _tempo += dt
            If _banner > 0.0 Then _banner = Math.Max(_banner - dec, 0.0)
            If _messaggioTempo > 0.0 Then
                _messaggioTempo = Math.Max(_messaggioTempo - dec, 0.0)
                If _messaggioTempo = 0.0 Then _messaggio = ""
            End If

            If _transizione > 0.0 Then
                _transizione -= dec
                If _transizione <= 0.0 Then
                    _transizione = 0.0
                    AvanzaLivello()
                End If
                Return
            End If

            If Stato <> StatoDoom.InCorso Then Return

            _angolo += _gira * VelGira * dt
            NormalizzaAngolo()

            Dim dx = Math.Cos(_angolo), dy = Math.Sin(_angolo)
            Dim rx = -dy, ry = dx
            Dim vx = dx * _avanti + rx * _strafe
            Dim vy = dy * _avanti + ry * _strafe
            Dim len = Math.Sqrt(vx * vx + vy * vy)
            If len > 1.0 Then
                vx /= len
                vy /= len
            End If
            Dim passo = VelMov * If(_correndo, 1.65, 1.0) * dt
            Dim nx = _px + vx * passo
            Dim ny = _py + vy * passo
            If Libero(nx, _py, RaggioGioc) Then _px = nx
            If Libero(_px, ny, RaggioGioc) Then _py = ny

            MuoviNemici(dt)
            MuoviPalle(dt)
            MuoviColpi(dt)
            MuoviBotti(dt)
            MuoviParticelle(dt)
            Raccogli()
            ControllaCelle(dt)
        End Sub

        Private Sub ControllaCelle(dt As Double)
            Dim cx = CInt(Math.Floor(_px))
            Dim cy = CInt(Math.Floor(_py))

            If Cella(cx, cy) = "n"c Then
                _tempoNukage += dt
                If _tempoNukage >= 0.7 Then
                    _tempoNukage = 0.0
                    DannoGiocatore(5.0)
                    _lampo = 0.18
                    _lampoColore = &H40E060
                End If
            Else
                _tempoNukage = 0.0
            End If

            If Cella(cx, cy) = "s"c Then
                Dim k = ChiaveCella(cx, cy)
                If Not _segretiPresi.Contains(k) Then
                    _segretiPresi.Add(k)
                    SegretiTrovati += 1
                    MostraMessaggio("SEGRETO TROVATO")
                End If
            End If
        End Sub

        Private Sub MuoviNemici(dt As Double)
            Dim ordine As New List(Of Integer)
            For i = 0 To _nemici.Count - 1
                ordine.Add(i)
            Next
            ordine.Sort(Function(a As Integer, b As Integer)
                            Dim ax = _nemici(a).X - _px, ay = _nemici(a).Y - _py
                            Dim bx = _nemici(b).X - _px, by = _nemici(b).Y - _py
                            Return (ax * ax + ay * ay).CompareTo(bx * bx + by * by)
                        End Function)

            Dim nemiciAttivi = 0
            For Each i In ordine
                Dim n = _nemici(i)
                If n.Lampi > 0.0 Then n.Lampi = Math.Max(n.Lampi - dt, 0.0)
                If n.Fuoco > 0.0 Then n.Fuoco = Math.Max(n.Fuoco - dt, 0.0)
                If n.AllarmeTempo > 0.0 Then n.AllarmeTempo = Math.Max(n.AllarmeTempo - dt, 0.0)

                If Not n.Vivo Then
                    If n.Morte > 0.0 Then n.Morte = Math.Max(n.Morte - dt, 0.0)
                    _nemici(i) = n
                    Continue For
                End If

                Dim ex = _px - n.X, ey = _py - n.Y
                Dim d = Math.Sqrt(ex * ex + ey * ey)
                If d > 0.001 Then
                    Dim ux = ex / d, uy = ey / d
                    If NemicoVede(n, ux, uy, d) Then
                        n.Angolo = Math.Atan2(uy, ux)
                        If nemiciAttivi < MaxNemiciAttivi Then
                            nemiciAttivi += 1
                            n.AllarmeTempo = MemoriaAllarme
                            n.UltimoX = _px
                            n.UltimoY = _py

                            Dim raggioAtt = RaggioAttacco(n.Tipo)
                            If d > DistanzaFermo(n.Tipo) Then
                                Dim vel = VelocitaNemico(n.Tipo)
                                Dim tx = n.X + ux * vel * dt
                                Dim ty = n.Y + uy * vel * dt
                                If Libero(tx, n.Y, RaggioNemico) Then n.X = tx
                                If Libero(n.X, ty, RaggioNemico) Then n.Y = ty
                            End If
                            If d <= raggioAtt AndAlso n.Fuoco <= 0.0 Then
                                AttaccaNemico(n, ux, uy, d)
                                n.Fuoco = TempoAttacco(n.Tipo) * (0.7 + _rnd.NextDouble() * 0.6)
                            End If
                        Else
                            n.AllarmeTempo = 0.0
                        End If
                    ElseIf n.AllarmeTempo > 0.0 Then
                        If nemiciAttivi < MaxNemiciAttivi Then
                            nemiciAttivi += 1
                            Dim ax = n.UltimoX - n.X, ay = n.UltimoY - n.Y
                            Dim ad = Math.Sqrt(ax * ax + ay * ay)
                            If ad > 0.65 Then
                                Dim vx = ax / ad, vy = ay / ad
                                n.Angolo = Math.Atan2(vy, vx)
                                Dim vel = VelocitaNemico(n.Tipo) * 0.75
                                Dim tx = n.X + vx * vel * dt
                                Dim ty = n.Y + vy * vel * dt
                                If Libero(tx, n.Y, RaggioNemico) Then n.X = tx
                                If Libero(n.X, ty, RaggioNemico) Then n.Y = ty
                            Else
                                n.Angolo += dt * 1.05
                            End If
                        Else
                            n.AllarmeTempo = 0.0
                        End If
                    End If
                End If
                _nemici(i) = n
            Next
        End Sub

        Private Sub AttaccaNemico(n As Nemico, ux As Double, uy As Double, d As Double)
            Select Case n.Tipo
                Case TipoNemico.Zombie
                    If _rnd.NextDouble() < 0.55 Then DannoGiocatore(3.0 + _rnd.NextDouble() * 9.0)
                Case TipoNemico.Fuciliere
                    For i = 1 To 3
                        If _rnd.NextDouble() < 0.55 Then DannoGiocatore(3.0 + _rnd.NextDouble() * 6.0)
                    Next
                Case TipoNemico.Imp
                    AggiungiPallaNemica(n, ux, uy, 8.0, 8.0 + _rnd.NextDouble() * 16.0, 0)
                Case TipoNemico.Cacodemone
                    AggiungiPallaNemica(n, ux, uy, 7.5, 10.0 + _rnd.NextDouble() * 20.0, 2)
                Case TipoNemico.Barone
                    AggiungiPallaNemica(n, ux, uy, 8.5, 14.0 + _rnd.NextDouble() * 20.0, 1)
                    If _rnd.NextDouble() < 0.6 Then
                        AggiungiPallaNemica(n, ux, uy, 8.5, 14.0 + _rnd.NextDouble() * 20.0, 1)
                    End If
                Case TipoNemico.Demone
                    If d < 1.5 Then DannoGiocatore(10.0 + _rnd.NextDouble() * 20.0)
                Case TipoNemico.AnimaPersa
                    If d < 1.5 Then DannoGiocatore(8.0 + _rnd.NextDouble() * 12.0)
            End Select
        End Sub

        Private Sub AggiungiPallaNemica(n As Nemico, ux As Double, uy As Double, vel As Double, danno As Double, tipo As Integer)
            Dim off = (_rnd.NextDouble() - 0.5) * 0.10
            Dim ca = Math.Cos(off), sa = Math.Sin(off)
            Dim vx = ux * ca - uy * sa
            Dim vy = ux * sa + uy * ca
            _palle.Add(New Palla() With {.X = n.X + ux * 0.45, .Y = n.Y + uy * 0.45, .Z = 0.0,
                                         .Vx = vx * vel, .Vy = vy * vel, .Vz = 0.0,
                                         .Danno = danno, .Tipo = tipo})
        End Sub

        Private Sub MuoviPalle(dt As Double)
            Dim k = 0
            While k < _palle.Count
                Dim p = _palle(k)
                p.X += p.Vx * dt
                p.Y += p.Vy * dt
                If Muro(CInt(Math.Floor(p.X)), CInt(Math.Floor(p.Y))) Then
                    _palle.RemoveAt(k)
                    Continue While
                End If
                Dim dx = p.X - _px, dy = p.Y - _py
                If dx * dx + dy * dy < 0.42 * 0.42 Then
                    DannoGiocatore(p.Danno)
                    _palle.RemoveAt(k)
                    Continue While
                End If
                _palle(k) = p
                k += 1
            End While
        End Sub

        Private Sub MuoviColpi(dt As Double)
            Dim k = 0
            While k < _colpi.Count
                Dim p = _colpi(k)
                Dim xPrecedente = p.X, yPrecedente = p.Y
                p.X += p.Vx * dt
                p.Y += p.Vy * dt
                p.Z += p.Vz * dt

                If Muro(CInt(Math.Floor(p.X)), CInt(Math.Floor(p.Y))) Then
                    If p.Tipo = 3 OrElse p.Tipo = 5 Then
                        Esplodi(xPrecedente, yPrecedente,
                                If(p.Tipo = 3, 90.0, 300.0), If(p.Tipo = 3, 1.6, 2.4))
                    End If
                    _colpi.RemoveAt(k)
                    Continue While
                End If

                Dim colpito = False
                For i = 0 To _nemici.Count - 1
                    Dim n = _nemici(i)
                    If Not n.Vivo Then Continue For
                    Dim ex = p.X - n.X, ey = p.Y - n.Y
                    If ex * ex + ey * ey < RaggioImpatto * RaggioImpatto Then
                        If p.Tipo = 3 OrElse p.Tipo = 5 Then
                            Esplodi(p.X, p.Y, If(p.Tipo = 3, 90.0, 300.0), If(p.Tipo = 3, 1.6, 2.4))
                        Else
                            DannoNemico(i, p.Danno * (0.85 + _rnd.NextDouble() * 0.3))
                        End If
                        colpito = True
                        Exit For
                    End If
                Next
                If colpito Then
                    _colpi.RemoveAt(k)
                    Continue While
                End If
                _colpi(k) = p
                k += 1
            End While
        End Sub

        Private Sub MuoviBotti(dt As Double)
            Dim k = 0
            While k < _esplosioni.Count
                Dim b = _esplosioni(k)
                b.Tempo -= dt
                If b.Tempo <= 0.0 Then
                    _esplosioni.RemoveAt(k)
                Else
                    _esplosioni(k) = b
                    k += 1
                End If
            End While
        End Sub

        Private Sub MuoviParticelle(dt As Double)
            Dim k = 0
            While k < _particelle.Count
                Dim p = _particelle(k)
                p.X += p.Vx * dt
                p.Y += p.Vy * dt
                p.Z += p.Vz * dt
                p.Vz -= 9.8 * dt  ' gravità
                p.Tempo -= dt
                If p.Tempo <= 0.0 OrElse p.Z < 0.0 Then
                    _particelle.RemoveAt(k)
                Else
                    _particelle(k) = p
                    k += 1
                End If
            End While
        End Sub

        Private Sub Esplodi(x As Double, y As Double, danno As Double, raggio As Double)
            _esplosioni.Add(New Botto() With {.X = x, .Y = y, .Tempo = 0.34, .Raggio = raggio})

            For i = 0 To _nemici.Count - 1
                Dim n = _nemici(i)
                If Not n.Vivo Then Continue For
                Dim dx = n.X - x, dy = n.Y - y
                Dim d = Math.Sqrt(dx * dx + dy * dy)
                If d < raggio AndAlso Vista(x, y, dx, dy, d - 0.05) Then
                    DannoNemico(i, danno * (1.0 - d / raggio) * (0.6 + _rnd.NextDouble() * 0.8))
                End If
            Next

            Dim px = _px - x, py = _py - y
            Dim dp = Math.Sqrt(px * px + py * py)
            If dp < 1.1 AndAlso Vista(x, y, px, py, dp - 0.05) Then
                DannoGiocatore(18.0 * (1.0 - dp / 1.1))
            End If
        End Sub

        Private Sub DannoNemico(indice As Integer, danno As Double)
            If indice < 0 OrElse indice >= _nemici.Count Then Return
            Dim n = _nemici(indice)
            If Not n.Vivo Then Return

            n.Vita -= danno
            n.Lampi = 0.12
            n.AllarmeTempo = MemoriaAllarme
            n.UltimoX = _px
            n.UltimoY = _py
            Dim ax = _px - n.X, ay = _py - n.Y
            If Math.Abs(ax) + Math.Abs(ay) > 0.01 Then n.Angolo = Math.Atan2(ay, ax)
            If n.Vita <= 0.0 Then
                n.Vita = 0.0
                n.Vivo = False
                n.Morte = 0.55
                Uccisi += 1
                _esplosioni.Add(New Botto() With {.X = n.X, .Y = n.Y, .Tempo = 0.18, .Raggio = 0.22})
                Select Case n.Tipo
                    Case TipoNemico.Zombie
                        _oggetti.Add(New Oggetto() With {.X = n.X, .Y = n.Y, .Tipo = TipoOggetto.Clip, .Preso = False})
                    Case TipoNemico.Fuciliere
                        Dim drop = If(_armi(ARMA_DOPPIETTA), TipoOggetto.Cartucce, TipoOggetto.Fucile)
                        _oggetti.Add(New Oggetto() With {.X = n.X, .Y = n.Y, .Tipo = drop, .Preso = False})
                End Select
            End If
            _nemici(indice) = n
        End Sub

        Private Sub DannoGiocatore(danno As Double)
            If danno <= 0.0 Then Return
            If Armatura > 0.0 Then
                Dim assorbe = danno * If(_armaturaBlu, 0.5, 0.3333)
                If assorbe > Armatura Then assorbe = Armatura
                Armatura -= assorbe
                danno -= assorbe
            End If
            Salute -= danno
            _flash = 0.30
            If Salute <= 0.0 Then
                Salute = 0.0
                If Stato = StatoDoom.InCorso Then
                    Stato = StatoDoom.Perso
                    MostraMessaggio("SEI MORTO")
                End If
            End If
        End Sub

        Private Sub Raccogli()
            For i = 0 To _oggetti.Count - 1
                Dim o = _oggetti(i)
                If o.Preso Then Continue For
                Dim dx = o.X - _px, dy = o.Y - _py
                If dx * dx + dy * dy < 0.55 * 0.55 Then
                    If RaccogliOggetto(o) Then
                        o.Preso = True
                        _oggetti(i) = o
                        _lampo = 0.20
                        _lampoColore = &HE8C040
                        ' sparkle quando si raccoglie
                        For j = 0 To 6
                            Dim angSpark = _rnd.NextDouble() * Math.PI * 2.0
                            Dim vel = 1.5 + _rnd.NextDouble() * 2.0
                            _particelle.Add(New Particella() With {
                                .X = o.X, .Y = o.Y, .Z = 0.0,
                                .Vx = Math.Cos(angSpark) * vel, .Vy = Math.Sin(angSpark) * vel, .Vz = 2.0 + _rnd.NextDouble() * 3.0,
                                .Tempo = 0.35 + _rnd.NextDouble() * 0.20,
                                .Tipo = 1,
                                .Colore = &HFFFFFF
                            })
                        Next
                    End If
                End If
            Next
        End Sub

        Private Function RaccogliOggetto(ByRef o As Oggetto) As Boolean
            Select Case o.Tipo
                Case TipoOggetto.VitaBonus
                    If Salute >= 100.0 Then Return False
                    Salute = Math.Min(Salute + 1.0, 100.0)
                    Return True
                Case TipoOggetto.Stimpack
                    If Salute >= 100.0 Then Return False
                    Salute = Math.Min(Salute + 10.0, 100.0)
                    Return True
                Case TipoOggetto.Medikit
                    If Salute >= 100.0 Then Return False
                    Salute = Math.Min(Salute + 25.0, 100.0)
                    Return True
                Case TipoOggetto.Anima
                    If Salute >= 200.0 Then Return False
                    Salute = Math.Min(Salute + 100.0, 200.0)
                    MostraMessaggio("SFERA D'ANIMA")
                    Return True
                Case TipoOggetto.ArmaturaBonus
                    If Armatura >= 200.0 Then Return False
                    Armatura = Math.Min(Armatura + 1.0, 200.0)
                    Return True
                Case TipoOggetto.ArmaturaVerde
                    If Armatura >= 100.0 Then Return False
                    Armatura = 100.0
                    _armaturaBlu = False
                    MostraMessaggio("ARMATURA VERDE")
                    Return True
                Case TipoOggetto.ArmaturaBlu
                    If Armatura >= 200.0 Then Return False
                    Armatura = 200.0
                    _armaturaBlu = True
                    MostraMessaggio("ARMATURA BLU")
                    Return True
                Case TipoOggetto.Clip
                    Return AggiungiProiettili(10)
                Case TipoOggetto.ScatolaProiettili
                    Return AggiungiProiettili(50)
                Case TipoOggetto.Cartucce
                    Return AggiungiCartucce(4)
                Case TipoOggetto.ScatolaCartucce
                    Return AggiungiCartucce(20)
                Case TipoOggetto.Razzo
                    Return AggiungiRazzi(1)
                Case TipoOggetto.ScatolaRazzi
                    Return AggiungiRazzi(5)
                Case TipoOggetto.Cellula
                    Return AggiungiCellule(20)
                Case TipoOggetto.PaccoCellule
                    Return AggiungiCellule(100)
                Case TipoOggetto.Zaino
                    If _zaino Then
                        Dim a1 = AggiungiProiettili(10)
                        Dim a2 = AggiungiCartucce(4)
                        Dim a3 = AggiungiRazzi(1)
                        Dim a4 = AggiungiCellule(20)
                        Return a1 Or a2 Or a3 Or a4
                    End If
                    _zaino = True
                    AggiungiProiettili(10)
                    AggiungiCartucce(4)
                    AggiungiRazzi(1)
                    AggiungiCellule(20)
                    MostraMessaggio("ZAINO: PIU' MUNIZIONI")
                    Return True
                Case TipoOggetto.Fucile
                    Return RaccogliArma(ARMA_DOPPIETTA, 8, "FUCILE A POMPA")
                Case TipoOggetto.Mitragliatrice
                    Return RaccogliArma(ARMA_MITRAGLIATRICE, 20, "MITRAGLIATRICE")
                Case TipoOggetto.Lanciarazzi
                    Return RaccogliArma(ARMA_LANCIARAZZI, 2, "LANCIARAZZI")
                Case TipoOggetto.FucilePlasma
                    Return RaccogliArma(ARMA_PLASMA, 40, "FUCILE AL PLASMA")
                Case TipoOggetto.Bfg
                    Return RaccogliArma(ARMA_BFG, 40, "BFG 9000")
                Case TipoOggetto.ChiaveBlu
                    ChiaveBlu = True
                    MostraMessaggio("HAI PRESO LA CHIAVE BLU")
                    Return True
                Case TipoOggetto.ChiaveRossa
                    ChiaveRossa = True
                    MostraMessaggio("HAI PRESO LA CHIAVE ROSSA")
                    Return True
                Case TipoOggetto.ChiaveGialla
                    ChiaveGialla = True
                    MostraMessaggio("HAI PRESO LA CHIAVE GIALLA")
                    Return True
            End Select
            Return False
        End Function

        Private Function RaccogliArma(arma As Integer, munizioni As Integer, nome As String) As Boolean
            Dim nuova = Not _armi(arma)
            _armi(arma) = True
            Dim preso = nuova
            Select Case arma
                Case ARMA_DOPPIETTA
                    Dim a = AggiungiCartucce(munizioni)
                    preso = preso Or a
                Case ARMA_MITRAGLIATRICE
                    Dim a = AggiungiProiettili(munizioni)
                    preso = preso Or a
                Case ARMA_LANCIARAZZI
                    Dim a = AggiungiRazzi(munizioni)
                    preso = preso Or a
                Case ARMA_PLASMA, ARMA_BFG
                    Dim a = AggiungiCellule(munizioni)
                    preso = preso Or a
            End Select
            If nuova Then
                Arma = arma
                MostraMessaggio("HAI PRESO: " & nome)
            End If
            Return preso
        End Function

        Private Function CapProiettili() As Integer
            Return If(_zaino, 400, 200)
        End Function

        Private Function CapCartucce() As Integer
            Return If(_zaino, 100, 50)
        End Function

        Private Function CapRazzi() As Integer
            Return If(_zaino, 100, 50)
        End Function

        Private Function CapCellule() As Integer
            Return If(_zaino, 600, 300)
        End Function

        Private Function AggiungiProiettili(n As Integer) As Boolean
            Dim prima = Proiettili
            Proiettili = Math.Min(Proiettili + n, CapProiettili())
            Return Proiettili > prima
        End Function

        Private Function AggiungiCartucce(n As Integer) As Boolean
            Dim prima = Cartucce
            Cartucce = Math.Min(Cartucce + n, CapCartucce())
            Return Cartucce > prima
        End Function

        Private Function AggiungiRazzi(n As Integer) As Boolean
            Dim prima = Razzi
            Razzi = Math.Min(Razzi + n, CapRazzi())
            Return Razzi > prima
        End Function

        Private Function AggiungiCellule(n As Integer) As Boolean
            Dim prima = Cellule
            Cellule = Math.Min(Cellule + n, CapCellule())
            Return Cellule > prima
        End Function

        Private Sub MostraMessaggio(testo As String)
            _messaggio = testo
            _messaggioTempo = 2.8
        End Sub

        ' =====================================================================
        ' utilita' di gioco
        ' =====================================================================

        Private Sub NormalizzaAngolo()
            While _angolo > Math.PI
                _angolo -= 2.0 * Math.PI
            End While
            While _angolo < -Math.PI
                _angolo += 2.0 * Math.PI
            End While
        End Sub

        Private Shared Function ChiaveCella(x As Integer, y As Integer) As String
            Return x.ToString() & "," & y.ToString()
        End Function

        Private Shared Function Clamp(v As Double, minimo As Double, massimo As Double) As Double
            If v < minimo Then Return minimo
            If v > massimo Then Return massimo
            Return v
        End Function

        Private Shared Function Clamp(v As Integer, minimo As Integer, massimo As Integer) As Integer
            If v < minimo Then Return minimo
            If v > massimo Then Return massimo
            Return v
        End Function

        Private Shared Function TipoDaChar(ch As Char) As TipoNemico
            Select Case ch
                Case "Z"c : Return TipoNemico.Zombie
                Case "G"c : Return TipoNemico.Fuciliere
                Case "I"c : Return TipoNemico.Imp
                Case "M"c : Return TipoNemico.Demone
                Case "C"c : Return TipoNemico.Cacodemone
                Case "B"c : Return TipoNemico.Barone
                Case Else : Return TipoNemico.AnimaPersa
            End Select
        End Function

        Private Shared Function OggettoDaChar(ch As Char) As Integer
            Select Case ch
                Case "+"c : Return CInt(TipoOggetto.VitaBonus)
                Case "h"c : Return CInt(TipoOggetto.Stimpack)
                Case "H"c : Return CInt(TipoOggetto.Medikit)
                Case "O"c : Return CInt(TipoOggetto.Anima)
                Case "a"c : Return CInt(TipoOggetto.ArmaturaBonus)
                Case "A"c : Return CInt(TipoOggetto.ArmaturaVerde)
                Case "U"c : Return CInt(TipoOggetto.ArmaturaBlu)
                Case "b"c : Return CInt(TipoOggetto.Clip)
                Case "c"c : Return CInt(TipoOggetto.ScatolaProiettili)
                Case "q"c : Return CInt(TipoOggetto.Cartucce)
                Case "Q"c : Return CInt(TipoOggetto.ScatolaCartucce)
                Case "r"c : Return CInt(TipoOggetto.Razzo)
                Case "t"c : Return CInt(TipoOggetto.ScatolaRazzi)
                Case "e"c : Return CInt(TipoOggetto.Cellula)
                Case "E"c : Return CInt(TipoOggetto.PaccoCellule)
                Case "x"c : Return CInt(TipoOggetto.Zaino)
                Case "3"c : Return CInt(TipoOggetto.Fucile)
                Case "4"c : Return CInt(TipoOggetto.Mitragliatrice)
                Case "5"c : Return CInt(TipoOggetto.Lanciarazzi)
                Case "6"c : Return CInt(TipoOggetto.FucilePlasma)
                Case "7"c : Return CInt(TipoOggetto.Bfg)
                Case "k"c : Return CInt(TipoOggetto.ChiaveBlu)
                Case "v"c : Return CInt(TipoOggetto.ChiaveRossa)
                Case "w"c : Return CInt(TipoOggetto.ChiaveGialla)
                Case Else : Return -1
            End Select
        End Function

        Private Shared Function VitaNemico(t As TipoNemico) As Double
            Select Case t
                Case TipoNemico.Zombie : Return 20.0
                Case TipoNemico.Fuciliere : Return 30.0
                Case TipoNemico.Imp : Return 60.0
                Case TipoNemico.Demone : Return 150.0
                Case TipoNemico.Cacodemone : Return 400.0
                Case TipoNemico.Barone : Return 1000.0
                Case Else : Return 100.0
            End Select
        End Function

        Private Shared Function VelocitaNemico(t As TipoNemico) As Double
            Select Case t
                Case TipoNemico.Zombie : Return 1.0
                Case TipoNemico.Fuciliere : Return 0.95
                Case TipoNemico.Imp : Return 1.05
                Case TipoNemico.Demone : Return 1.9
                Case TipoNemico.Cacodemone : Return 1.1
                Case TipoNemico.Barone : Return 1.0
                Case Else : Return 2.4
            End Select
        End Function

        ''' <summary>Distanza a cui il nemico smette di avvicinarsi e comincia a combattere.</summary>
        Private Shared Function DistanzaFermo(t As TipoNemico) As Double
            Select Case t
                Case TipoNemico.Demone : Return 1.25
                Case TipoNemico.AnimaPersa : Return 1.20
                Case TipoNemico.Zombie : Return 3.0
                Case TipoNemico.Fuciliere : Return 3.5
                Case TipoNemico.Imp : Return 5.0
                Case TipoNemico.Cacodemone : Return 6.0
                Case TipoNemico.Barone : Return 7.0
                Case Else : Return 4.0
            End Select
        End Function

        Private Shared Function RaggioAttacco(t As TipoNemico) As Double
            Select Case t
                Case TipoNemico.Demone : Return 1.5
                Case TipoNemico.AnimaPersa : Return 1.4
                Case TipoNemico.Imp : Return 16.0
                Case TipoNemico.Cacodemone : Return 18.0
                Case TipoNemico.Barone : Return 20.0
                Case Else : Return 18.0
            End Select
        End Function

        Private Shared Function TempoAttacco(t As TipoNemico) As Double
            Select Case t
                Case TipoNemico.Zombie : Return 1.6
                Case TipoNemico.Fuciliere : Return 2.0
                Case TipoNemico.Imp : Return 1.8
                Case TipoNemico.Demone : Return 0.9
                Case TipoNemico.Cacodemone : Return 1.6
                Case TipoNemico.Barone : Return 1.5
                Case Else : Return 0.9
            End Select
        End Function

        Private Shared Function QuotaNemico(t As TipoNemico) As Double
            Select Case t
                Case TipoNemico.Cacodemone : Return 0.30
                Case TipoNemico.AnimaPersa : Return 0.18
                Case Else : Return 0.0
            End Select
        End Function

        ' =====================================================================
        ' mappa e raggi
        ' =====================================================================

        Private Function Cella(x As Integer, y As Integer) As Char
            If y < 0 OrElse y >= _mappa.Length Then Return "#"c
            Dim riga = _mappa(y)
            If x < 0 OrElse x >= riga.Length Then Return "#"c
            Return riga(x)
        End Function

        Private Function Muro(x As Integer, y As Integer) As Boolean
            Dim ch = Cella(x, y)
            Select Case ch
                Case "#"c, "X"c
                    Return True
                Case "D"c, "K"c, "R"c, "Y"c
                    Return Not _porteAperte.Contains(ChiaveCella(x, y))
                Case Else
                    Return False
            End Select
        End Function

        ''' <summary>C'e' il vuoto libero per un cerchio di raggio r intorno a (x,y)?</summary>
        Private Function Libero(x As Double, y As Double, r As Double) As Boolean
            If Muro(CInt(Math.Floor(x - r)), CInt(Math.Floor(y - r))) Then Return False
            If Muro(CInt(Math.Floor(x + r)), CInt(Math.Floor(y - r))) Then Return False
            If Muro(CInt(Math.Floor(x - r)), CInt(Math.Floor(y + r))) Then Return False
            If Muro(CInt(Math.Floor(x + r)), CInt(Math.Floor(y + r))) Then Return False
            Return True
        End Function

        ''' <summary>Vero se da (ox,oy) verso (nx,ny) non c'e' un muro prima di dist.</summary>
        Private Function Vista(ox As Double, oy As Double, nx As Double, ny As Double, dist As Double) As Boolean
            Return DistanzaMuro(ox, oy, nx, ny) > dist - 0.05
        End Function

        Private Shared Function NelCono(angolo As Double, ux As Double, uy As Double) As Boolean
            Return Math.Cos(angolo) * ux + Math.Sin(angolo) * uy >= ConoVisione
        End Function

        Private Function NemicoVede(n As Nemico, ux As Double, uy As Double, d As Double) As Boolean
            If d > 26.0 Then Return False
            If Not NelCono(n.Angolo, ux, uy) Then Return False
            Return Vista(n.X, n.Y, ux, uy, d)
        End Function

        ''' <summary>Distanza (in celle) dal punto (ox,oy) al primo muro lungo la direzione (nx,ny).</summary>
        Private Function DistanzaMuro(ox As Double, oy As Double, nx As Double, ny As Double) As Double
            Dim ln = Math.Sqrt(nx * nx + ny * ny)
            If ln < 1.0E-9 Then Return 0.0
            nx /= ln
            ny /= ln

            Dim mapX = CInt(Math.Floor(ox))
            Dim mapY = CInt(Math.Floor(oy))
            Dim deltaX = If(Math.Abs(nx) < 1.0E-9, Double.MaxValue, Math.Abs(1.0 / nx))
            Dim deltaY = If(Math.Abs(ny) < 1.0E-9, Double.MaxValue, Math.Abs(1.0 / ny))
            Dim stepX As Integer, stepY As Integer
            Dim sideX As Double, sideY As Double
            If nx < 0.0 Then
                stepX = -1
                sideX = (ox - mapX) * deltaX
            Else
                stepX = 1
                sideX = (mapX + 1.0 - ox) * deltaX
            End If
            If ny < 0.0 Then
                stepY = -1
                sideY = (oy - mapY) * deltaY
            Else
                stepY = 1
                sideY = (mapY + 1.0 - oy) * deltaY
            End If

            Dim lato = 0
            Dim giro = 0
            While giro < 320
                If sideX < sideY Then
                    sideX += deltaX
                    mapX += stepX
                    lato = 0
                Else
                    sideY += deltaY
                    mapY += stepY
                    lato = 1
                End If
                If Muro(mapX, mapY) Then Exit While
                giro += 1
            End While
            Return If(lato = 0, sideX - deltaX, sideY - deltaY)
        End Function

        ''' <summary>Raycast di una colonna: ritorna la distanza perpendicolare al muro colpito.</summary>
        Private Function Colonna(rdx As Double, rdy As Double) As Double
            Dim mapX = CInt(Math.Floor(_px))
            Dim mapY = CInt(Math.Floor(_py))
            Dim deltaX = If(Math.Abs(rdx) < 1.0E-9, Double.MaxValue, Math.Abs(1.0 / rdx))
            Dim deltaY = If(Math.Abs(rdy) < 1.0E-9, Double.MaxValue, Math.Abs(1.0 / rdy))
            Dim stepX As Integer, stepY As Integer
            Dim sideX As Double, sideY As Double
            If rdx < 0.0 Then
                stepX = -1
                sideX = (_px - mapX) * deltaX
            Else
                stepX = 1
                sideX = (mapX + 1.0 - _px) * deltaX
            End If
            If rdy < 0.0 Then
                stepY = -1
                sideY = (_py - mapY) * deltaY
            Else
                stepY = 1
                sideY = (mapY + 1.0 - _py) * deltaY
            End If

            Dim lato = 0
            Dim giro = 0
            While giro < 320
                If sideX < sideY Then
                    sideX += deltaX
                    mapX += stepX
                    lato = 0
                Else
                    sideY += deltaY
                    mapY += stepY
                    lato = 1
                End If
                If Muro(mapX, mapY) Then Exit While
                giro += 1
            End While
            _lato = lato
            _muroTipo = Cella(mapX, mapY)
            Return If(lato = 0, sideX - deltaX, sideY - deltaY)
        End Function

        ' =====================================================================
        ' fotogramma (wireframe)
        ' =====================================================================

        ''' <summary>Il fotogramma corrente come elenco di tratti colorati (piano XZ, Y = 0).</summary>
        Public Function Fotogramma() As List(Of Tratto)
            Dim t As New List(Of Tratto)
            Raycast(t)
            ' La griglia viene proiettata sulle celle del livello e tagliata con la profondità dei muri.
            DisegnaPavimento(t)
            DisegnaLiquidi(t)
            DisegnaSprites(t)
            DisegnaArma(t)
            DisegnaHud(t)
            If _banner > 0.0 Then DisegnaBanner(t)
            If _messaggioTempo > 0.0 Then DisegnaMessaggio(t)
            If _flash > 0.0 Then DisegnaBordo(t, &HE03030)
            If _lampo > 0.0 Then DisegnaBordo(t, _lampoColore)
            Return t
        End Function

        Private Sub Raycast(t As List(Of Tratto))
            Dim dx = Math.Cos(_angolo), dy = Math.Sin(_angolo)
            Dim px = -dy * PianoFov, py = dx * PianoFov
            Dim hs(NC - 1) As Double
            Dim ds(NC - 1) As Double
            Dim cs(NC - 1) As Integer
            Dim ts(NC - 1) As Char
            Dim passoX = SW / NC

            For i = 0 To NC - 1
                Dim camX = 2.0 * i / NC - 1.0
                Dim rdx = dx + px * camX
                Dim rdy = dy + py * camX
                Dim d = Colonna(rdx, rdy)
                If d < 0.02 Then d = 0.02
                _zbuf(i) = d
                Dim h = SH / d
                If h > 4.0 * SH Then h = 4.0 * SH
                Dim col = ColoreMuro(d, _lato, i, _muroTipo)
                ds(i) = d
                hs(i) = h
                cs(i) = col
                ts(i) = _muroTipo
                For k = 0 To 3
                    Dim xsc = -SW / 2.0 + SW * (i + (k + 0.5) / 4.0) / NC
                    Segmento(t, xsc, -h / 2.0, xsc, h / 2.0, col)
                Next
            Next

            ' profilo alto e basso dei muri (solo tra colonne vicine, per non attraversare gli spigoli)
            For i = 0 To NC - 2
                If Math.Abs(ds(i) - ds(i + 1)) > 0.60 Then Continue For
                Dim x1 = -SW / 2.0 + SW * (i + 0.5) / NC
                Dim x2 = x1 + passoX
                Segmento(t, x1, hs(i) / 2.0, x2, hs(i + 1) / 2.0, cs(i))
                Segmento(t, x1, -hs(i) / 2.0, x2, -hs(i + 1) / 2.0, Scurisci(cs(i), 0.80))
            Next

            ' texture verticali sui muri (mattonelle, bande, ecc.)
            For i = 0 To NC - 1
                If hs(i) < 42.0 Then Continue For
                Dim x1 = -SW / 2.0 + SW * (i + 0.5) / NC
                Dim tipo = ts(i)
                Dim sc = Scurisci(cs(i), 0.52)

                Select Case tipo
                    Case "#"c
                        ' mattonelle orizzontali per muri normali
                        For j = 0 To 4
                            Dim zTile = -hs(i) / 2.0 + hs(i) * (j + 0.5) / 5.0
                            If j Mod 2 = 0 Then
                                Segmento(t, x1, zTile - hs(i) * 0.03, x1, zTile + hs(i) * 0.03, sc)
                            End If
                        Next
                    Case "D"c
                        ' linee verticali per porte
                        For j = 0 To 2
                            Dim zTile = -hs(i) / 2.0 + hs(i) * (j + 0.5) / 3.0
                            Segmento(t, x1, zTile - hs(i) * 0.02, x1, zTile + hs(i) * 0.02, Scurisci(cs(i), 0.40))
                        Next
                    Case "K"c, "R"c, "Y"c
                        ' pattern a diamante per porte colorate
                        For j = 0 To 3
                            Dim zTile = -hs(i) / 2.0 + hs(i) * (j + 0.5) / 4.0
                            Dim xTile = x1 - passoX * 0.3
                            Segmento(t, xTile, zTile, x1 + passoX * 0.3, zTile, Scurisci(cs(i), 0.65))
                        Next
                    Case "X"c
                        ' pattern a croce per interruttore
                        For j = 0 To 2
                            Dim zTile = -hs(i) / 2.0 + hs(i) * (j + 0.5) / 3.0
                            Segmento(t, x1 - passoX * 0.2, zTile, x1 + passoX * 0.2, zTile, Scurisci(cs(i), 0.45))
                        Next
                End Select
            Next
        End Sub

        Private Function ColoreMuro(d As Double, lato As Integer, colIdx As Integer, tipo As Char) As Integer
            Dim r As Double, g As Double, b As Double
            Select Case tipo
                Case "D"c
                    r = 168 : g = 120 : b = 64
                Case "K"c
                    r = 64 : g = 104 : b = 200
                Case "R"c
                    r = 192 : g = 64 : b = 56
                Case "Y"c
                    r = 196 : g = 176 : b = 64
                Case "X"c
                    r = 64 : g = 176 : b = 96
                Case Else
                    r = 150 : g = 158 : b = 196
            End Select

            Dim u = 1.0 - Math.Min(d / 30.0, 1.0)
            Dim f = 0.30 + 0.70 * u
            Dim var = If(((colIdx \ 6) And 1) = 0, 0.0, 5.0)
            r += var
            g += var
            b += var
            If lato = 1 Then
                r *= 0.72
                g *= 0.72
                b *= 0.72
            End If
            Return (CInt(Clamp(r, 0.0, 255.0)) << 16) Or
                   (CInt(Clamp(g, 0.0, 255.0)) << 8) Or
                   CInt(Clamp(b, 0.0, 255.0))
        End Function

        Private Sub DisegnaPavimento(t As List(Of Tratto))
            If _mappa.Length = 0 Then Return
            Dim larghezza = _mappa(0).Length
            Dim altezza = _mappa.Length
            For x = 0.0 To larghezza Step CDbl(ScalaMappa)
                Dim maggiore = CInt(Math.Round(x / ScalaMappa)) Mod 2 = 0
                DisegnaLineaPavimento(t, x, 0.0, x, altezza, maggiore)
            Next
            For y = 0.0 To altezza Step CDbl(ScalaMappa)
                Dim maggiore = CInt(Math.Round(y / ScalaMappa)) Mod 2 = 0
                DisegnaLineaPavimento(t, 0.0, y, larghezza, y, maggiore)
            Next
        End Sub

        Private Sub DisegnaLineaPavimento(t As List(Of Tratto), x1 As Double, y1 As Double,
                                          x2 As Double, y2 As Double, maggiore As Boolean)
            Dim dxVista = Math.Cos(_angolo), dyVista = Math.Sin(_angolo)
            Dim lunghezza = Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1))
            If lunghezza < 0.001 Then Return
            Dim campioni = Math.Max(1, CInt(Math.Ceiling(lunghezza / 0.24)))
            Dim precedenteVisibile = False
            Dim precedenteX = 0.0, precedenteZ = 0.0

            For i = 0 To campioni
                Dim f = CDbl(i) / campioni
                Dim wx = x1 + (x2 - x1) * f
                Dim wy = y1 + (y2 - y1) * f
                Dim rx = wx - _px, ry = wy - _py
                Dim profondita = rx * dxVista + ry * dyVista
                If profondita <= 0.72 OrElse profondita > 26.0 Then
                    precedenteVisibile = False
                    Continue For
                End If

                Dim laterale = -rx * dyVista + ry * dxVista
                Dim xSchermo = SW / 2.0 + laterale / (profondita * PianoFov) * (SW / 2.0)
                Dim zSchermo = -SH / (2.0 * profondita)
                If xSchermo < -SW / 2.0 OrElse xSchermo > SW / 2.0 OrElse
                   zSchermo <= -SH / 2.0 + 2.0 OrElse zSchermo >= -8.0 Then
                    precedenteVisibile = False
                    Continue For
                End If

                Dim colonna = CInt(Math.Floor((xSchermo + SW / 2.0) / SW * NC))
                colonna = Clamp(colonna, 0, NC - 1)
                If profondita >= _zbuf(colonna) - 0.04 Then
                    precedenteVisibile = False
                    Continue For
                End If

                If precedenteVisibile Then
                    Dim saltoX = Math.Abs(xSchermo - precedenteX)
                    Dim saltoZ = Math.Abs(zSchermo - precedenteZ)
                    If saltoX < SW * 0.08 AndAlso saltoZ < 90.0 Then
                        Dim intensita = 0.54 - profondita * 0.012
                        If maggiore Then intensita += 0.10
                        intensita = Clamp(intensita, 0.20, 0.62)
                        Segmento(t, precedenteX, precedenteZ, xSchermo, zSchermo,
                                 Scurisci(&HA09078, intensita))
                    End If
                End If
                precedenteX = xSchermo
                precedenteZ = zSchermo
                precedenteVisibile = True
            Next
        End Sub

        Private Sub DisegnaLiquidi(t As List(Of Tratto))
            If _liquidi.Count = 0 Then Return
            Dim dx = Math.Cos(_angolo), dy = Math.Sin(_angolo)
            Dim px = -dy * PianoFov, py = dx * PianoFov
            Dim det = px * dy - dx * py
            If Math.Abs(det) < 1.0E-9 Then Return
            Dim invDet = 1.0 / det

            For Each liq In _liquidi
                Dim rx = liq.X - _px, ry = liq.Y - _py
                Dim tx = invDet * (dy * rx - dx * ry)
                Dim ty = invDet * (-py * rx + px * ry)
                If ty <= 0.20 OrElse ty > 16.0 Then Continue For
                Dim xsc = (SW / 2.0) * (1.0 + tx / ty)
                Dim xi = xsc - SW / 2.0
                If xi < -SW / 2.0 OrElse xi > SW / 2.0 Then Continue For
                Dim colIdx = CInt(Math.Round(xsc / SW * (NC - 1)))
                If colIdx < 0 Then colIdx = 0
                If colIdx > NC - 1 Then colIdx = NC - 1
                If ty > _zbuf(colIdx) + 0.20 Then Continue For

                Dim h = SH / ty
                Dim z = -h / 2.0
                Dim w = h * 0.58
                Dim u = 1.0 - Math.Min(ty / 16.0, 1.0)
                Dim gr = CInt(30.0 + 80.0 * u)
                Dim col = (CInt(20.0 + 24.0 * u) << 16) Or (gr << 8) Or CInt(24.0 + 30.0 * u)
                Segmento(t, xi - w / 2.0, z, xi + w / 2.0, z, col)
                Segmento(t, xi - w / 2.0, z + 2.0, xi + w / 2.0, z + 2.0, Scurisci(col, 0.65))
            Next
        End Sub

        Private Sub DisegnaSprites(t As List(Of Tratto))
            Dim dx = Math.Cos(_angolo), dy = Math.Sin(_angolo)
            Dim px = -dy * PianoFov, py = dx * PianoFov
            Dim det = px * dy - dx * py
            If Math.Abs(det) < 1.0E-9 Then Return
            Dim invDet = 1.0 / det

            Dim lista As New List(Of Billboard)
            For i = 0 To _nemici.Count - 1
                Dim n = _nemici(i)
                If n.Vivo OrElse n.Morte > 0.0 Then
                    AggiungiBillboard(lista, n.X, n.Y, dx, dy, px, py, invDet, 0, i, QuotaNemico(n.Tipo))
                End If
            Next
            For i = 0 To _palle.Count - 1
                AggiungiBillboard(lista, _palle(i).X, _palle(i).Y, dx, dy, px, py, invDet, 1, i, 0.0)
            Next
            For i = 0 To _colpi.Count - 1
                AggiungiBillboard(lista, _colpi(i).X, _colpi(i).Y, dx, dy, px, py, invDet, 2, i, 0.0)
            Next
            For i = 0 To _oggetti.Count - 1
                If Not _oggetti(i).Preso Then
                    AggiungiBillboard(lista, _oggetti(i).X, _oggetti(i).Y, dx, dy, px, py, invDet, 3, i, 0.0)
                End If
            Next
            For i = 0 To _esplosioni.Count - 1
                AggiungiBillboard(lista, _esplosioni(i).X, _esplosioni(i).Y, dx, dy, px, py, invDet, 4, i, 0.0)
            Next
            For i = 0 To _particelle.Count - 1
                AggiungiBillboard(lista, _particelle(i).X, _particelle(i).Y, dx, dy, px, py, invDet, 5, i, _particelle(i).Z)
            Next

            lista.Sort(Function(a, b) b.Prof.CompareTo(a.Prof))

            For Each bl In lista
                Dim prof = bl.Prof
                If prof <= 0.15 Then Continue For
                Dim xsc = (SW / 2.0) * (1.0 + bl.X / prof)
                Dim xi = xsc - SW / 2.0
                Dim colIdx = CInt(Math.Round(xsc / SW * (NC - 1)))
                If colIdx < 0 Then colIdx = 0
                If colIdx > NC - 1 Then colIdx = NC - 1
                If prof > _zbuf(colIdx) + 0.15 Then Continue For
                Dim h = SH / prof
                If xi + h < -SW / 2.0 OrElse xi - h > SW / 2.0 Then Continue For

                Select Case bl.Tipo
                    Case 0
                        Dim n = _nemici(bl.Indice)
                        DisegnaOmbra(t, xi, h, bl.Quota)
                        DisegnaNemico(t, xi, h, n.Tipo, n.Lampi > 0.0, Not n.Vivo, bl.Quota)
                    Case 1
                        DisegnaPalla(t, xi, h, _palle(bl.Indice).Tipo)
                    Case 2
                        DisegnaColpo(t, xi, _colpi(bl.Indice).Z * h, h, _colpi(bl.Indice).Tipo)
                    Case 3
                        DisegnaOggetto(t, xi, h, _oggetti(bl.Indice).Tipo)
                    Case 4
                        DisegnaEsplosione(t, xi, h, _esplosioni(bl.Indice))
                    Case 5
                        DisegnaParticella(t, xi, h, _particelle(bl.Indice))
                End Select
            Next
        End Sub

        Private Sub DisegnaArma(t As List(Of Tratto))
            Const scala As Double = 2.35
            Dim bobX = Math.Sin(_tempo * 7.0) * 5.0 * Math.Abs(_avanti) + Math.Sin(_tempo * 4.5) * 3.0 * Math.Abs(_strafe)
            Dim bobZ = Math.Abs(Math.Cos(_tempo * 7.0)) * 4.0 * Math.Abs(_avanti)
            Dim cx = bobX / scala
            Dim z0 = 0.0
            Dim trattiArma As New List(Of Tratto)

            Select Case Arma
                Case ARMA_PUGNO
                    DisegnaPugno(trattiArma, cx, z0)
                Case ARMA_PISTOLA
                    DisegnaPistola(trattiArma, cx, z0)
                Case ARMA_DOPPIETTA
                    DisegnaDoppietta(trattiArma, cx, z0)
                Case ARMA_MITRAGLIATRICE
                    DisegnaMitragliatrice(trattiArma, cx, z0)
                Case ARMA_LANCIARAZZI
                    DisegnaLanciarazzi(trattiArma, cx, z0)
                Case ARMA_PLASMA
                    DisegnaPlasma(trattiArma, cx, z0)
                Case ARMA_BFG
                    DisegnaBfg(trattiArma, cx, z0)
            End Select

            If _vampa > 0.0 Then
                Select Case Arma
                    Case ARMA_PISTOLA
                        DisegnaVampa(trattiArma, cx + 39.0, z0 + 43.0, 1)
                    Case ARMA_DOPPIETTA
                        DisegnaVampa(trattiArma, cx - 13.0, z0 + 77.0, 2)
                        DisegnaVampa(trattiArma, cx + 13.0, z0 + 77.0, 2)
                    Case ARMA_MITRAGLIATRICE
                        DisegnaVampa(trattiArma, cx, z0 + 104.0, 3)
                    Case ARMA_LANCIARAZZI
                        DisegnaVampa(trattiArma, cx, z0 + 86.0, 4)
                    Case ARMA_PLASMA
                        DisegnaVampa(trattiArma, cx, z0 + 96.0, 5)
                    Case ARMA_BFG
                        DisegnaVampa(trattiArma, cx, z0 + 101.0, 6)
                End Select
            End If

            Dim baseZ = -337.0 - bobZ + _rinculo * 18.0
            For Each tr In trattiArma
                t.Add(New Tratto(New Vettore3(tr.A.X * scala, 0.0, baseZ + tr.A.Z * scala),
                                 New Vettore3(tr.B.X * scala, 0.0, baseZ + tr.B.Z * scala), tr.Colore))
            Next
        End Sub

        Private Shared Sub DisegnaMano(t As List(Of Tratto), x As Double, z As Double, col As Integer)
            RiempiRettangolo(t, x - 11.0, z, x + 11.0, z + 24.0, col, 0.6)
            RiempiRettangolo(t, x - 13.0, z + 18.0, x + 13.0, z + 30.0, Scurisci(col, 0.72), 0.6)
            Segmento(t, x - 5.0, z + 24.0, x - 5.0, z + 30.0, Scurisci(col, 0.55))
            Segmento(t, x + 5.0, z + 24.0, x + 5.0, z + 30.0, Scurisci(col, 0.55))
        End Sub

        Private Shared Sub DisegnaPugno(t As List(Of Tratto), cx As Double, z0 As Double)
            Dim pelle = &HD8A070
            Dim scuro = &H8A5838
            RiempiSegmento(t, cx + 58.0, z0 - 12.0, cx + 16.0, z0 + 44.0, 24.0, scuro, 0.6)
            RiempiRettangolo(t, cx - 16.0, z0 + 42.0, cx + 18.0, z0 + 76.0, pelle, 0.6)
            RiempiRettangolo(t, cx - 22.0, z0 + 62.0, cx + 22.0, z0 + 78.0, Scurisci(pelle, 0.82), 0.6)
            For j = -2 To 2
                Segmento(t, cx + j * 7.0, z0 + 62.0, cx + j * 7.0, z0 + 77.0, scuro)
            Next
            Segmento(t, cx - 14.0, z0 + 53.0, cx + 14.0, z0 + 53.0, scuro)
        End Sub

        Private Shared Sub DisegnaPistola(t As List(Of Tratto), cx As Double, z0 As Double)
            Dim acciaio = &H9A9AA2
            Dim scuro = &H4A4A52
            Dim legno = &H6A4828
            RiempiRettangolo(t, cx + 9.0, z0 - 12.0, cx + 29.0, z0 + 20.0, legno, 0.6)
            RiempiRettangolo(t, cx - 6.0, z0 + 18.0, cx + 25.0, z0 + 58.0, scuro, 0.6)
            RiempiRettangolo(t, cx - 2.0, z0 + 38.0, cx + 33.0, z0 + 47.0, acciaio, 0.6)
            RiempiRettangolo(t, cx + 27.0, z0 + 40.0, cx + 39.0, z0 + 46.0, scuro, 0.6)
            Segmento(t, cx + 8.0, z0 + 22.0, cx + 22.0, z0 + 22.0, Scurisci(legno, 0.70))
            DisegnaMano(t, cx + 20.0, z0 - 10.0, &HD0A070)
        End Sub

        Private Shared Sub DisegnaDoppietta(t As List(Of Tratto), cx As Double, z0 As Double)
            Dim acciaio = &H77777E
            Dim scuro = &H35353B
            Dim legno = &H7A4C26
            RiempiTrapezio(t, cx, z0 - 4.0, z0 + 50.0, 16.0, 9.0, legno, 0.6)
            RiempiRettangolo(t, cx - 20.0, z0 + 8.0, cx - 6.0, z0 + 76.0, acciaio, 0.6)
            RiempiRettangolo(t, cx + 6.0, z0 + 8.0, cx + 20.0, z0 + 76.0, acciaio, 0.6)
            RiempiRettangolo(t, cx - 21.0, z0 + 52.0, cx + 21.0, z0 + 61.0, legno, 0.6)
            RiempiRettangolo(t, cx - 12.0, z0 + 70.0, cx - 3.0, z0 + 78.0, scuro, 0.6)
            RiempiRettangolo(t, cx + 3.0, z0 + 70.0, cx + 12.0, z0 + 78.0, scuro, 0.6)
            Segmento(t, cx - 14.0, z0 + 24.0, cx - 14.0, z0 + 50.0, Scurisci(acciaio, 0.65))
            Segmento(t, cx + 14.0, z0 + 24.0, cx + 14.0, z0 + 50.0, Scurisci(acciaio, 0.65))
            DisegnaMano(t, cx - 25.0, z0 + 2.0, &HD0A070)
            DisegnaMano(t, cx + 25.0, z0 + 2.0, &HD0A070)
        End Sub

        Private Shared Sub DisegnaMitragliatrice(t As List(Of Tratto), cx As Double, z0 As Double)
            Dim acciaio = &H8A8A90
            Dim scuro = &H3A3A40
            RiempiRettangolo(t, cx - 25.0, z0 + 12.0, cx + 25.0, z0 + 60.0, scuro, 0.6)
            RiempiRettangolo(t, cx - 20.0, z0 + 48.0, cx + 20.0, z0 + 66.0, acciaio, 0.6)
            For j = -1 To 1
                RiempiRettangolo(t, cx + j * 12.0 - 4.0, z0 + 60.0, cx + j * 12.0 + 4.0,
                                 z0 + 104.0, Scurisci(acciaio, 0.85), 0.6)
            Next
            RiempiRettangolo(t, cx - 34.0, z0 - 4.0, cx - 18.0, z0 + 22.0, &H6A5A36, 0.6)
            DisegnaMano(t, cx - 28.0, z0 + 0.0, &HD0A070)
            DisegnaMano(t, cx + 28.0, z0 + 0.0, &HD0A070)
        End Sub

        Private Shared Sub DisegnaLanciarazzi(t As List(Of Tratto), cx As Double, z0 As Double)
            Dim verde = &H4E7840
            Dim scuro = &H2E3028
            RiempiRettangolo(t, cx - 24.0, z0 + 8.0, cx + 24.0, z0 + 70.0, verde, 0.6)
            RiempiRettangolo(t, cx - 20.0, z0 + 64.0, cx + 20.0, z0 + 82.0, scuro, 0.6)
            RiempiTrapezio(t, cx, z0 + 80.0, z0 + 92.0, 20.0, 8.0, &H9A8A58, 0.6)
            RiempiRettangolo(t, cx - 6.0, z0 + 92.0, cx + 6.0, z0 + 100.0, &HD04830, 0.6)
            RiempiRettangolo(t, cx - 29.0, z0 + 20.0, cx - 20.0, z0 + 42.0, scuro, 0.6)
            RiempiRettangolo(t, cx + 20.0, z0 + 20.0, cx + 29.0, z0 + 42.0, scuro, 0.6)
            Segmento(t, cx - 22.0, z0 + 34.0, cx + 22.0, z0 + 34.0, &HC8B060)
            DisegnaMano(t, cx - 30.0, z0 - 2.0, &HD0A070)
            DisegnaMano(t, cx + 30.0, z0 - 2.0, &HD0A070)
        End Sub

        Private Shared Sub DisegnaPlasma(t As List(Of Tratto), cx As Double, z0 As Double)
            Dim corpo = &H405860
            Dim verde = &H40E080
            RiempiRettangolo(t, cx - 23.0, z0 + 10.0, cx + 23.0, z0 + 68.0, corpo, 0.6)
            RiempiRettangolo(t, cx - 5.0, z0 + 64.0, cx + 5.0, z0 + 94.0, &H607880, 0.6)
            For j = 0 To 3
                RiempiCerchio(t, cx, z0 + 22.0 + j * 10.0, 6.5, verde, 0.6)
            Next
            RiempiRettangolo(t, cx - 30.0, z0 + 22.0, cx - 22.0, z0 + 50.0, &H283838, 0.6)
            RiempiRettangolo(t, cx + 22.0, z0 + 22.0, cx + 30.0, z0 + 50.0, &H283838, 0.6)
            DisegnaMano(t, cx - 31.0, z0 - 4.0, &HD0A070)
            DisegnaMano(t, cx + 31.0, z0 - 4.0, &HD0A070)
        End Sub

        Private Shared Sub DisegnaBfg(t As List(Of Tratto), cx As Double, z0 As Double)
            Dim corpo = &H384838
            Dim verde = &H40E060
            RiempiRettangolo(t, cx - 36.0, z0 + 4.0, cx + 36.0, z0 + 68.0, corpo, 0.6)
            RiempiTrapezio(t, cx, z0 + 64.0, z0 + 96.0, 25.0, 9.0, &H506050, 0.6)
            RiempiCerchio(t, cx, z0 + 36.0, 20.0, Scurisci(verde, 0.75), 0.6)
            RiempiCerchio(t, cx, z0 + 36.0, 12.0, verde, 0.6)
            For j = -2 To 2
                Segmento(t, cx + j * 9.0, z0 + 10.0, cx + j * 9.0, z0 + 22.0, &H80C080)
            Next
            RiempiRettangolo(t, cx - 6.0, z0 + 92.0, cx + 6.0, z0 + 100.0, &H80FF90, 0.6)
            DisegnaMano(t, cx - 40.0, z0 - 8.0, &HD0A070)
            DisegnaMano(t, cx + 40.0, z0 - 8.0, &HD0A070)
        End Sub

        Private Shared Sub DisegnaVampa(t As List(Of Tratto), x As Double, z As Double, tipo As Integer)
            Select Case tipo
                Case 1
                    RiempiCerchio(t, x, z, 6.0, &HFFF0A0, 2.0)
                    For i = 0 To 5
                        Dim a = i * Math.PI / 3.0
                        Segmento(t, x, z, x + Math.Cos(a) * 17.0, z + Math.Sin(a) * 17.0, &HFFE060)
                    Next
                Case 2
                    RiempiCerchio(t, x, z, 9.0, &HFFF0A0, 2.4)
                    For i = 0 To 7
                        Dim a = i * Math.PI / 4.0
                        Segmento(t, x, z, x + Math.Cos(a) * 25.0, z + Math.Sin(a) * 25.0, &HFFC040)
                    Next
                Case 3
                    RiempiCerchio(t, x, z, 5.0, &HFFFFC0, 1.8)
                    For i = 0 To 4
                        Dim a = i * 2.0 * Math.PI / 5.0
                        Segmento(t, x, z, x + Math.Cos(a) * 13.0, z + Math.Sin(a) * 13.0, &HFFD060)
                    Next
                Case 4
                    RiempiCerchio(t, x, z, 10.0, &HFFB060, 2.4)
                    For i = 0 To 7
                        Dim a = i * Math.PI / 4.0
                        Segmento(t, x, z, x + Math.Cos(a) * 23.0, z + Math.Sin(a) * 23.0, &HFF6020)
                    Next
                Case 5
                    RiempiCerchio(t, x, z, 8.0, &H80FFB0, 2.0)
                    For i = 0 To 5
                        Dim a = i * Math.PI / 3.0
                        Segmento(t, x, z, x + Math.Cos(a) * 18.0, z + Math.Sin(a) * 18.0, &H40E080)
                    Next
                Case 6
                    RiempiCerchio(t, x, z, 17.0, &H80FF90, 3.0)
                    For i = 0 To 11
                        Dim a = i * Math.PI / 6.0
                        Segmento(t, x, z, x + Math.Cos(a) * 36.0, z + Math.Sin(a) * 36.0, &H40FF60)
                    Next
            End Select
        End Sub
        Private Sub AggiungiBillboard(lista As List(Of Billboard), sx As Double, sy As Double,
                                      dx As Double, dy As Double, px As Double, py As Double,
                                      invDet As Double, tipo As Integer, indice As Integer, quota As Double)
            Dim rx = sx - _px, ry = sy - _py
            Dim tx = invDet * (dy * rx - dx * ry)
            Dim ty = invDet * (-py * rx + px * ry)
            lista.Add(New Billboard() With {.X = tx, .Y = 0.0, .Prof = ty, .Tipo = tipo,
                                            .Indice = indice, .Quota = quota})
        End Sub

        ' =====================================================================
        ' disegno dei billboard
        ' =====================================================================

        Private Shared Function ColoreNemico(t As TipoNemico) As Integer
            Select Case t
                Case TipoNemico.Zombie : Return &H9A8A5A
                Case TipoNemico.Fuciliere : Return &H7A9A50
                Case TipoNemico.Imp : Return &HC07040
                Case TipoNemico.Demone : Return &HE08090
                Case TipoNemico.Cacodemone : Return &HD05050
                Case TipoNemico.Barone : Return &HB89058
                Case Else : Return &HFF7020
            End Select
        End Function

        Private Shared Sub DisegnaOmbra(t As List(Of Tratto), cx As Double, h As Double, quota As Double)
            Dim zb = -h / 2.0 + h * quota
            Dim r = h * 0.30
            Segmento(t, cx - r, zb, cx + r, zb, &H202020)
            Segmento(t, cx - r * 0.62, zb + 2.0, cx + r * 0.62, zb + 2.0, &H181818)
        End Sub

        Private Shared Sub DisegnaNemico(t As List(Of Tratto), cx As Double, h As Double,
                                         tipo As TipoNemico, lampi As Boolean, morto As Boolean, quota As Double)
            Dim col = ColoreNemico(tipo)
            If lampi Then col = &HFFFFFF
            Dim zbase = -h / 2.0 + h * quota

            If morto Then
                Dim zb = zbase + h * 0.08
                Dim passo = Math.Min(2.0, Math.Max(1.2, h * 0.008))
                RiempiTrapezio(t, cx, zb, zb + h * 0.10, h * 0.27, h * 0.17,
                               Scurisci(col, 0.60), passo)
                RiempiCerchio(t, cx + h * 0.22, zb + h * 0.055, h * 0.085, Scurisci(col, 0.86), passo)
                RiempiSegmento(t, cx - h * 0.18, zb + h * 0.07, cx - h * 0.34, zb + h * 0.02,
                               h * 0.05, Scurisci(col, 0.52), passo)
                Segmento(t, cx - h * 0.38, zb, cx - h * 0.18, zb, &H702018)
                Segmento(t, cx - h * 0.32, zb - 2.0, cx - h * 0.25, zb - 2.0, &H702018)
                Return
            End If

            Select Case tipo
                Case TipoNemico.Demone
                    DisegnaDemone(t, cx, h, col, zbase)
                Case TipoNemico.Cacodemone
                    DisegnaCacodemone(t, cx, h, col, zbase)
                Case TipoNemico.AnimaPersa
                    DisegnaAnima(t, cx, h, col, zbase)
                Case Else
                    DisegnaUmanoide(t, cx, h, tipo, col, zbase)
            End Select
        End Sub

        Private Shared Sub DisegnaUmanoide(t As List(Of Tratto), cx As Double, h As Double,
                                           tipo As TipoNemico, col As Integer, zbase As Double)
            Dim bh = h * 0.92
            Dim largo = If(tipo = TipoNemico.Barone, 1.28, 1.0)
            Dim wh = bh * 0.46 * largo
            Dim z0 = zbase
            Dim passo = Math.Min(2.0, Math.Max(1.2, bh * 0.008))
            Dim scuro = Scurisci(col, 0.62)
            Dim medio = Scurisci(col, 0.82)
            Dim chiaro = Scurisci(col, 0.94)
            Dim armatura = If(tipo = TipoNemico.Fuciliere OrElse tipo = TipoNemico.Barone, &H686870, 0)

            RiempiRettangolo(t, cx - wh * 0.23, z0, cx - wh * 0.10, z0 + bh * 0.34, scuro, passo)
            RiempiRettangolo(t, cx + wh * 0.10, z0, cx + wh * 0.23, z0 + bh * 0.34, scuro, passo)
            RiempiRettangolo(t, cx - wh * 0.30, z0, cx - wh * 0.08, z0 + bh * 0.055, scuro, passo)
            RiempiRettangolo(t, cx + wh * 0.08, z0, cx + wh * 0.30, z0 + bh * 0.055, scuro, passo)

            ' armatura sulle gambe per fucilieri e baroni
            If armatura <> 0 Then
                RiempiRettangolo(t, cx - wh * 0.22, z0 + bh * 0.12, cx - wh * 0.12, z0 + bh * 0.28, armatura, passo)
                RiempiRettangolo(t, cx + wh * 0.12, z0 + bh * 0.12, cx + wh * 0.22, z0 + bh * 0.28, armatura, passo)
            End If

            Dim bx1 = cx - wh * 0.30, bx2 = cx + wh * 0.30
            Dim bz1 = z0 + bh * 0.32, bz2 = z0 + bh * 0.70
            RiempiTrapezio(t, cx, bz1, bz2, wh * 0.27, wh * 0.31, medio, passo)
            RiempiTrapezio(t, cx, bz1 + bh * 0.05, bz2 - bh * 0.035, wh * 0.18, wh * 0.23, Scurisci(col, 0.55), passo)
            Segmento(t, bx1, bz1, bx2, bz1, col)
            Segmento(t, bx2, bz1, bx2, bz2, col)
            Segmento(t, bx2, bz2, bx1, bz2, col)
            Segmento(t, bx1, bz2, bx1, bz1, col)
            Segmento(t, cx, bz1, cx, bz2, Scurisci(col, 0.45))

            ' armatura sul busto
            If armatura <> 0 Then
                RiempiRettangolo(t, cx - wh * 0.22, bz1 + bh * 0.05, cx + wh * 0.22, bz1 + bh * 0.15, armatura, passo)
                RiempiRettangolo(t, cx - wh * 0.18, bz2 - bh * 0.12, cx + wh * 0.18, bz2 - bh * 0.02, armatura, passo)
            End If

            Dim ax1 = bx1 - wh * 0.28, ax2 = bx2 + wh * 0.28
            Dim ay = bz1 + bh * 0.10
            RiempiSegmento(t, bx1, bz2, ax1, ay, wh * 0.13, scuro, passo)
            RiempiSegmento(t, bx2, bz2, ax2, ay, wh * 0.13, scuro, passo)
            RiempiRettangolo(t, ax1 - wh * 0.075, ay - wh * 0.045, ax1 + wh * 0.075, ay + wh * 0.045,
                             Scurisci(col, 0.72), passo)
            RiempiRettangolo(t, ax2 - wh * 0.075, ay - wh * 0.045, ax2 + wh * 0.075, ay + wh * 0.045,
                             Scurisci(col, 0.72), passo)

            Dim hz = z0 + bh * 0.86
            Dim hs = bh * 0.13
            If tipo = TipoNemico.Barone Then hs *= 1.12
            RiempiRettangolo(t, cx - hs, hz - hs, cx + hs, hz + hs, chiaro, passo)
            Segmento(t, cx - hs, hz - hs, cx + hs, hz - hs, col)
            Segmento(t, cx + hs, hz - hs, cx + hs, hz + hs, col)
            Segmento(t, cx + hs, hz + hs, cx - hs, hz + hs, col)
            Segmento(t, cx - hs, hz + hs, cx - hs, hz - hs, col)
            RiempiRettangolo(t, cx - hs * 0.72, hz - hs * 0.80, cx + hs * 0.72, hz - hs * 0.42,
                             Scurisci(col, 0.52), passo)

            ' dettagli del viso (bocca più dettagliata)
            Dim bocca = Scurisci(col, 0.40)
            If tipo = TipoNemico.Imp OrElse tipo = TipoNemico.Barone Then
                ' bocca con denti
                Segmento(t, cx - hs * 0.30, hz - hs * 0.15, cx + hs * 0.30, hz - hs * 0.15, bocca)
                For j = -2 To 2
                    Segmento(t, cx + j * hs * 0.10, hz - hs * 0.15, cx + j * hs * 0.10, hz - hs * 0.08, &HF0F0F0)
                Next
            Else
                ' bocca semplice
                Segmento(t, cx - hs * 0.20, hz - hs * 0.15, cx + hs * 0.20, hz - hs * 0.15, bocca)
            End If

            Dim oc = If(tipo = TipoNemico.Imp OrElse tipo = TipoNemico.Barone, &HFFFF60, &H201818)
            Segmento(t, cx - hs * 0.50, hz - hs * 0.02, cx - hs * 0.50, hz + hs * 0.42, oc)
            Segmento(t, cx + hs * 0.50, hz - hs * 0.02, cx + hs * 0.50, hz + hs * 0.42, oc)

            Select Case tipo
                Case TipoNemico.Zombie
                    Dim gy = z0 + bh * 0.50
                    RiempiSegmento(t, ax2, gy, ax2 + wh * 0.38, gy, wh * 0.075, Scurisci(col, 0.45), passo)
                    Segmento(t, ax2 + wh * 0.38, gy, ax2 + wh * 0.38, gy + bh * 0.06, Scurisci(col, 0.45))
                Case TipoNemico.Fuciliere
                    Dim gy = z0 + bh * 0.50
                    RiempiRettangolo(t, ax2 - wh * 0.12, gy - bh * 0.045, ax2 + wh * 0.54, gy,
                                     Scurisci(col, 0.42), passo)
                    Segmento(t, ax2 + wh * 0.54, gy, ax2 + wh * 0.54, gy - bh * 0.045, Scurisci(col, 0.30))
                    ' canna della pistola più dettagliata
                    Segmento(t, ax2 + wh * 0.54, gy - bh * 0.045, ax2 + wh * 0.68, gy - bh * 0.02, &H505050)
                    Segmento(t, ax2 + wh * 0.68, gy - bh * 0.02, ax2 + wh * 0.68, gy - bh * 0.08, &H303030)
                Case TipoNemico.Imp
                    RiempiSegmento(t, cx - hs, hz + hs, cx - hs * 1.8, hz + hs * 1.7, hs * 0.24, col, passo)
                    RiempiSegmento(t, cx + hs, hz + hs, cx + hs * 1.8, hz + hs * 1.7, hs * 0.24, col, passo)
                    RiempiRettangolo(t, cx - hs * 0.48, hz - hs * 0.68, cx + hs * 0.48, hz - hs * 0.42,
                                     Scurisci(col, 0.38), passo)
                    RiempiSegmento(t, ax1, ay, ax1 - wh * 0.10, ay + bh * 0.05, wh * 0.10, col, passo)
                    RiempiSegmento(t, ax2, ay, ax2 + wh * 0.10, ay + bh * 0.05, wh * 0.10, col, passo)
                Case TipoNemico.Barone
                    RiempiSegmento(t, cx - hs, hz + hs, cx - hs * 2.0, hz + hs * 2.0, hs * 0.26, col, passo)
                    RiempiSegmento(t, cx + hs, hz + hs, cx + hs * 2.0, hz + hs * 2.0, hs * 0.26, col, passo)
                    RiempiRettangolo(t, cx - hs * 0.48, hz - hs * 0.68, cx + hs * 0.48, hz - hs * 0.42,
                                     Scurisci(col, 0.38), passo)
                    For j = 1 To 2
                        Dim zz = bz1 + bh * 0.10 * j
                        RiempiRettangolo(t, bx1 + wh * 0.06, zz - bh * 0.018, bx2 - wh * 0.06, zz + bh * 0.018,
                                         Scurisci(col, 0.40), passo)
                    Next
            End Select
        End Sub

        Private Shared Sub DisegnaDemone(t As List(Of Tratto), cx As Double, h As Double, col As Integer, zbase As Double)
            Dim bh = h * 0.80
            Dim z0 = zbase
            Dim w = h * 0.62
            Dim passo = Math.Min(2.0, Math.Max(1.2, bh * 0.008))
            Dim scuro = Scurisci(col, 0.58)
            Dim medio = Scurisci(col, 0.82)

            RiempiTrapezio(t, cx, z0 + bh * 0.22, z0 + bh * 0.62, w * 0.50, w * 0.38, medio, passo)
            RiempiTrapezio(t, cx, z0 + bh * 0.28, z0 + bh * 0.58, w * 0.34, w * 0.26, Scurisci(col, 0.62), passo)
            Segmento(t, cx - w * 0.22, z0 + bh * 0.22, cx - w * 0.30, z0 + bh * 0.55, Scurisci(col, 0.48))
            Segmento(t, cx + w * 0.22, z0 + bh * 0.22, cx + w * 0.30, z0 + bh * 0.55, Scurisci(col, 0.48))

            ' dettagli sul corpo (muscoli)
            For j = -1 To 1
                Dim mx = cx + j * w * 0.15
                Segmento(t, mx, z0 + bh * 0.35, mx, z0 + bh * 0.50, Scurisci(col, 0.45))
            Next

            Dim hw = w * 0.36
            Dim hz1 = z0 + bh * 0.62, hz2 = z0 + bh * 0.94
            RiempiTrapezio(t, cx, hz1, hz2, hw, hw * 0.80, Scurisci(col, 0.90), passo)
            Segmento(t, cx - hw, hz1, cx + hw, hz1, col)
            Segmento(t, cx + hw, hz1, cx + hw * 0.80, hz2, col)
            Segmento(t, cx + hw * 0.80, hz2, cx - hw * 0.80, hz2, col)
            Segmento(t, cx - hw * 0.80, hz2, cx - hw, hz1, col)
            RiempiRettangolo(t, cx - hw * 0.66, hz1 + bh * 0.055, cx + hw * 0.66, hz1 + bh * 0.17,
                             &HFFE060, passo)
            RiempiRettangolo(t, cx - hw * 0.32, hz1 + bh * 0.085, cx - hw * 0.16, hz1 + bh * 0.155,
                             &H301010, passo)
            RiempiRettangolo(t, cx + hw * 0.16, hz1 + bh * 0.085, cx + hw * 0.32, hz1 + bh * 0.155,
                             &H301010, passo)
            Segmento(t, cx - hw * 0.55, hz1 + bh * 0.02, cx + hw * 0.55, hz1 + bh * 0.02, Scurisci(col, 0.38))
            For j = -1 To 1
                Segmento(t, cx + j * hw * 0.30, hz1 + bh * 0.02, cx + j * hw * 0.30, hz1 - bh * 0.06, &HF4F4F4)
            Next

            ' corna più dettagliate
            For j = -1 To 1 Step 2
                Dim hx = cx + j * hw * 0.70
                Segmento(t, hx, hz1 + bh * 0.05, hx + j * hw * 0.35, hz1 - bh * 0.08, Scurisci(col, 0.55))
                Segmento(t, hx + j * hw * 0.35, hz1 - bh * 0.08, hx + j * hw * 0.40, hz1 - bh * 0.02, &HA08070)
            Next

            RiempiSegmento(t, cx - hw, hz2, cx - hw * 1.55, hz2 + bh * 0.18, hw * 0.24, col, passo)
            RiempiSegmento(t, cx + hw, hz2, cx + hw * 1.55, hz2 + bh * 0.18, hw * 0.24, col, passo)

            For j = -1 To 1 Step 2
                Dim lx1 = cx + j * w * 0.34
                Dim lx2 = cx + j * w * 0.48
                RiempiSegmento(t, lx1, z0 + bh * 0.26, lx1, z0, w * 0.13, scuro, passo)
                RiempiSegmento(t, lx2, z0 + bh * 0.26, lx2, z0, w * 0.13, scuro, passo)
                RiempiRettangolo(t, lx1 - w * 0.08, z0, lx1 + j * w * 0.09, z0 + bh * 0.05, scuro, passo)
                RiempiRettangolo(t, lx2 - w * 0.08, z0, lx2 + j * w * 0.09, z0 + bh * 0.05, scuro, passo)
            Next

            RiempiSegmento(t, cx - w * 0.38, z0 + bh * 0.60, cx - w * 0.62, z0 + bh * 0.32,
                           w * 0.13, scuro, passo)
            RiempiSegmento(t, cx + w * 0.38, z0 + bh * 0.60, cx + w * 0.62, z0 + bh * 0.32,
                           w * 0.13, scuro, passo)
        End Sub

        Private Shared Sub DisegnaCacodemone(t As List(Of Tratto), cx As Double, h As Double, col As Integer, zbase As Double)
            Dim r = h * 0.30
            Dim cz = zbase + h * 0.55
            Dim passo = Math.Min(2.0, Math.Max(1.1, r * 0.025))

            RiempiCerchio(t, cx, cz, r, Scurisci(col, 0.48), passo)
            RiempiCerchio(t, cx, cz, r * 0.82, Scurisci(col, 0.68), passo)
            RiempiCerchio(t, cx, cz, r * 0.58, Scurisci(col, 0.90), passo)
            Segmento(t, cx - r, cz, cx + r, cz, Scurisci(col, 0.42))
            Segmento(t, cx, cz - r * 0.7, cx, cz + r * 0.7, Scurisci(col, 0.42))

            RiempiCerchio(t, cx, cz + r * 0.10, r * 0.34, &HFFE060, passo)
            RiempiCerchio(t, cx, cz + r * 0.10, r * 0.15, &H301010, passo)
            Segmento(t, cx, cz - r * 0.02, cx, cz + r * 0.22, &H301010)

            RiempiSegmento(t, cx - r * 0.60, cz + r * 0.80, cx - r * 1.15, cz + r * 1.40,
                           r * 0.18, col, passo)
            RiempiSegmento(t, cx + r * 0.60, cz + r * 0.80, cx + r * 1.15, cz + r * 1.40,
                           r * 0.18, col, passo)

            RiempiRettangolo(t, cx - r * 0.55, cz - r * 0.55, cx + r * 0.55, cz - r * 0.38,
                             &H301010, passo)
            For j = -2 To 2
                Segmento(t, cx + j * r * 0.20, cz - r * 0.55, cx + j * r * 0.20, cz - r * 0.40, &HF4F4F4)
            Next

            RiempiSegmento(t, cx - r * 0.45, cz - r * 0.80, cx - r * 0.20, cz - r * 1.55,
                           r * 0.16, &HFF7020, passo)
            RiempiSegmento(t, cx, cz - r * 0.80, cx, cz - r * 1.70, r * 0.18, &HFFB040, passo)
            RiempiSegmento(t, cx + r * 0.45, cz - r * 0.80, cx + r * 0.20, cz - r * 1.55,
                           r * 0.16, &HFF7020, passo)
        End Sub

        Private Shared Sub DisegnaParticella(t As List(Of Tratto), cx As Double, h As Double, p As Particella)
            Dim r = Math.Min(h * 0.04, 4.0)
            If r < 1.0 Then r = 1.0
            Dim cz = -h / 2.0 + h * p.Z

            Select Case p.Tipo
                Case 0  ' scintilla
                    Segmento(t, cx - r, cz, cx + r, cz, p.Colore)
                    Segmento(t, cx, cz - r, cx, cz + r, p.Colore)
                    For j = 0 To 3
                        Dim a = j * Math.PI / 2.0
                        Segmento(t, cx, cz, cx + Math.Cos(a) * r * 1.5, cz + Math.Sin(a) * r * 1.5, p.Colore)
                    Next
                Case 1  ' sparkle
                    For j = 0 To 4
                        Dim a = j * 2.0 * Math.PI / 5.0
                        Segmento(t, cx, cz, cx + Math.Cos(a) * r * 2.0, cz + Math.Sin(a) * r * 2.0, p.Colore)
                    Next
                    Poligono(t, cx, cz, r, p.Colore)
                Case 2  ' fumo
                    Dim gr = &H606060
                    Poligono(t, cx, cz, r * 1.5, Scurisci(gr, 0.7))
                    Poligono(t, cx, cz, r, Scurisci(gr, 0.85))
            End Select
        End Sub

        Private Shared Sub DisegnaAnima(t As List(Of Tratto), cx As Double, h As Double, col As Integer, zbase As Double)
            Dim r = h * 0.22
            Dim cz = zbase + h * 0.55
            Dim passo = Math.Min(2.0, Math.Max(1.1, r * 0.025))

            RiempiCerchio(t, cx, cz, r, Scurisci(col, 0.58), passo)
            RiempiCerchio(t, cx, cz, r * 0.72, Scurisci(col, 0.86), passo)
            RiempiCerchio(t, cx - r * 0.36, cz + r * 0.12, r * 0.17, &HFFE060, passo)
            RiempiCerchio(t, cx + r * 0.36, cz + r * 0.12, r * 0.17, &HFFE060, passo)
            RiempiRettangolo(t, cx - r * 0.40, cz - r * 0.48, cx + r * 0.40, cz - r * 0.28,
                             &H301010, passo)
            For j = -1 To 1
                Segmento(t, cx + j * r * 0.22, cz - r * 0.42, cx + j * r * 0.22, cz - r * 0.30, &HF4F4F4)
            Next

            RiempiSegmento(t, cx - r * 0.55, cz - r * 0.80, cx - r * 0.30, cz - r * 1.60,
                           r * 0.14, &HFF7020, passo)
            RiempiSegmento(t, cx, cz - r * 0.80, cx, cz - r * 1.85, r * 0.16, &HFFB040, passo)
            RiempiSegmento(t, cx + r * 0.55, cz - r * 0.80, cx + r * 0.30, cz - r * 1.60,
                           r * 0.14, &HFF7020, passo)
        End Sub

        Private Shared Sub DisegnaPalla(t As List(Of Tratto), cx As Double, h As Double, tipo As Integer)
            Dim col = &HFF8A2A
            If tipo = 1 Then col = &H60E060
            If tipo = 2 Then col = &H60A0FF
            Dim r = Math.Min(h * 0.16, 26.0)
            If r < 6.0 Then r = 6.0
            Poligono(t, cx, 0.0, r, col)
            Poligono(t, cx, 0.0, r * 0.55, &HFFF0A0)
        End Sub

        Private Shared Sub DisegnaColpo(t As List(Of Tratto), cx As Double, cz As Double, h As Double, tipo As Integer)
            Dim r = Math.Min(h * 0.09, 20.0)
            If r < 6.0 Then r = 6.0

            Select Case tipo
                Case 3
                    Dim col = &HFFB040
                    Segmento(t, cx, cz - r * 1.5, cx + r * 0.55, cz, col)
                    Segmento(t, cx + r * 0.55, cz, cx, cz + r * 1.5, col)
                    Segmento(t, cx, cz + r * 1.5, cx - r * 0.55, cz, col)
                    Segmento(t, cx - r * 0.55, cz, cx, cz - r * 1.5, col)
                    Segmento(t, cx, cz - r * 1.5, cx - r * 0.55, cz - r * 2.4, &HFF7020)
                    Segmento(t, cx, cz - r * 1.5, cx + r * 0.55, cz - r * 2.4, &HFF7020)
                Case 5
                    Poligono(t, cx, cz, r * 1.8, &H60FF60)
                    Poligono(t, cx, cz, r * 1.1, &HA0FFA0)
                    For j = 0 To 5
                        Dim a = j * Math.PI / 3.0
                        Segmento(t, cx + Math.Cos(a) * r * 1.8, cz + Math.Sin(a) * r * 1.8,
                                 cx + Math.Cos(a) * r * 2.8, cz + Math.Sin(a) * r * 2.8, &H60FF60)
                    Next
                Case Else
                    Poligono(t, cx, cz, r, &H60E0A0)
                    Poligono(t, cx, cz, r * 0.45, &HE0FFF0)
            End Select
        End Sub

        Private Shared Sub DisegnaEsplosione(t As List(Of Tratto), cx As Double, h As Double, b As Botto)
            Dim k = 1.0 - Math.Max(b.Tempo, 0.0) / 0.34
            Dim scala = If(b.Raggio < 0.30, 0.16, 0.30)
            Dim r = Math.Min(h * scala, 120.0) * (0.35 + k * 0.9)
            If r < 5.0 Then r = 5.0
            Dim cz = If(b.Raggio < 0.30, -h / 2.0 + h * 0.18, 0.0)
            Dim col = If(k < 0.45, &HFFFF80, &HFF7020)
            Poligono(t, cx, cz, r, col)
            Poligono(t, cx, cz, r * 0.62, &HFFFFFF)
            For j = 0 To 7
                Dim a = j * Math.PI / 4.0
                Segmento(t, cx + Math.Cos(a) * r * 0.70, cz + Math.Sin(a) * r * 0.70,
                         cx + Math.Cos(a) * r * 1.25, cz + Math.Sin(a) * r * 1.25, col)
            Next
        End Sub

        ' =====================================================================
        ' oggetti a terra
        ' =====================================================================

        Private Shared Sub Croce(t As List(Of Tratto), cx As Double, cz As Double, r As Double, col As Integer)
            Segmento(t, cx - r, cz, cx + r, cz, col)
            Segmento(t, cx, cz - r, cx, cz + r, col)
        End Sub

        Private Shared Sub DisegnaOggetto(t As List(Of Tratto), cx As Double, h As Double, tipo As TipoOggetto)
            Dim s = Dimensione(h)
            Select Case tipo
                Case TipoOggetto.Fucile, TipoOggetto.Mitragliatrice, TipoOggetto.Lanciarazzi,
                     TipoOggetto.FucilePlasma, TipoOggetto.Bfg
                    s = Clamp(s * 1.25, 24.0, 560.0)
            End Select
            Dim z0 = -h / 2.0

            Select Case tipo
                Case TipoOggetto.VitaBonus
                    Poligono(t, cx, z0 + s * 0.42, s * 0.16, &H80C0FF)
                    Segmento(t, cx - s * 0.10, z0 + s * 0.42, cx + s * 0.10, z0 + s * 0.42, &HFFFFFF)
                    Segmento(t, cx, z0 + s * 0.32, cx, z0 + s * 0.52, &HFFFFFF)
                Case TipoOggetto.Stimpack
                    Scatola3D(t, cx, z0, s * 0.70, s * 0.55, s * 0.30, &HE8E8E8)
                    Croce(t, cx, z0 + s * 0.27, s * 0.16, &HE03030)
                Case TipoOggetto.Medikit
                    Scatola3D(t, cx, z0, s * 1.05, s * 0.80, s * 0.35, &HF4F4F4)
                    Croce(t, cx, z0 + s * 0.40, s * 0.26, &HE03030)
                Case TipoOggetto.Anima
                    Dim cz = z0 + s * 0.55
                    Poligono(t, cx, cz, s * 0.42, &H4080FF)
                    Poligono(t, cx, cz, s * 0.30, &H80B0FF)
                    Segmento(t, cx - s * 0.14, cz + s * 0.10, cx - s * 0.04, cz + s * 0.10, &HFFFFFF)
                    Segmento(t, cx + s * 0.04, cz + s * 0.10, cx + s * 0.14, cz + s * 0.10, &HFFFFFF)
                    Segmento(t, cx - s * 0.16, cz - s * 0.16, cx + s * 0.16, cz - s * 0.16, &H204080)
                Case TipoOggetto.ArmaturaBonus
                    Poligono(t, cx, z0 + s * 0.45, s * 0.20, &H40C060)
                    Segmento(t, cx - s * 0.12, z0 + s * 0.47, cx + s * 0.12, z0 + s * 0.47, &H104020)
                Case TipoOggetto.ArmaturaVerde, TipoOggetto.ArmaturaBlu
                    Dim col = If(tipo = TipoOggetto.ArmaturaVerde, &H40C060, &H4080FF)
                    Scatola3D(t, cx, z0, s * 0.85, s * 0.85, s * 0.30, col)
                    Segmento(t, cx - s * 0.55, z0 + s * 0.80, cx - s * 0.28, z0 + s * 0.92, col)
                    Segmento(t, cx + s * 0.55, z0 + s * 0.80, cx + s * 0.28, z0 + s * 0.92, col)
                    Segmento(t, cx - s * 0.18, z0 + s * 0.86, cx + s * 0.18, z0 + s * 0.86, Scurisci(col, 0.55))
                Case TipoOggetto.Clip
                    Scatola3D(t, cx, z0, s * 0.55, s * 0.38, s * 0.22, &H909090)
                    For j = -1 To 1
                        Segmento(t, cx + j * s * 0.15, z0 + s * 0.38, cx + j * s * 0.15, z0 + s * 0.52, &HE8C040)
                    Next
                Case TipoOggetto.ScatolaProiettili
                    Scatola3D(t, cx, z0, s * 0.95, s * 0.55, s * 0.30, &H808878)
                    For j = -1 To 2
                        Segmento(t, cx + (j - 0.5) * s * 0.18, z0 + s * 0.55, cx + (j - 0.5) * s * 0.18, z0 + s * 0.70, &HE8C040)
                    Next
                Case TipoOggetto.Cartucce
                    Scatola3D(t, cx, z0, s * 0.55, s * 0.42, s * 0.20, &HD04838)
                    For j = -1 To 1
                        Segmento(t, cx + j * s * 0.14, z0 + s * 0.30, cx + j * s * 0.14, z0 + s * 0.48, &HF0C040)
                    Next
                Case TipoOggetto.ScatolaCartucce
                    Scatola3D(t, cx, z0, s * 0.95, s * 0.55, s * 0.28, &HD04838)
                    For j = -1 To 2
                        Segmento(t, cx + (j - 0.5) * s * 0.16, z0 + s * 0.42, cx + (j - 0.5) * s * 0.16, z0 + s * 0.58, &HF0C040)
                    Next
                Case TipoOggetto.Razzo
                    Dim cz = z0 + s * 0.12
                    Segmento(t, cx - s * 0.10, cz, cx - s * 0.10, cz + s * 0.55, &HC8C8C8)
                    Segmento(t, cx + s * 0.10, cz, cx + s * 0.10, cz + s * 0.55, &HC8C8C8)
                    Segmento(t, cx - s * 0.10, cz + s * 0.55, cx, cz + s * 0.78, &HE04030)
                    Segmento(t, cx + s * 0.10, cz + s * 0.55, cx, cz + s * 0.78, &HE04030)
                    Segmento(t, cx - s * 0.10, cz, cx + s * 0.10, cz, &H808080)
                    Segmento(t, cx - s * 0.10, cz, cx - s * 0.22, cz - s * 0.06, &HE04030)
                    Segmento(t, cx + s * 0.10, cz, cx + s * 0.22, cz - s * 0.06, &HE04030)
                Case TipoOggetto.ScatolaRazzi
                    Scatola3D(t, cx, z0, s * 0.95, s * 0.50, s * 0.28, &H907040)
                    Segmento(t, cx - s * 0.22, z0 + s * 0.50, cx - s * 0.22, z0 + s * 0.78, &HC8C8C8)
                    Segmento(t, cx - s * 0.22, z0 + s * 0.78, cx - s * 0.14, z0 + s * 0.90, &HE04030)
                    Segmento(t, cx + s * 0.22, z0 + s * 0.50, cx + s * 0.22, z0 + s * 0.78, &HC8C8C8)
                    Segmento(t, cx + s * 0.22, z0 + s * 0.78, cx + s * 0.14, z0 + s * 0.90, &HE04030)
                Case TipoOggetto.Cellula
                    Scatola3D(t, cx, z0, s * 0.50, s * 0.68, s * 0.22, &H30A050)
                    Segmento(t, cx - s * 0.14, z0 + s * 0.68, cx - s * 0.14, z0 + s * 0.82, &HE8E8E8)
                    Segmento(t, cx + s * 0.14, z0 + s * 0.68, cx + s * 0.14, z0 + s * 0.82, &HE8E8E8)
                Case TipoOggetto.PaccoCellule
                    Scatola3D(t, cx, z0, s * 0.85, s * 0.75, s * 0.30, &H30A050)
                    Segmento(t, cx - s * 0.22, z0 + s * 0.75, cx - s * 0.22, z0 + s * 0.92, &HE8E8E8)
                    Segmento(t, cx + s * 0.22, z0 + s * 0.75, cx + s * 0.22, z0 + s * 0.92, &HE8E8E8)
                Case TipoOggetto.Zaino
                    Scatola3D(t, cx, z0, s * 0.75, s * 0.80, s * 0.30, &H806040)
                    Segmento(t, cx - s * 0.22, z0 + s * 0.20, cx - s * 0.22, z0 + s * 0.70, &H503820)
                    Segmento(t, cx + s * 0.22, z0 + s * 0.20, cx + s * 0.22, z0 + s * 0.70, &H503820)
                    Segmento(t, cx - s * 0.22, z0 + s * 0.44, cx + s * 0.22, z0 + s * 0.44, &H503820)
                Case TipoOggetto.Fucile
                    DisegnaArmaTerra(t, cx, z0, s, tipo)
                Case TipoOggetto.Mitragliatrice
                    DisegnaArmaTerra(t, cx, z0, s, tipo)
                Case TipoOggetto.Lanciarazzi
                    DisegnaArmaTerra(t, cx, z0, s, tipo)
                Case TipoOggetto.FucilePlasma
                    DisegnaArmaTerra(t, cx, z0, s, tipo)
                Case TipoOggetto.Bfg
                    DisegnaArmaTerra(t, cx, z0, s, tipo)
                Case TipoOggetto.ChiaveBlu, TipoOggetto.ChiaveRossa, TipoOggetto.ChiaveGialla
                    Dim col = If(tipo = TipoOggetto.ChiaveBlu, &H4080FF,
                                 If(tipo = TipoOggetto.ChiaveRossa, &HE04040, &HF0D040))
                    Dim z1 = z0 + s * 0.30, z2 = z0 + s * 0.68
                    Segmento(t, cx - s * 0.20, z1, cx + s * 0.20, z1, col)
                    Segmento(t, cx + s * 0.20, z1, cx + s * 0.20, z2, col)
                    Segmento(t, cx + s * 0.20, z2, cx - s * 0.20, z2, col)
                    Segmento(t, cx - s * 0.20, z2, cx - s * 0.20, z1, col)
                    Segmento(t, cx - s * 0.10, z0 + s * 0.49, cx + s * 0.10, z0 + s * 0.49, &HE8E8E8)
                    Segmento(t, cx - s * 0.10, z0 + s * 0.36, cx - s * 0.10, z0 + s * 0.46, col)
            End Select
        End Sub

        Private Shared Sub DisegnaArmaTerra(t As List(Of Tratto), cx As Double, z0 As Double,
                                            s As Double, tipo As TipoOggetto)
            Dim passo = Math.Max(0.8, Math.Min(3.0, s * 0.018))
            Dim scuro = &H202020
            Dim chiaro As Integer
            Dim medio As Integer
            Select Case tipo
                Case TipoOggetto.Fucile
                    chiaro = &HE0A048
                    medio = &H986030
                    ' Calcio, canne doppie, castello e grilletto.
                    RiempiSegmento(t, cx - s * 0.78, z0 + s * 0.31, cx + s * 0.62, z0 + s * 0.53,
                                   s * 0.24, scuro, passo)
                    RiempiSegmento(t, cx - s * 0.68, z0 + s * 0.34, cx + s * 0.56, z0 + s * 0.53,
                                   s * 0.12, chiaro, passo)
                    RiempiSegmento(t, cx - s * 0.58, z0 + s * 0.48, cx + s * 0.58, z0 + s * 0.66,
                                   s * 0.10, medio, passo)
                    RiempiRettangolo(t, cx - s * 0.10, z0 + s * 0.35, cx + s * 0.23, z0 + s * 0.62,
                                     chiaro, passo)
                    RiempiSegmento(t, cx + s * 0.05, z0 + s * 0.38, cx + s * 0.14, z0 + s * 0.19,
                                   s * 0.10, scuro, passo)
                    Segmento(t, cx - s * 0.67, z0 + s * 0.34, cx + s * 0.58, z0 + s * 0.53, &HFFF0B0)

                Case TipoOggetto.Mitragliatrice
                    chiaro = &HC8D0D8
                    medio = &H687888
                    ' Corpo squadrato con canna, caricatore e impugnatura pieni.
                    RiempiRettangolo(t, cx - s * 0.40, z0 + s * 0.30, cx + s * 0.38, z0 + s * 0.63,
                                     scuro, passo)
                    RiempiRettangolo(t, cx - s * 0.34, z0 + s * 0.35, cx + s * 0.31, z0 + s * 0.59,
                                     medio, passo)
                    RiempiRettangolo(t, cx + s * 0.30, z0 + s * 0.43, cx + s * 0.77, z0 + s * 0.57,
                                     scuro, passo)
                    RiempiRettangolo(t, cx + s * 0.36, z0 + s * 0.46, cx + s * 0.73, z0 + s * 0.54,
                                     chiaro, passo)
                    RiempiSegmento(t, cx - s * 0.08, z0 + s * 0.34, cx - s * 0.02, z0 + s * 0.08,
                                   s * 0.19, scuro, passo)
                    RiempiSegmento(t, cx + s * 0.19, z0 + s * 0.37, cx + s * 0.28, z0 + s * 0.12,
                                   s * 0.14, medio, passo)
                    Segmento(t, cx - s * 0.28, z0 + s * 0.55, cx + s * 0.24, z0 + s * 0.55, &HE8F0F8)

                Case TipoOggetto.Lanciarazzi
                    chiaro = &HA8B878
                    medio = &H607040
                    ' Tubo spesso e bocca scura ben visibile.
                    RiempiSegmento(t, cx - s * 0.70, z0 + s * 0.48, cx + s * 0.62, z0 + s * 0.48,
                                   s * 0.34, scuro, passo)
                    RiempiSegmento(t, cx - s * 0.63, z0 + s * 0.50, cx + s * 0.56, z0 + s * 0.50,
                                   s * 0.23, chiaro, passo)
                    RiempiRettangolo(t, cx - s * 0.12, z0 + s * 0.34, cx + s * 0.26, z0 + s * 0.65,
                                     medio, passo)
                    RiempiSegmento(t, cx - s * 0.04, z0 + s * 0.37, cx + s * 0.04, z0 + s * 0.15,
                                   s * 0.13, scuro, passo)
                    RiempiRettangolo(t, cx + s * 0.49, z0 + s * 0.35, cx + s * 0.67, z0 + s * 0.63,
                                     &H303030, passo)
                    Segmento(t, cx - s * 0.52, z0 + s * 0.57, cx + s * 0.43, z0 + s * 0.57, &HE0E8C0)

                Case TipoOggetto.FucilePlasma
                    chiaro = &H70C8FF
                    medio = &H3068A8
                    ' Carcassa blu, impugnatura e nucleo energetico ciano.
                    RiempiSegmento(t, cx - s * 0.60, z0 + s * 0.45, cx + s * 0.58, z0 + s * 0.53,
                                   s * 0.27, scuro, passo)
                    RiempiSegmento(t, cx - s * 0.54, z0 + s * 0.47, cx + s * 0.54, z0 + s * 0.53,
                                   s * 0.18, medio, passo)
                    RiempiRettangolo(t, cx - s * 0.20, z0 + s * 0.38, cx + s * 0.28, z0 + s * 0.62,
                                     chiaro, passo)
                    RiempiSegmento(t, cx - s * 0.02, z0 + s * 0.39, cx + s * 0.04, z0 + s * 0.17,
                                   s * 0.13, scuro, passo)
                    RiempiCerchio(t, cx + s * 0.49, z0 + s * 0.53, s * 0.11, &H80FFFF, passo)
                    Segmento(t, cx - s * 0.48, z0 + s * 0.57, cx + s * 0.35, z0 + s * 0.59, &HFFFFFF)

                Case TipoOggetto.Bfg
                    chiaro = &H70FF70
                    medio = &H308838
                    ' Carcassa voluminosa, bocca luminosa e impugnatura inferiore.
                    RiempiCerchio(t, cx, z0 + s * 0.57, s * 0.39, scuro, passo)
                    RiempiCerchio(t, cx, z0 + s * 0.59, s * 0.31, medio, passo)
                    RiempiCerchio(t, cx, z0 + s * 0.62, s * 0.19, chiaro, passo)
                    RiempiCerchio(t, cx, z0 + s * 0.62, s * 0.09, &HFFFFFF, passo)
                    RiempiRettangolo(t, cx - s * 0.15, z0 + s * 0.10, cx + s * 0.15, z0 + s * 0.30,
                                     scuro, passo)
                    RiempiRettangolo(t, cx - s * 0.09, z0 + s * 0.12, cx + s * 0.09, z0 + s * 0.29,
                                     medio, passo)
            End Select

            ' Ombra e profilo esterno separano la sagoma dal pavimento.
            Segmento(t, cx - s * 0.82, z0 + s * 0.06, cx + s * 0.82, z0 + s * 0.06, &H101010)
        End Sub

        ''' <summary>Dimensione a schermo di un oggetto a terra (grande e leggibile anche da lontano).</summary>
        Private Shared Function Dimensione(h As Double) As Double
            Dim s = h * 0.32
            ' Non fermare la crescita in prospettiva: con un tetto fisso il
            ' pickup sembrava rimpicciolire e spariva sotto il bordo inferiore.
            If s > 560.0 Then s = 560.0
            If s < 18.0 Then s = 18.0
            Return s
        End Function

        ''' <summary>Scatola in prospettiva: faccia frontale, faccia di fondo spostata e spigoli. Da' il volume.</summary>
        Private Shared Sub Scatola3D(t As List(Of Tratto), cx As Double, zb As Double,
                                     w As Double, ht As Double, prof As Double, col As Integer)
            Dim x1 = cx - w / 2.0, x2 = cx + w / 2.0
            Dim z1 = zb, z2 = zb + ht
            Dim ox = prof, oz = prof
            Dim scuro = Scurisci(col, 0.55)

            Segmento(t, x1, z1, x2, z1, col)
            Segmento(t, x2, z1, x2, z2, col)
            Segmento(t, x2, z2, x1, z2, col)
            Segmento(t, x1, z2, x1, z1, col)

            Segmento(t, x1 + ox, z1 + oz, x2 + ox, z1 + oz, scuro)
            Segmento(t, x2 + ox, z1 + oz, x2 + ox, z2 + oz, scuro)
            Segmento(t, x2 + ox, z2 + oz, x1 + ox, z2 + oz, scuro)
            Segmento(t, x1 + ox, z2 + oz, x1 + ox, z1 + oz, scuro)

            Segmento(t, x1, z1, x1 + ox, z1 + oz, scuro)
            Segmento(t, x2, z1, x2 + ox, z1 + oz, scuro)
            Segmento(t, x2, z2, x2 + ox, z2 + oz, scuro)
            Segmento(t, x1, z2, x1 + ox, z2 + oz, scuro)
        End Sub

        Private Shared Function Scurisci(col As Integer, k As Double) As Integer
            Dim r = CInt(Clamp(((col >> 16) And &HFF) * k, 0.0, 255.0))
            Dim g = CInt(Clamp(((col >> 8) And &HFF) * k, 0.0, 255.0))
            Dim b = CInt(Clamp((col And &HFF) * k, 0.0, 255.0))
            Return (r << 16) Or (g << 8) Or b
        End Function

        Private Shared Sub Poligono(t As List(Of Tratto), cx As Double, cz As Double, r As Double, col As Integer)
            Const n As Integer = 6
            For i = 0 To n - 1
                Dim a1 = i * 2.0 * Math.PI / n
                Dim a2 = (i + 1) * 2.0 * Math.PI / n
                Segmento(t, cx + Math.Cos(a1) * r, cz + Math.Sin(a1) * r,
                         cx + Math.Cos(a2) * r, cz + Math.Sin(a2) * r, col)
            Next
        End Sub

        Private Shared Sub RiempiRettangolo(t As List(Of Tratto), x1 As Double, z1 As Double,
                                            x2 As Double, z2 As Double, col As Integer, passo As Double)
            Dim xa = Math.Min(x1, x2), xb = Math.Max(x1, x2)
            Dim za = Math.Min(z1, z2), zb = Math.Max(z1, z2)
            Dim z = za
            While z <= zb
                Segmento(t, xa, z, xb, z, col)
                z += passo
            End While
            Segmento(t, xa, za, xb, za, col)
            Segmento(t, xa, zb, xb, zb, col)
            Segmento(t, xa, za, xa, zb, col)
            Segmento(t, xb, za, xb, zb, col)
        End Sub

        Private Shared Sub RiempiTrapezio(t As List(Of Tratto), cx As Double, z1 As Double, z2 As Double,
                                          h1 As Double, h2 As Double, col As Integer, passo As Double)
            Dim za = Math.Min(z1, z2), zb = Math.Max(z1, z2)
            Dim dz = z2 - z1
            Dim z = za
            While z <= zb
                Dim f = If(Math.Abs(dz) < 0.0001, 0.0, (z - z1) / dz)
                Dim hw = h1 + (h2 - h1) * f
                Segmento(t, cx - hw, z, cx + hw, z, col)
                z += passo
            End While
            Segmento(t, cx - h1, z1, cx + h1, z1, col)
            Segmento(t, cx - h2, z2, cx + h2, z2, col)
            Segmento(t, cx - h1, z1, cx - h2, z2, col)
            Segmento(t, cx + h1, z1, cx + h2, z2, col)
        End Sub

        Private Shared Sub RiempiSegmento(t As List(Of Tratto), x1 As Double, z1 As Double,
                                          x2 As Double, z2 As Double, spessore As Double,
                                          col As Integer, passo As Double)
            Dim dx = x2 - x1, dz = z2 - z1
            Dim ln = Math.Sqrt(dx * dx + dz * dz)
            If ln < 0.0001 Then Return
            Dim px = -dz / ln * spessore * 0.5
            Dim pz = dx / ln * spessore * 0.5
            Dim off = -spessore * 0.5
            While off <= spessore * 0.5
                Dim ox = -dz / ln * off
                Dim oz = dx / ln * off
                Segmento(t, x1 + ox, z1 + oz, x2 + ox, z2 + oz, col)
                off += passo
            End While
            Segmento(t, x1 - px, z1 - pz, x2 - px, z2 - pz, col)
            Segmento(t, x1 + px, z1 + pz, x2 + px, z2 + pz, col)
        End Sub

        Private Shared Sub RiempiCerchio(t As List(Of Tratto), cx As Double, cz As Double,
                                         r As Double, col As Integer, passo As Double)
            Dim z = cz - r
            While z <= cz + r
                Dim hw = Math.Sqrt(Math.Max(r * r - (z - cz) * (z - cz), 0.0))
                Segmento(t, cx - hw, z, cx + hw, z, col)
                z += passo
            End While
            Poligono(t, cx, cz, r, col)
        End Sub

        ' =====================================================================
        ' HUD in stile Doom
        ' =====================================================================

        Private Sub DisegnaHud(t As List(Of Tratto))
            Dim sb = -SH / 2.0
            Dim top = sb + 112.0

            Dim z = sb
            While z < top
                Segmento(t, -SW / 2.0, z, SW / 2.0, z, &H161210)
                z += 4.0
            End While
            Segmento(t, -SW / 2.0, top, SW / 2.0, top, &H806848)
            Segmento(t, -SW / 2.0, top - 3.0, SW / 2.0, top - 3.0, &H503C28)

            ' vita
            Testo(t, -SW / 2.0 + 24.0, -344.0, "VITA", &HCCB0A0, 3.0)
            Testo(t, -SW / 2.0 + 24.0, -364.0, CInt(Math.Ceiling(Salute)).ToString(), &HE85040, 7.0)

            ' armatura
            Dim colArm = If(_armaturaBlu, &H60A0FF, &H40E060)
            Testo(t, -600.0, -344.0, "ARMATURA", &HCCB0A0, 3.0)
            Testo(t, -600.0, -364.0, CInt(Math.Ceiling(Armatura)).ToString(), colArm, 7.0)

            ' faccia
            DisegnaFaccia(t, 0.0, -386.0)

            ' munizioni dell'arma in uso
            Testo(t, 260.0, -344.0, "MUNIZIONI", &HCCB0A0, 3.0)
            Testo(t, 260.0, -364.0, MunizioniArma(Arma).ToString(), &HE8C040, 7.0)
            Testo(t, 260.0, -412.0, NomeArma, &HD8D0C0, 2.6)

            ' chiavi
            Testo(t, 560.0, -344.0, "CHIAVI", &HCCB0A0, 3.0)
            DisegnaChiave(t, 566.0, -392.0, ChiaveBlu, &H4080FF)
            DisegnaChiave(t, 628.0, -392.0, ChiaveRossa, &HE04040)
            DisegnaChiave(t, 690.0, -392.0, ChiaveGialla, &HF0D040)

            ' segreti
            Testo(t, 560.0, -436.0, "SEGRETI " & SegretiTrovati.ToString() & "/" & SegretiTotali.ToString(),
                  &H9AA0A8, 2.2)

            ' mirino
            Segmento(t, -13.0, 0.0, 13.0, 0.0, &HCCCCCC)
            Segmento(t, 0.0, -13.0, 0.0, 13.0, &HCCCCCC)

            If _segno > 0.0 Then
                Segmento(t, -11.0, -11.0, -5.0, -5.0, &HFF6040)
                Segmento(t, 11.0, -11.0, 5.0, -5.0, &HFF6040)
                Segmento(t, -11.0, 11.0, -5.0, 5.0, &HFF6040)
                Segmento(t, 11.0, 11.0, 5.0, 5.0, &HFF6040)
            End If
        End Sub

        Private Sub DisegnaFaccia(t As List(Of Tratto), cx As Double, cz As Double)
            Dim cornice = &H6A5A44
            Segmento(t, cx - 44.0, cz - 42.0, cx + 44.0, cz - 42.0, cornice)
            Segmento(t, cx + 44.0, cz - 42.0, cx + 44.0, cz + 42.0, cornice)
            Segmento(t, cx + 44.0, cz + 42.0, cx - 44.0, cz + 42.0, cornice)
            Segmento(t, cx - 44.0, cz + 42.0, cx - 44.0, cz - 42.0, cornice)

            Dim vivo = Stato <> StatoDoom.Perso AndAlso Salute > 0.0
            Dim pelle = If(vivo, &HE0B080, &H806860)
            Dim r = 30.0

            Dim x0 = cx + r
            Dim z0 = cz
            For i = 1 To 8
                Dim a = i * Math.PI / 4.0
                Dim x1 = cx + Math.Cos(a) * r
                Dim z1 = cz + Math.Sin(a) * r * 1.05
                Segmento(t, x0, z0, x1, z1, pelle)
                x0 = x1
                z0 = z1
            Next

            Dim sguardo = _strafe * 3.5
            If vivo Then
                Dim occhiCol = &H202020
                If Salute < 35.0 Then occhiCol = &HE03030
                Segmento(t, cx - 14.0 + sguardo, cz + 7.0, cx - 5.0 + sguardo, cz + 7.0, occhiCol)
                Segmento(t, cx + 5.0 + sguardo, cz + 7.0, cx + 14.0 + sguardo, cz + 7.0, occhiCol)
                Segmento(t, cx - 10.0 + sguardo, cz + 7.0, cx - 10.0 + sguardo, cz + 10.0, occhiCol)
                Segmento(t, cx + 10.0 + sguardo, cz + 7.0, cx + 10.0 + sguardo, cz + 10.0, occhiCol)

                Dim bocca = &H603020
                If Salute > 60.0 Then
                    Segmento(t, cx - 9.0, cz - 14.0, cx, cz - 17.0, bocca)
                    Segmento(t, cx, cz - 17.0, cx + 9.0, cz - 14.0, bocca)
                ElseIf Salute > 30.0 Then
                    Segmento(t, cx - 10.0, cz - 14.0, cx + 10.0, cz - 14.0, bocca)
                    For j = -1 To 1
                        Segmento(t, cx + j * 5.0, cz - 14.0, cx + j * 5.0, cz - 10.0, &HF4F4F4)
                    Next
                Else
                    Segmento(t, cx - 10.0, cz - 17.0, cx + 10.0, cz - 17.0, bocca)
                    Segmento(t, cx + 10.0, cz - 17.0, cx + 10.0, cz - 9.0, bocca)
                    Segmento(t, cx + 10.0, cz - 9.0, cx - 10.0, cz - 9.0, bocca)
                    Segmento(t, cx - 10.0, cz - 9.0, cx - 10.0, cz - 17.0, bocca)
                End If

                If Salute < 45.0 Then
                    Segmento(t, cx - 20.0, cz + 24.0, cx - 13.0, cz + 15.0, &HE03030)
                    Segmento(t, cx + 18.0, cz + 22.0, cx + 12.0, cz + 12.0, &HE03030)
                End If
                If Salute < 20.0 Then
                    Segmento(t, cx - 22.0, cz + 10.0, cx - 15.0, cz + 4.0, &HE03030)
                    Segmento(t, cx + 20.0, cz + 8.0, cx + 14.0, cz + 1.0, &HE03030)
                End If
            Else
                Segmento(t, cx - 14.0, cz + 4.0, cx - 5.0, cz + 12.0, &H202020)
                Segmento(t, cx - 14.0, cz + 12.0, cx - 5.0, cz + 4.0, &H202020)
                Segmento(t, cx + 5.0, cz + 4.0, cx + 14.0, cz + 12.0, &H202020)
                Segmento(t, cx + 5.0, cz + 12.0, cx + 14.0, cz + 4.0, &H202020)
                Segmento(t, cx - 9.0, cz - 10.0, cx + 9.0, cz - 10.0, &H301010)
                Segmento(t, cx - 9.0, cz - 10.0, cx - 9.0, cz - 18.0, &H301010)
                Segmento(t, cx + 9.0, cz - 10.0, cx + 9.0, cz - 18.0, &H301010)
            End If
        End Sub

        Private Sub DisegnaChiave(t As List(Of Tratto), cx As Double, cz As Double, posseduta As Boolean, col As Integer)
            Dim c = If(posseduta, col, &H3A3028)
            Dim w = 14.0, h = 22.0
            Segmento(t, cx - w, cz + h, cx + w, cz + h, c)
            Segmento(t, cx + w, cz + h, cx + w, cz - h, c)
            Segmento(t, cx + w, cz - h, cx - w, cz - h, c)
            Segmento(t, cx - w, cz - h, cx - w, cz + h, c)
            Segmento(t, cx - w * 0.55, cz + h * 0.25, cx + w * 0.55, cz + h * 0.25,
                     If(posseduta, &HE8E8E8, &H4A4038))
        End Sub

        ' =====================================================================
        ' testo a matrice di punti (font 3x5)
        ' =====================================================================

        Private Shared Sub Testo(t As List(Of Tratto), x0 As Double, z0 As Double, testo As String,
                                 colore As Integer, scala As Double)
            Dim x = x0
            For Each ch In testo.ToUpperInvariant()
                Dim g = Glifo(ch)
                If g IsNot Nothing Then
                    For r = 0 To g.Length - 1
                        Dim riga = g(r)
                        Dim c = 0
                        While c < riga.Length
                            If riga(c) = "#"c Then
                                Dim inizio = c
                                While c < riga.Length AndAlso riga(c) = "#"c
                                    c += 1
                                End While
                                Segmento(t, x + inizio * scala, z0 - r * scala,
                                         x + c * scala, z0 - r * scala, colore)
                            Else
                                c += 1
                            End If
                        End While
                    Next
                End If
                x += 4.0 * scala
            Next
        End Sub

        Private Shared Function LarghezzaTesto(testo As String, scala As Double) As Double
            Return Math.Max(0.0, testo.Length * 4.0 * scala - scala)
        End Function

        Private Shared Function Glifo(ch As Char) As String()
            Select Case ch
                Case "0"c : Return New String() {"###", "#.#", "#.#", "#.#", "###"}
                Case "1"c : Return New String() {".#.", "##.", ".#.", ".#.", "###"}
                Case "2"c : Return New String() {"###", "..#", "###", "#..", "###"}
                Case "3"c : Return New String() {"###", "..#", "###", "..#", "###"}
                Case "4"c : Return New String() {"#.#", "#.#", "###", "..#", "..#"}
                Case "5"c : Return New String() {"###", "#..", "###", "..#", "###"}
                Case "6"c : Return New String() {"###", "#..", "###", "#.#", "###"}
                Case "7"c : Return New String() {"###", "..#", "..#", "..#", "..#"}
                Case "8"c : Return New String() {"###", "#.#", "###", "#.#", "###"}
                Case "9"c : Return New String() {"###", "#.#", "###", "..#", "###"}
                Case "A"c : Return New String() {"###", "#.#", "###", "#.#", "#.#"}
                Case "B"c : Return New String() {"##.", "#.#", "##.", "#.#", "##."}
                Case "C"c : Return New String() {"###", "#..", "#..", "#..", "###"}
                Case "D"c : Return New String() {"##.", "#.#", "#.#", "#.#", "##."}
                Case "E"c : Return New String() {"###", "#..", "##.", "#..", "###"}
                Case "F"c : Return New String() {"###", "#..", "##.", "#..", "#.."}
                Case "G"c : Return New String() {"###", "#..", "#.#", "#.#", "###"}
                Case "H"c : Return New String() {"#.#", "#.#", "###", "#.#", "#.#"}
                Case "I"c : Return New String() {"###", ".#.", ".#.", ".#.", "###"}
                Case "J"c : Return New String() {"..#", "..#", "..#", "#.#", "###"}
                Case "K"c : Return New String() {"#.#", "#.#", "##.", "#.#", "#.#"}
                Case "L"c : Return New String() {"#..", "#..", "#..", "#..", "###"}
                Case "M"c : Return New String() {"#.#", "###", "###", "#.#", "#.#"}
                Case "N"c : Return New String() {"##.", "#.#", "#.#", "#.#", "#.#"}
                Case "O"c : Return New String() {"###", "#.#", "#.#", "#.#", "###"}
                Case "P"c : Return New String() {"###", "#.#", "###", "#..", "#.."}
                Case "Q"c : Return New String() {"###", "#.#", "#.#", "###", "..#"}
                Case "R"c : Return New String() {"###", "#.#", "##.", "#.#", "#.#"}
                Case "S"c : Return New String() {"###", "#..", "###", "..#", "###"}
                Case "T"c : Return New String() {"###", ".#.", ".#.", ".#.", ".#."}
                Case "U"c : Return New String() {"#.#", "#.#", "#.#", "#.#", "###"}
                Case "V"c : Return New String() {"#.#", "#.#", "#.#", "#.#", ".#."}
                Case "W"c : Return New String() {"#.#", "#.#", "###", "###", "#.#"}
                Case "X"c : Return New String() {"#.#", "#.#", ".#.", "#.#", "#.#"}
                Case "Y"c : Return New String() {"#.#", "#.#", ".#.", ".#.", ".#."}
                Case "Z"c : Return New String() {"###", "..#", ".#.", "#..", "###"}
                Case ":"c : Return New String() {"...", ".#.", "...", ".#.", "..."}
                Case "."c : Return New String() {"...", "...", "...", "...", ".#."}
                Case "-"c : Return New String() {"...", "...", "###", "...", "..."}
                Case "!"c : Return New String() {".#.", ".#.", ".#.", "...", ".#."}
                Case "/"c : Return New String() {"..#", "..#", ".#.", "#..", "#.."}
                Case "'"c : Return New String() {".#.", "...", "...", "...", "..."}
                Case Else : Return New String() {"...", "...", "...", "...", "..."}
            End Select
        End Function

        ' =====================================================================
        ' avvisi a schermo
        ' =====================================================================

        Private Sub DisegnaBanner(t As List(Of Tratto))
            Dim s = NomeLivello
            Dim scala = 9.0
            Dim w = LarghezzaTesto(s, scala)
            Testo(t, -w / 2.0, 244.0, s, &HFFD060, scala)

            Dim sotto = "LIVELLO " & Livello.ToString() & " DI " & TotaleLivelli.ToString()
            Dim scala2 = 4.0
            Dim w2 = LarghezzaTesto(sotto, scala2)
            Testo(t, -w2 / 2.0, 198.0, sotto, &HE8E8E8, scala2)
        End Sub

        Private Sub DisegnaMessaggio(t As List(Of Tratto))
            Dim scala = 4.5
            Testo(t, -SW / 2.0 + 24.0, SH / 2.0 - 30.0, _messaggio, &HE03030, scala)
        End Sub

        Private Sub DisegnaBordo(t As List(Of Tratto), col As Integer)
            Dim m = 5.0
            Dim x1 = -SW / 2.0 + m, x2 = SW / 2.0 - m
            Dim z1 = -SH / 2.0 + m, z2 = SH / 2.0 - m
            Segmento(t, x1, z2, x2, z2, col)
            Segmento(t, x1, z1, x2, z1, col)
            Segmento(t, x1, z1, x1, z2, col)
            Segmento(t, x2, z1, x2, z2, col)

            Dim m2 = 10.0
            Dim xa = -SW / 2.0 + m2, xb = SW / 2.0 - m2
            Dim za = -SH / 2.0 + m2, zb = SH / 2.0 - m2
            Segmento(t, xa, zb, xb, zb, Scurisci(col, 0.55))
            Segmento(t, xa, za, xb, za, Scurisci(col, 0.55))
            Segmento(t, xa, za, xa, zb, Scurisci(col, 0.55))
            Segmento(t, xb, za, xb, zb, Scurisci(col, 0.55))
        End Sub

        Private Shared Sub Segmento(t As List(Of Tratto), x1 As Double, z1 As Double,
                                     x2 As Double, z2 As Double, colore As Integer)
            t.Add(New Tratto(New Vettore3(x1, 0.0, z1), New Vettore3(x2, 0.0, z2), colore))
        End Sub

    End Class

End Namespace
