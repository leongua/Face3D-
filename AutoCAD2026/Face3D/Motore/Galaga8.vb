' Galaga8.vb: Galaga8 in wireframe HD con formazione classica e sprite compatti a colori.
' Versione HD con sprite arcade compatti, effetti particellari, esplosioni elaborate e sfondo stellare.
' Riusa Vettore3, Tratto e l'interfaccia IDisegnatore.
' Livello Motore.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic

Namespace Face3D

    ''' <summary>Galaga8 HD wireframe: formazione classica e sprite arcade compatti.</summary>
    Public NotInheritable Class Galaga8

        ' --- campo di gioco (unita' di disegno, piano XY) ---
        Public Const XMax As Double = 620.0
        Public Const ZMin As Double = -420.0
        Public Const ZMax As Double = 420.0
        Private Const ZGiocatore As Double = -360.0

        ' --- formazione (40 nemici: 4 capi, 16 farfalle, 20 api) ---
        Private Const Colonne As Integer = 10
        Private Const Righe As Integer = 5
        Private Const TotaleNemici As Integer = 40
        Private Const PassoFormX As Double = 110.0
        Private Const PassoFormZ As Double = 70.0
        Private Const ZFormTop As Double = 372.0
        Private Const MaxStage As Integer = 255

        ' --- velocita' (unita' al secondo) ---
        Private Const VelGiocatore As Double = 560.0
        Private Const VelPallinoG As Double = 850.0
        Private Const VelPallinoN As Double = 340.0
        Private Const MaxPalliniG As Integer = 2
        Private Const Ricarica As Double = 0.15
        Private Const DurataEsplosione As Double = 0.85
        Private Const DurataBot As Double = 0.5
        Private Const ScalaNemico As Double = 4.5
        Private Const ScalaNavicella As Double = 5.0

        ' --- sprite arcade compatti, disegnati con pixel wireframe ---
        Private Shared ReadOnly Ape0() As String = {
            "....##...##....", "...###...###...", "..###########..",
            ".###.#####.###.", "###############", ".##.#######.##.",
            "..##..###..##..", "...##..#..##...", "....#.....#....",
            ".....#...#....."
        }
        Private Shared ReadOnly Ape1() As String = {
            "..###.....###..", "...###...###...", ".#############.",
            "###.#######.###", "###############", "##..#######..##",
            "...##.###.##...", "..##...#...##..", "....##...##....",
            ".....#...#....."
        }
        Private Shared ReadOnly Farfalla0() As String = {
            "...##.....##...", "..####...####..", ".######.######.",
            "#######.#######", "###############", ".###.#####.###.",
            "..##..###..##..", "...##.###.##...", "....#.....#...."
        }
        Private Shared ReadOnly Farfalla1() As String = {
            "....##...##....", "...####.####...", "..######.######",
            ".#############.", "###############", "..##.#####.##..",
            ".###..###..###.", "..##...#...##..", "....#.....#...."
        }
        Private Shared ReadOnly CapoPattern() As String = {
            ".....#####.....", "...#########...", ".##.#######.##.",
            ".#############.", "##.#########.##", "###############",
            ".##.#######.##.", "..##.#####.##..", "...#..###..#...",
            "....##...##....", ".....#...#....."
        }
        Private Shared ReadOnly NavicellaPattern() As String = {
            ".......W.......", "......###......", ".....#####.....",
            "....##WWW##....", "...###WWW###...", "..###..C..###..",
            ".###...C...###.", "###...###...###", "##...#####...##",
            ".R#..#####..#R.", "..R...###...R.."
        }

        Private Enum TipoGalaga
            Zako
            Goei
            Capo
        End Enum

        Private Enum FaseNemico
            InIngresso
            InFormazione
            InPicchiata
            InRitorno
            InBonus
        End Enum

        Private Structure Nemico
            Public X As Double
            Public Z As Double
            Public SlotX As Double
            Public SlotZ As Double
            Public Riga As Integer
            Public Tipo As TipoGalaga
            Public Fase As FaseNemico
            Public T As Double
            Public Durata As Double
            Public X0 As Double
            Public Z0 As Double
            Public CX As Double
            Public CZ As Double
            Public X1 As Double
            Public Z1 As Double
            Public Salita As Double
            Public Ritardo As Double
            Public Capo As Boolean
            Public Vivo As Boolean
            Public Ucciso As Boolean
            Public Vita As Integer
            Public SparoFatto As Boolean
        End Structure

        Private Structure TracciaIngresso
            Public Lato As Integer
            Public CurvaX As Double
            Public CurvaZ As Double
            Public Salita As Double
            Public Durata As Double
        End Structure

        Private Structure Pallino
            Public X As Double
            Public Z As Double
            Public Vx As Double
            Public Vz As Double
        End Structure

        Private Structure Esplosione
            Public X As Double
            Public Z As Double
            Public T As Double
        End Structure

        Private Structure Stella
            Public X As Double
            Public Z As Double
            Public Brilla As Double
            Public Colore As Integer
        End Structure

        ' 13 tracciati d'ingresso originali
        Private Shared ReadOnly Ingressi() As TracciaIngresso = {
            New TracciaIngresso With {.Lato = 0, .CurvaX = 180.0, .CurvaZ = -120.0, .Salita = 0.0, .Durata = 1.50},
            New TracciaIngresso With {.Lato = -1, .CurvaX = 420.0, .CurvaZ = 120.0, .Salita = 40.0, .Durata = 1.70},
            New TracciaIngresso With {.Lato = 1, .CurvaX = 380.0, .CurvaZ = 260.0, .Salita = -30.0, .Durata = 1.80},
            New TracciaIngresso With {.Lato = 0, .CurvaX = 300.0, .CurvaZ = 360.0, .Salita = 80.0, .Durata = 1.95},
            New TracciaIngresso With {.Lato = -1, .CurvaX = 520.0, .CurvaZ = -60.0, .Salita = -60.0, .Durata = 1.65},
            New TracciaIngresso With {.Lato = 1, .CurvaX = 240.0, .CurvaZ = 380.0, .Salita = 120.0, .Durata = 2.05},
            New TracciaIngresso With {.Lato = 0, .CurvaX = 460.0, .CurvaZ = 60.0, .Salita = 0.0, .Durata = 1.55},
            New TracciaIngresso With {.Lato = -1, .CurvaX = 260.0, .CurvaZ = -180.0, .Salita = -100.0, .Durata = 1.40},
            New TracciaIngresso With {.Lato = 1, .CurvaX = 480.0, .CurvaZ = -120.0, .Salita = 60.0, .Durata = 1.85},
            New TracciaIngresso With {.Lato = 0, .CurvaX = 360.0, .CurvaZ = 220.0, .Salita = -40.0, .Durata = 1.75},
            New TracciaIngresso With {.Lato = -1, .CurvaX = 180.0, .CurvaZ = 300.0, .Salita = 100.0, .Durata = 2.00},
            New TracciaIngresso With {.Lato = 1, .CurvaX = 540.0, .CurvaZ = 40.0, .Salita = -80.0, .Durata = 1.60},
            New TracciaIngresso With {.Lato = 0, .CurvaX = 320.0, .CurvaZ = -200.0, .Salita = 20.0, .Durata = 1.45}
        }

        Private ReadOnly _nemici As New List(Of Nemico)
        Private ReadOnly _palliniG As New List(Of Pallino)
        Private ReadOnly _palliniN As New List(Of Pallino)
        Private ReadOnly _esplosioni As New List(Of Esplosione)
        Private ReadOnly _stelle As New List(Of Stella)
        Private ReadOnly _rnd As New Random()

        Private _giocatoreX As Double = 0.0
        Private _giocatoreVx As Double = 0.0
        Private _ricarica As Double = 0.0
        Private _esplosione As Double = 0.0
        Private _invulnerabile As Double = 0.0
        Private _espX As Double
        Private _espZ As Double
        Private _fase As Double = 0.0
        Private _bonus As Boolean = False
        Private _bonusUccisi As Integer = 0
        Private _prossimaVita As Integer = 20000

        Public Property Vite As Integer = 3
        Public Property Punteggio As Integer = 0
        Public Property Onda As Integer = 1
        Public Property Stato As StatoGioco = StatoGioco.InCorso

        Public ReadOnly Property GiocatoreX As Double
            Get
                Return _giocatoreX
            End Get
        End Property

        Public ReadOnly Property NemiciVivi As Integer
            Get
                Dim n = 0
                For Each e In _nemici
                    If e.Vivo Then n += 1
                Next
                Return n
            End Get
        End Property

        Public ReadOnly Property StageBonus As Boolean
            Get
                Return _bonus
            End Get
        End Property

        Public ReadOnly Property Totale As Integer
            Get
                Return TotaleNemici
            End Get
        End Property

        Public Sub New()
            NuovaPartita()
            GeneraStelle()
        End Sub

        Public Sub NuovaPartita()
            _giocatoreX = 0.0
            _giocatoreVx = 0.0
            _ricarica = 0.0
            _esplosione = 0.0
            _invulnerabile = 0.0
            _fase = 0.0
            _bonus = False
            _bonusUccisi = 0
            _prossimaVita = 20000
            Vite = 3
            Punteggio = 0
            Onda = 1
            Stato = StatoGioco.InCorso
            NuovaOndata()
        End Sub

        Private Sub NuovaOndata()
            _nemici.Clear()
            _palliniG.Clear()
            _palliniN.Clear()
            _esplosioni.Clear()
            _fase = 0.0
            _bonus = (Onda Mod 4 = 3)
            _bonusUccisi = 0

            Dim idxTraccia = 0
            Dim idxSlot = 0
            For r = 0 To Righe - 1
                For c = 0 To Colonne - 1
                    Dim tipo As TipoGalaga
                    Dim incluso As Boolean
                    Select Case r
                        Case 0
                            tipo = TipoGalaga.Capo
                            incluso = (c >= 3 AndAlso c <= 6)
                        Case 1, 2
                            tipo = TipoGalaga.Goei
                            incluso = (c >= 1 AndAlso c <= 8)
                        Case Else
                            tipo = TipoGalaga.Zako
                            incluso = True
                    End Select
                    If Not incluso Then Continue For

                    Dim tr = Ingressi(idxTraccia Mod Ingressi.Length)
                    Dim lato = If(tr.Lato = 0, If(idxSlot Mod 2 = 0, -1, 1), tr.Lato)
                    Dim x0 = lato * (XMax + 50.0)
                    Dim slotX = (c - (Colonne - 1) / 2.0) * PassoFormX
                    Dim slotZ = ZFormTop - r * PassoFormZ
                    Dim n As New Nemico With {
                        .X = x0,
                        .Z = ZMax + 100.0,
                        .SlotX = slotX,
                        .SlotZ = slotZ,
                        .Riga = r,
                        .Tipo = tipo,
                        .Fase = FaseNemico.InIngresso,
                        .T = 0.0,
                        .Durata = tr.Durata + r * 0.04,
                        .X0 = x0,
                        .Z0 = ZMax + 100.0,
                        .CX = tr.CurvaX,
                        .CZ = tr.CurvaZ,
                        .X1 = slotX,
                        .Z1 = slotZ,
                        .Salita = tr.Salita,
                        .Ritardo = (idxSlot \ 8) * 0.85 + (idxSlot Mod 8) * 0.07,
                        .Capo = (tipo = TipoGalaga.Capo),
                        .Vivo = True,
                        .Ucciso = False,
                        .Vita = If(tipo = TipoGalaga.Capo, 2, 1),
                        .SparoFatto = False
                    }
                    _nemici.Add(n)
                    idxTraccia += 1
                    idxSlot += 1
                Next
            Next
        End Sub

        Private Sub GeneraStelle()
            _stelle.Clear()
            For i = 0 To 99
                Dim s As New Stella With {
                    .X = _rnd.NextDouble() * (XMax * 2.0) - XMax,
                    .Z = _rnd.NextDouble() * (ZMax - ZMin) + ZMin,
                    .Brilla = _rnd.NextDouble(),
                    .Colore = If(_rnd.NextDouble() < 0.3, &HFFFFE0, If(_rnd.NextDouble() < 0.5, &HE0E0FF, &HFFFFFF))
                }
                _stelle.Add(s)
            Next
        End Sub

        Public Sub MuoviSinistra()
            _giocatoreVx = -1.0
        End Sub

        Public Sub MuoviDestra()
            _giocatoreVx = 1.0
        End Sub

        Public Sub Ferma()
            _giocatoreVx = 0.0
        End Sub

        Public Sub Spara()
            If Stato <> StatoGioco.InCorso OrElse _esplosione > 0.0 OrElse _ricarica > 0.0 Then Return
            If _palliniG.Count >= MaxPalliniG Then Return

            _palliniG.Add(New Pallino() With {
                .X = _giocatoreX,
                .Z = ZGiocatore + 20.0,
                .Vx = 0.0,
                .Vz = VelPallinoG
            })
            _ricarica = Ricarica
        End Sub

        Public Sub Avanza(dt As Double)
            If dt <= 0.0 Then Return
            If dt > 0.10 Then dt = 0.10

            _fase += dt
            If _ricarica > 0.0 Then _ricarica = Math.Max(_ricarica - dt, 0.0)
            If _esplosione > 0.0 Then _esplosione = Math.Max(_esplosione - dt, 0.0)
            If _invulnerabile > 0.0 Then _invulnerabile = Math.Max(_invulnerabile - dt, 0.0)
            AggiornaEsplosioni(dt)
            AggiornaStelle(dt)

            ' Lascia finire l'animazione dell'esplosione, ma non far proseguire
            ' nemici o proiettili dopo il Game Over.
            If Stato <> StatoGioco.InCorso Then Return

            If _esplosione <= 0.0 Then
                Dim dx = _giocatoreVx * VelGiocatore * dt
                _giocatoreX += dx
                If _giocatoreX < -XMax + 50.0 Then _giocatoreX = -XMax + 50.0
                If _giocatoreX > XMax - 50.0 Then _giocatoreX = XMax - 50.0
            End If

            MuoviNemici(dt)
            If Stato <> StatoGioco.InCorso Then Return
            MuoviPallini(dt)
        End Sub

        Private Sub AggiornaStelle(dt As Double)
            For i = 0 To _stelle.Count - 1
                Dim s = _stelle(i)
                s.Brilla = 0.5 + 0.5 * Math.Sin(_fase * 3.0 + s.X * 0.01)
                _stelle(i) = s
            Next
        End Sub

        Private Sub AggiornaEsplosioni(dt As Double)
            Dim i = 0
            While i < _esplosioni.Count
                Dim e = _esplosioni(i)
                e.T -= dt
                If e.T <= 0.0 Then
                    _esplosioni.RemoveAt(i)
                Else
                    _esplosioni(i) = e
                    i += 1
                End If
            End While
        End Sub

        Private Sub MuoviNemici(dt As Double)
            For i = 0 To _nemici.Count - 1
                Dim n = _nemici(i)
                If n.Ritardo > 0.0 Then
                    n.Ritardo -= dt
                    _nemici(i) = n
                    Continue For
                End If
                If Not n.Vivo Then Continue For

                n.T += dt
                Dim t = Math.Min(n.T / n.Durata, 1.0)

                Select Case n.Fase
                    Case FaseNemico.InIngresso
                        Dim tx = (1.0 - t) * (1.0 - t) * n.X0 + 2.0 * t * (1.0 - t) * (n.X0 + n.CX) + t * t * n.X1
                        Dim tz = (1.0 - t) * (1.0 - t) * n.Z0 + 2.0 * t * (1.0 - t) * (n.Z0 + n.CZ) +
                                 t * t * n.Z1 + Math.Sin(t * Math.PI) * n.Salita
                        n.X = tx
                        n.Z = tz
                        If t >= 1.0 Then
                            n.Fase = FaseNemico.InFormazione
                            n.T = 0.0
                        End If

                    Case FaseNemico.InFormazione
                        Dim onda = Math.Sin(_fase * 2.0 + n.Riga * 0.5) * 8.0
                        n.X = n.SlotX + onda
                        n.Z = n.SlotZ
                        n.T += dt

                        Dim probPicchiata = If(n.Capo, 0.004, 0.002)
                        Dim maxPicchiate As Integer = 1 + CInt(Math.Truncate(CDbl(Onda) / 2.0))
                        If maxPicchiate > 3 Then maxPicchiate = 3
                        If Not _bonus AndAlso NumeroPicchiateInCorso() < maxPicchiate AndAlso
                           _rnd.NextDouble() < probPicchiata Then
                            n.Fase = FaseNemico.InPicchiata
                            n.T = 0.0
                            n.Durata = 2.0 + _rnd.NextDouble() * 1.5
                            n.X0 = n.X
                            n.Z0 = n.Z
                            n.CX = _giocatoreX
                            n.CZ = ZGiocatore
                        End If

                    Case FaseNemico.InPicchiata
                        Dim tP = Math.Min(n.T / n.Durata, 1.0)
                        Dim tx = (1.0 - tP) * n.X0 + tP * n.CX
                        Dim tz = (1.0 - tP) * n.Z0 + tP * n.CZ + Math.Sin(tP * Math.PI) * 100.0
                        n.X = tx
                        n.Z = tz

                        If Math.Abs(n.X - _giocatoreX) < 38.0 AndAlso
                           n.Z < ZGiocatore + 40.0 AndAlso n.Z > ZGiocatore - 30.0 Then
                            ColpitoGiocatore()
                        End If

                        If n.T > 0.5 AndAlso Not n.SparoFatto AndAlso Not _bonus Then
                            Dim miraX = _giocatoreX - n.X
                            Dim miraZ = ZGiocatore - n.Z
                            Dim lunghezzaMira = Math.Sqrt(miraX * miraX + miraZ * miraZ)
                            If lunghezzaMira < 0.001 Then lunghezzaMira = 1.0
                            _palliniN.Add(New Pallino() With {
                                .X = n.X,
                                .Z = n.Z - 10.0,
                                .Vx = miraX / lunghezzaMira * VelPallinoN,
                                .Vz = miraZ / lunghezzaMira * VelPallinoN
                            })
                            n.SparoFatto = True
                        End If

                        If tP >= 1.0 Then
                            n.Fase = FaseNemico.InRitorno
                            n.T = 0.0
                            n.Durata = 1.5
                            n.X0 = n.X
                            n.Z0 = n.Z
                        End If

                    Case FaseNemico.InRitorno
                        Dim tR = Math.Min(n.T / n.Durata, 1.0)
                        Dim tx = (1.0 - tR) * n.X0 + tR * n.SlotX
                        Dim tz = (1.0 - tR) * n.Z0 + tR * n.SlotZ - Math.Sin(tR * Math.PI) * 80.0
                        n.X = tx
                        n.Z = tz
                        n.SparoFatto = False

                        If tR >= 1.0 Then
                            n.Fase = FaseNemico.InFormazione
                            n.T = 0.0
                        End If
                End Select
                _nemici(i) = n
            Next
        End Sub

        Private Function NumeroPicchiateInCorso() As Integer
            Dim totale = 0
            For Each nemico In _nemici
                If nemico.Vivo AndAlso nemico.Fase = FaseNemico.InPicchiata Then totale += 1
            Next
            Return totale
        End Function

        Private Sub MuoviPallini(dt As Double)
            Dim i = 0
            While i < _palliniG.Count
                Dim p = _palliniG(i)
                p.Z += p.Vz * dt
                If p.Z > ZMax Then
                    _palliniG.RemoveAt(i)
                Else
                    _palliniG(i) = p
                    i += 1
                End If
            End While

            i = 0
            While i < _palliniN.Count
                Dim p = _palliniN(i)
                p.X += p.Vx * dt
                p.Z += p.Vz * dt
                If p.Z < ZMin OrElse Math.Abs(p.X) > XMax + 40.0 Then
                    _palliniN.RemoveAt(i)
                Else
                    _palliniN(i) = p
                    i += 1
                End If
            End While

            i = 0
            While i < _palliniG.Count
                Dim pg = _palliniG(i)
                Dim colpito = False
                For j = 0 To _nemici.Count - 1
                    Dim n = _nemici(j)
                    If Not n.Vivo OrElse n.Ritardo > 0.0 Then Continue For
                    Dim dx = pg.X - n.X
                    Dim dz = pg.Z - n.Z
                    If Math.Abs(dx) < 31.0 AndAlso Math.Abs(dz) < 24.0 Then
                        n.Vita -= 1
                        If n.Vita <= 0 Then
                            n.Vivo = False
                            n.Ucciso = True
                            _esplosioni.Add(New Esplosione() With {.X = n.X, .Z = n.Z, .T = DurataBot})
                            Punteggio += Punti(n)
                            If _bonus Then _bonusUccisi += 1
                            ControllaVitaExtra()
                        Else
                            n.Ucciso = False
                        End If
                        _nemici(j) = n
                        colpito = True
                        Exit For
                    End If
                Next
                If colpito Then
                    _palliniG.RemoveAt(i)
                Else
                    i += 1
                End If
            End While

            If NemiciVivi = 0 Then
                If _bonus Then
                    If _bonusUccisi >= TotaleNemici Then Punteggio += 10000
                Else
                    Punteggio += 300
                End If
                ControllaVitaExtra()
                Onda += 1
                If Onda > MaxStage Then Onda = 1
                NuovaOndata()
                Return
            End If

            Dim k = 0
            While k < _palliniN.Count
                Dim p = _palliniN(k)
                If Math.Abs(p.X - GiocatoreX) < 38.0 AndAlso p.Z < ZGiocatore + 40.0 AndAlso p.Z > ZGiocatore - 30.0 Then
                    _palliniN.RemoveAt(k)
                    ColpitoGiocatore()
                    Return
                End If
                k += 1
            End While
        End Sub

        Private Sub ColpitoGiocatore()
            If _esplosione > 0.0 OrElse _invulnerabile > 0.0 Then Return
            Vite -= 1
            If Vite <= 0 Then
                Vite = 0
                Stato = StatoGioco.Perso
            End If
            _esplosione = DurataEsplosione
            _invulnerabile = 1.8
            _espX = GiocatoreX
            _espZ = ZGiocatore
            _palliniG.Clear()
            _palliniN.Clear()
        End Sub

        Private Sub ControllaVitaExtra()
            While Punteggio >= _prossimaVita
                Vite += 1
                If _prossimaVita = 20000 Then
                    _prossimaVita = 70000
                Else
                    _prossimaVita += 70000
                End If
            End While
        End Sub

        Private Shared Function Punti(n As Nemico) As Integer
            Dim inPicchiata = (n.Fase = FaseNemico.InPicchiata)
            Select Case n.Tipo
                Case TipoGalaga.Capo
                    Return If(inPicchiata, 400, 150)
                Case TipoGalaga.Goei
                    Return If(inPicchiata, 160, 80)
                Case Else
                    Return If(inPicchiata, 100, 50)
            End Select
        End Function

        Public Function Fotogramma() As List(Of Tratto)
            Dim t As New List(Of Tratto)

            DisegnaSfondoStellare(t)

            AggiungiRettangolo(t, -XMax, ZMin, XMax, ZMax, &H1E3A5F)
            Segmento(t, -XMax, ZGiocatore - 30.0, XMax, ZGiocatore - 30.0, &H2E5E8E)

            Dim fr = If((CInt(_fase * 5.0) Mod 2) = 0, 0, 1)
            For Each n In _nemici
                If n.Vivo AndAlso n.Ritardo <= 0.0 Then DisegnaNemico(t, n, fr)
            Next

            For Each p In _palliniG
                DisegnaPallinoG(t, p)
            Next
            For Each p In _palliniN
                DisegnaPallinoN(t, p)
            Next

            For Each e In _esplosioni
                DisegnaEsplosione(t, e.X, e.Z, 1.0 - e.T / DurataBot, 40.0, 90.0)
            Next

            If _esplosione > 0.0 Then
                DisegnaEsplosione(t, _espX, _espZ, 1.0 - _esplosione / DurataEsplosione, 50.0, 100.0)
            Else
                If _invulnerabile <= 0.0 OrElse (CInt(_fase * 16.0) Mod 2) = 0 Then
                    DisegnaCannone(t)
                End If
                If _invulnerabile > 0.0 Then
                    Dim colScudo = If((CInt(_fase * 16.0) Mod 2) = 0, &H80D8FF, &H4080C0)
                    Poligono(t, GiocatoreX, ZGiocatore + 24.0, 39.0, colScudo)
                End If
            End If

            DisegnaHUD(t)
            Return t
        End Function

        Private Sub DisegnaSfondoStellare(t As List(Of Tratto))
            For Each s In _stelle
                Dim br = s.Brilla
                Dim r = 1.5 + br * 1.5
                Dim col = Scurisci(s.Colore, 0.5 + br * 0.5)
                Poligono(t, s.X, s.Z, r, col)
                If br > 0.7 Then
                    Poligono(t, s.X, s.Z, r * 0.4, &HFFFFFF)
                End If
            Next
        End Sub

        Private Sub DisegnaNemico(t As List(Of Tratto), n As Nemico, frame As Integer)
            Dim pat As String() = Nothing
            Dim col As Integer
            Select Case n.Tipo
                Case TipoGalaga.Capo
                    pat = CapoPattern
                    col = If(n.Vita > 1, &HFFD040, &HFF7040)
                Case TipoGalaga.Goei
                    pat = If(frame = 0, Farfalla0, Farfalla1)
                    col = &H8AD8FF
                Case Else
                    pat = If(frame = 0, Ape0, Ape1)
                    col = &HFF7898
            End Select
            DisegnaPixel(t, n.X, n.Z + pat.Length * ScalaNemico * 0.45,
                         ScalaNemico, pat, col)
        End Sub

        Private Sub DisegnaPallinoG(t As List(Of Tratto), p As Pallino)
            Dim col = &HFFFFFF
            For i = 1 To 3
                Dim r = 3.0 + i * 2.0
                Dim sc = Scurisci(col, 0.3 - i * 0.08)
                Poligono(t, p.X, p.Z, r, sc)
            Next
            Poligono(t, p.X, p.Z, 4.0, col)
        End Sub

        Private Sub DisegnaPallinoN(t As List(Of Tratto), p As Pallino)
            Dim col = &HFF5555
            Segmento(t, p.X - 4.0, p.Z, p.X + 4.0, p.Z - 10.0, col)
            Segmento(t, p.X + 4.0, p.Z - 10.0, p.X - 4.0, p.Z - 20.0, col)
            Segmento(t, p.X - 4.0, p.Z - 20.0, p.X + 4.0, p.Z - 30.0, col)
            Poligono(t, p.X, p.Z - 15.0, 6.0, Scurisci(col, 0.5))
        End Sub

        Private Sub DisegnaEsplosione(t As List(Of Tratto), cx As Double, cz As Double,
                                     p As Double, raggioBase As Double, raggioMax As Double)
            Dim raggio = raggioBase + raggioMax * p
            Dim col As Integer
            If p < 0.3 Then
                col = &HFFFFE0
            ElseIf p < 0.65 Then
                col = &HFFC040
            Else
                col = &HFF5030
            End If

            Const n As Integer = 12
            Dim rc = 8.0 + 25.0 * p
            For i = 0 To n - 1
                Dim a = Math.PI * 2.0 * i / n
                Dim lung = If(i Mod 2 = 0, raggio, raggio * 0.6)
                Segmento(t, cx + Math.Cos(a) * rc, cz + Math.Sin(a) * rc, cx + Math.Cos(a) * lung, cz + Math.Sin(a) * lung, col)
            Next
            Dim anello = 15.0 + raggioMax * 0.6 * p
            For i = 0 To n - 1
                Dim a1 = Math.PI * 2.0 * i / n
                Dim a2 = Math.PI * 2.0 * (i + 1) / n
                Segmento(t, cx + Math.Cos(a1) * anello, cz + Math.Sin(a1) * anello, cx + Math.Cos(a2) * anello, cz + Math.Sin(a2) * anello, col)
            Next
            For j = 0 To 7
                Dim ang = _rnd.NextDouble() * Math.PI * 2.0
                Dim dist = raggio * 0.8 * _rnd.NextDouble()
                Dim px = cx + Math.Cos(ang) * dist
                Dim pz = cz + Math.Sin(ang) * dist
                Poligono(t, px, pz, 3.0 * p, col)
            Next
        End Sub

        Private Sub DisegnaCannone(t As List(Of Tratto))
            DisegnaPixelNavicella(t, GiocatoreX,
                                  ZGiocatore + NavicellaPattern.Length * ScalaNavicella * 0.45,
                                  ScalaNavicella, NavicellaPattern)
        End Sub

        Private Sub DisegnaHUD(t As List(Of Tratto))
            Testo(t, -XMax + 20.0, ZMax - 30.0, "1UP", &HFF0000, 4.0)
            Testo(t, -XMax + 20.0, ZMax - 55.0, Vite.ToString(), &HFFFFFF, 4.0)
            Testo(t, XMax - 150.0, ZMax - 30.0, "SCORE " & Punteggio.ToString(), &HFFFFFF, 4.0)
            Testo(t, 0.0, ZMax - 30.0, "STAGE " & Onda.ToString(), &HFFFFFF, 4.0)
        End Sub

        Private Shared Sub AggiungiRettangolo(t As List(Of Tratto), x1 As Double, z1 As Double,
                                              x2 As Double, z2 As Double, col As Integer)
            Segmento(t, x1, z1, x2, z1, col)
            Segmento(t, x2, z1, x2, z2, col)
            Segmento(t, x2, z2, x1, z2, col)
            Segmento(t, x1, z2, x1, z1, col)
        End Sub

        Private Shared Sub Segmento(t As List(Of Tratto), x1 As Double, z1 As Double,
                                    x2 As Double, z2 As Double, col As Integer)
            ' GALAGA8 si gioca in vista Top: il secondo asse del campo va quindi su Y,
            ' non su Z (che richiederebbe la vista Front).
            t.Add(New Tratto(New Vettore3(x1, z1, 0.0), New Vettore3(x2, z2, 0.0), col))
        End Sub

        Private Shared Sub Poligono(t As List(Of Tratto), cx As Double, cz As Double, r As Double, col As Integer)
            Const n As Integer = 6
            For i = 0 To n - 1
                Dim a1 = i * 2.0 * Math.PI / n
                Dim a2 = (i + 1) * 2.0 * Math.PI / n
                Segmento(t, cx + Math.Cos(a1) * r, cz + Math.Sin(a1) * r,
                         cx + Math.Cos(a2) * r, cz + Math.Sin(a2) * r, col)
            Next
        End Sub

        Private Shared Sub DisegnaPixel(t As List(Of Tratto), cx As Double, czTop As Double,
                                       scala As Double, pat As String(), col As Integer)
            Dim passo = scala * 0.9
            Dim w = (pat(0).Length - 0.2) * passo

            For r = 0 To pat.Length - 1
                Dim riga = pat(r)
                Dim z = czTop - r * passo
                For c = 0 To riga.Length - 1
                    If riga(c) = "#"c Then
                        Dim x = cx - w / 2.0 + c * passo
                        RiempiRettangolo(t, x, z - passo, x + passo, z, col, passo * 0.8)
                    End If
                Next
            Next
        End Sub

        Private Shared Sub DisegnaPixelNavicella(t As List(Of Tratto), cx As Double, czTop As Double,
                                                 scala As Double, pat As String())
            Dim passo = scala * 0.9
            Dim larghezza = (pat(0).Length - 0.2) * passo
            For r = 0 To pat.Length - 1
                For c = 0 To pat(r).Length - 1
                    Dim colore As Integer
                    Select Case pat(r)(c)
                        Case "#"c : colore = &H40D8FF
                        Case "W"c : colore = &HFFFFFF
                        Case "C"c : colore = &HFFE060
                        Case "R"c : colore = &HFF6030
                        Case Else : Continue For
                    End Select
                    Dim x = cx - larghezza / 2.0 + c * passo
                    Dim z = czTop - r * passo
                    RiempiRettangolo(t, x, z - passo, x + passo, z, colore, passo * 0.8)
                Next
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
        End Sub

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
                Case " "c : Return New String() {"....", "....", "....", "....", "...."}
                Case Else : Return New String() {"....", "....", "....", "....", "...."}
            End Select
        End Function

        Private Shared Function Scurisci(col As Integer, k As Double) As Integer
            Dim r = CInt(((col >> 16) And &HFF) * k)
            Dim g = CInt(((col >> 8) And &HFF) * k)
            Dim b = CInt((col And &HFF) * k)
            If r > 255 Then r = 255
            If g > 255 Then g = 255
            If b > 255 Then b = 255
            Return (r << 16) Or (g << 8) Or b
        End Function

    End Class

End Namespace
