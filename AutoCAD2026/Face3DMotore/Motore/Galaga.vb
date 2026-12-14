' Galaga.vb: Galaga in wireframe, costruito SOPRA lo stesso motore di Face3D.
' Riusa Vettore3, Tratto e l'interfaccia IDisegnatore: la logica del gioco e la generazione dei tratti vivono nel
' livello Motore (nessun riferimento a AutoCAD), mentre le linee le disegna chi implementa IDisegnatore (livello
' AutoCAD, la stessa classe Disegno usata dagli altri giochi, nel piano XY con Z = 0, vista Top).
' I nemici entrano in formazione con traiettorie curve, tengono la formazione ondeggiando, ogni tanto si staccano
' in picchiate verso il cannone sparando, poi rientrano dall'alto. Capi (boss) nella prima fila, ondate infinite.
' Livello Motore.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic

Namespace Face3D

    ''' <summary>Galaga wireframe: stato del gioco e calcolo del fotogramma (elenco di Tratto).</summary>
    Public NotInheritable Class Galaga

        ' --- campo di gioco (unita' di disegno, piano XY) ---
        Public Const XMax As Double = 620.0
        Public Const ZMin As Double = -420.0
        Public Const ZMax As Double = 420.0
        Private Const ZGiocatore As Double = -360.0

        ' --- formazione (40 nemici: 4 capi, 16 farfalle, 20 api) ---
        Private Const Colonne As Integer = 10
        Private Const Righe As Integer = 5
        Private Const TotaleNemici As Integer = 40
        Private Const PassoFormX As Double = 100.0
        Private Const PassoFormZ As Double = 68.0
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

        ' --- sprite a pixel ---
        Private Shared ReadOnly Ape0() As String = {
            "..##..##..", ".########.", "##########", "##.####.##",
            "##########", "..#.##.#..", ".#..##..#.", "#........#"
        }
        Private Shared ReadOnly Ape1() As String = {
            "..##..##..", ".########.", "##########", "##.####.##",
            "##########", ".#..##..#.", "#..#..#..#", ".........."
        }
        Private Shared ReadOnly Farfalla0() As String = {
            "...#...#...", "..#.#.#.#..", ".#########.", "##.#####.##",
            "###########", "#.#######.#", "..#.....#..", ".#.......#."
        }
        Private Shared ReadOnly Farfalla1() As String = {
            "...#...#...", "#..#.#.#..#", "#.#######.#", "###.###.###",
            ".#########.", "..#######..", ".#.......#.", "#.........#"
        }
        Private Shared ReadOnly CapoPattern() As String = {
            "....#####....", "..#########..", ".###########.", "####.###.####",
            "#############", "##.###.###.##", "#.#.......#.#", "...#.....#...",
            "..#.#...#.#.."
        }
        Private Shared ReadOnly CannonePattern() As String = {
            "......#......", ".....###.....", ".....###.....", ".###########.",
            "#############", "#############", ".##.......##."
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

        ' 13 tracciati d'ingresso originali (approssimati con curve di Bezier)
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

        Private _inputX As Double
        Private _ricarica As Double
        Private _attesaPicchiata As Double
        Private _fase As Double
        Private _esplosione As Double
        Private _espX As Double
        Private _espZ As Double
        Private _bonus As Boolean
        Private _bonusUccisi As Integer
        Private _prossimaVita As Integer
        Private ReadOnly _rnd As New Random()

        Public Property GiocatoreX As Double
        Public Property Punteggio As Integer
        Public Property Vite As Integer = 3
        Public Property Onda As Integer = 1
        Public Property Stato As StatoGioco = StatoGioco.InCorso

        Public Sub New()
            NuovaPartita()
        End Sub

        ''' <summary>Nemici di una formazione completa.</summary>
        Public ReadOnly Property Totale As Integer
            Get
                Return TotaleNemici
            End Get
        End Property

        ''' <summary>Vero se lo stage corrente e' uno stage bonus (3, 7, 11, ...).</summary>
        Public ReadOnly Property StageBonus As Boolean
            Get
                Return _bonus
            End Get
        End Property

        ''' <summary>Nemici ancora vivi (compresi quelli in ingresso).</summary>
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

        Public Sub MuoviSinistra()
            _inputX = -1.0
        End Sub

        Public Sub MuoviDestra()
            _inputX = 1.0
        End Sub

        Public Sub Ferma()
            _inputX = 0.0
        End Sub

        ''' <summary>Spara verso l'alto (fino a due pallini per volta).</summary>
        Public Sub Spara()
            If Stato <> StatoGioco.InCorso Then Return
            If _esplosione > 0.0 OrElse _ricarica > 0.0 Then Return
            If _palliniG.Count >= MaxPalliniG Then Return
            _palliniG.Add(New Pallino() With {.X = GiocatoreX, .Z = ZGiocatore + 34.0, .Vz = VelPallinoG})
            _ricarica = Ricarica
        End Sub

        ''' <summary>Ricomincia da capo (punteggio e vite azzerati).</summary>
        Public Sub NuovaPartita()
            Punteggio = 0
            Vite = 3
            Onda = 1
            _prossimaVita = 20000
            NuovaOndata()
        End Sub

        Private Sub NuovaOndata()
            _nemici.Clear()
            _palliniG.Clear()
            _palliniN.Clear()
            _esplosioni.Clear()
            GiocatoreX = 0.0
            _inputX = 0.0
            _ricarica = 0.0
            _esplosione = 0.0
            _bonusUccisi = 0
            _bonus = (Onda >= 3 AndAlso ((Onda - 3) Mod 4) = 0)
            Stato = StatoGioco.InCorso

            If _bonus Then
                PreparaBonus()
                _attesaPicchiata = 9999.0
            Else
                PreparaFormazione()
                _attesaPicchiata = 4.5
            End If
        End Sub

        Private Sub PreparaFormazione()
            Dim traccia = Ingressi((Onda - 1) Mod Ingressi.Length)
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

                    Dim i = _nemici.Count
                    Dim sx = (c - 4.5) * PassoFormX
                    Dim sz = ZFormTop - r * PassoFormZ
                    Dim lato = If(traccia.Lato = 0, If((i Mod 2) = 0, -1, 1), traccia.Lato)
                    Dim x0 = lato * (XMax + 70.0)
                    Dim z0 = -280.0 + traccia.Salita
                    _nemici.Add(New Nemico() With {
                        .X = x0, .Z = z0, .SlotX = sx, .SlotZ = sz, .Riga = r,
                        .Tipo = tipo, .Fase = FaseNemico.InIngresso, .T = 0.0,
                        .Durata = traccia.Durata + r * 0.04,
                        .X0 = x0, .Z0 = z0,
                        .CX = sx + lato * traccia.CurvaX, .CZ = traccia.CurvaZ,
                        .X1 = sx, .Z1 = sz,
                        .Ritardo = (i \ 8) * 0.85 + (i Mod 8) * 0.07,
                        .Capo = (tipo = TipoGalaga.Capo),
                        .Vita = If(tipo = TipoGalaga.Capo, 2, 1),
                        .Vivo = True})
                Next
            Next
        End Sub

        Private Sub PreparaBonus()
            Dim forma = ((Onda - 3) \ 4) Mod 8
            For i = 0 To TotaleNemici - 1
                Dim tipo As TipoGalaga = If(i Mod 10 = 0, TipoGalaga.Capo,
                                            If(i Mod 5 < 2, TipoGalaga.Goei, TipoGalaga.Zako))
                Dim lato = If(((i + forma) Mod 2) = 0, -1, 1)
                Dim x0 = lato * (XMax + 80.0)
                Dim z0 = ZMin + 60.0 + (i Mod 5) * 35.0
                Dim x1 = -lato * (XMax + 80.0)
                Dim z1 = ZMax - 80.0 - (i Mod 4) * 35.0
                Dim cx = lato * (XMax - 110.0 - forma * 25.0)
                Dim cz = If((forma Mod 2) = 0, ZMax - 40.0, ZMin + 80.0)
                _nemici.Add(New Nemico() With {
                    .X = x0, .Z = z0, .SlotX = x0, .SlotZ = z0, .Riga = 0,
                    .Tipo = tipo, .Fase = FaseNemico.InBonus, .T = 0.0, .Durata = 3.4,
                    .X0 = x0, .Z0 = z0, .CX = cx, .CZ = cz, .X1 = x1, .Z1 = z1,
                    .Ritardo = (i \ 8) * 0.55 + (i Mod 8) * 0.04,
                    .Capo = (tipo = TipoGalaga.Capo),
                    .Vita = If(tipo = TipoGalaga.Capo, 2, 1),
                    .Vivo = True})
            Next
        End Sub

        ' =====================================================================
        ' avanzamento
        ' =====================================================================

        ''' <summary>Fa avanzare il gioco di dt secondi.</summary>
        Public Sub Avanza(dt As Double)
            If _esplosione > 0.0 Then
                _esplosione -= dt
                If _esplosione < 0.0 Then _esplosione = 0.0
            End If
            _fase += dt
            If _ricarica > 0.0 Then
                _ricarica -= dt
                If _ricarica < 0.0 Then _ricarica = 0.0
            End If
            AggiornaEsplosioni(dt)
            If Stato <> StatoGioco.InCorso Then Return
            If _esplosione > 0.0 Then Return

            GiocatoreX += _inputX * VelGiocatore * dt
            If GiocatoreX > XMax - 70.0 Then GiocatoreX = XMax - 70.0
            If GiocatoreX < -XMax + 70.0 Then GiocatoreX = -XMax + 70.0

            If Not _bonus Then
                _attesaPicchiata -= dt
                If _attesaPicchiata <= 0.0 Then
                    LanciaPicchiate()
                    _attesaPicchiata = IntervalloPicchiata()
                End If
            End If

            AggiornaNemici(dt)
            MuoviPallini(dt)
            Collisioni()
        End Sub

        Private Function IntervalloPicchiata() As Double
            Dim t = 3.8 - 0.25 * (Onda - 1)
            If t < 1.2 Then t = 1.2
            Return t
        End Function

        Private Function Oscillazione() As Double
            Return Math.Sin(_fase * 1.6) * 7.0
        End Function

        Private Shared Function Bez(a As Double, b As Double, c As Double, t As Double) As Double
            Dim u = 1.0 - t
            Return u * u * a + 2.0 * u * t * b + t * t * c
        End Function

        Private Sub ApplicaTraiettoria(ByRef n As Nemico)
            n.X = Bez(n.X0, n.CX, n.X1, n.T)
            n.Z = Bez(n.Z0, n.CZ, n.Z1, n.T)
        End Sub

        Private Sub AggiornaNemici(dt As Double)
            For i = 0 To _nemici.Count - 1
                Dim n = _nemici(i)
                If Not n.Vivo Then Continue For

                Select Case n.Fase
                    Case FaseNemico.InIngresso
                        If n.Ritardo > 0.0 Then
                            n.Ritardo -= dt
                        Else
                            n.T += dt / n.Durata
                            If n.T >= 1.0 Then
                                n.T = 1.0
                                n.Fase = FaseNemico.InFormazione
                            End If
                            ApplicaTraiettoria(n)
                        End If
                    Case FaseNemico.InFormazione
                        n.X = n.SlotX + Oscillazione()
                        n.Z = n.SlotZ
                    Case FaseNemico.InPicchiata
                        n.T += dt / n.Durata
                        If Not n.SparoFatto AndAlso n.T > 0.5 Then
                            SparaNemico(n)
                            n.SparoFatto = True
                        End If
                        If n.T >= 1.0 Then
                            n.T = 0.0
                            n.Fase = FaseNemico.InRitorno
                            n.Durata = 1.1
                            n.X0 = n.SlotX
                            n.Z0 = ZMax + 60.0
                            n.CX = n.SlotX + 80.0
                            n.CZ = ZMax - 80.0
                            n.X1 = n.SlotX
                            n.Z1 = n.SlotZ
                        Else
                            ApplicaTraiettoria(n)
                        End If
                    Case FaseNemico.InRitorno
                        n.T += dt / n.Durata
                        If n.T >= 1.0 Then
                            n.T = 1.0
                            n.Fase = FaseNemico.InFormazione
                        End If
                        ApplicaTraiettoria(n)
                    Case FaseNemico.InBonus
                        If n.Ritardo > 0.0 Then
                            n.Ritardo -= dt
                        Else
                            n.T += dt / n.Durata
                            If n.T >= 1.0 Then
                                n.T = 1.0
                                n.Vivo = False
                            Else
                                ApplicaTraiettoria(n)
                            End If
                        End If
                End Select

                _nemici(i) = n

                If (n.Fase = FaseNemico.InPicchiata OrElse n.Fase = FaseNemico.InFormazione) AndAlso
                   n.Z < ZGiocatore + 44.0 AndAlso Math.Abs(n.X - GiocatoreX) < 36.0 Then
                    ColpitoGiocatore()
                End If
            Next
        End Sub

        Private Sub LanciaPicchiate()
            Dim candidati As New List(Of Integer)
            For i = 0 To _nemici.Count - 1
                If _nemici(i).Vivo AndAlso _nemici(i).Fase = FaseNemico.InFormazione Then
                    candidati.Add(i)
                End If
            Next
            If candidati.Count = 0 Then Return

            Dim quanti = 1 + Onda \ 2
            If quanti > 3 Then quanti = 3
            While quanti > 0 AndAlso candidati.Count > 0
                Dim k = _rnd.Next(candidati.Count)
                Dim idx = candidati(k)
                candidati.RemoveAt(k)
                Dim n = _nemici(idx)
                n.Fase = FaseNemico.InPicchiata
                n.T = 0.0
                n.SparoFatto = False
                n.X0 = n.X
                n.Z0 = n.Z
                n.X1 = GiocatoreX + (_rnd.NextDouble() - 0.5) * 280.0
                n.Z1 = ZMin - 80.0
                n.CX = (n.X0 + n.X1) * 0.5 + (_rnd.NextDouble() - 0.5) * 260.0
                n.CZ = ZFormTop - 140.0
                n.Durata = 2.0 + _rnd.NextDouble() * 0.6
                _nemici(idx) = n
                quanti -= 1
            End While
        End Sub

        Private Sub SparaNemico(n As Nemico)
            Dim dx = GiocatoreX - n.X
            Dim dz = ZGiocatore - n.Z
            Dim ang = Math.Atan2(dz, dx) + (_rnd.NextDouble() - 0.5) * 0.12
            _palliniN.Add(New Pallino() With {.X = n.X, .Z = n.Z,
                                              .Vx = Math.Cos(ang) * VelPallinoN, .Vz = Math.Sin(ang) * VelPallinoN})
        End Sub

        Private Sub MuoviPallini(dt As Double)
            Dim i = 0
            While i < _palliniG.Count
                Dim p = _palliniG(i)
                p.Z += p.Vz * dt
                If p.Z > ZMax + 40.0 Then
                    _palliniG.RemoveAt(i)
                Else
                    _palliniG(i) = p
                    i += 1
                End If
            End While

            Dim k = 0
            While k < _palliniN.Count
                Dim p = _palliniN(k)
                p.X += p.Vx * dt
                p.Z += p.Vz * dt
                If p.Z < ZMin - 40.0 OrElse p.Z > ZMax + 40.0 OrElse Math.Abs(p.X) > XMax + 40.0 Then
                    _palliniN.RemoveAt(k)
                Else
                    _palliniN(k) = p
                    k += 1
                End If
            End While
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

        ' =====================================================================
        ' collisioni
        ' =====================================================================

        Private Sub Collisioni()
            Dim i = 0
            While i < _palliniG.Count
                Dim p = _palliniG(i)
                Dim colpito = False
                For j = 0 To _nemici.Count - 1
                    Dim n = _nemici(j)
                    If n.Vivo AndAlso n.Ritardo <= 0.0 Then
                        If Math.Abs(p.X - n.X) < 38.0 AndAlso Math.Abs(p.Z - n.Z) < 34.0 Then
                            If n.Vita > 1 Then
                                n.Vita -= 1
                                n.SparoFatto = True
                                _nemici(j) = n
                                _esplosioni.Add(New Esplosione() With {.X = n.X, .Z = n.Z, .T = 0.22})
                            Else
                                n.Vivo = False
                                n.Ucciso = True
                                _nemici(j) = n
                                Punteggio += Punti(n)
                                If _bonus Then _bonusUccisi += 1
                                ControllaVitaExtra()
                                _esplosioni.Add(New Esplosione() With {.X = n.X, .Z = n.Z, .T = DurataBot})
                            End If
                            colpito = True
                            Exit For
                        End If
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
                    ColpitoGiocatore()
                    Return
                End If
                k += 1
            End While
        End Sub

        Private Sub ColpitoGiocatore()
            If _esplosione > 0.0 Then Return
            Vite -= 1
            If Vite <= 0 Then
                Vite = 0
                Stato = StatoGioco.Perso
            End If
            _esplosione = DurataEsplosione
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

        ' =====================================================================
        ' fotogramma (wireframe)
        ' =====================================================================

        ''' <summary>Il fotogramma corrente come elenco di tratti colorati (piano XY, Z = 0).</summary>
        Public Function Fotogramma() As List(Of Tratto)
            Dim t As New List(Of Tratto)

            AggiungiRettangolo(t, -XMax, ZMin, XMax, ZMax, &H1E3A5F)
            Segmento(t, -XMax, ZGiocatore - 30.0, XMax, ZGiocatore - 30.0, &H2E5E8E)

            Dim fr = If((CInt(_fase * 5.0) Mod 2) = 0, 0, 1)
            For Each n In _nemici
                If n.Vivo AndAlso n.Ritardo <= 0.0 Then DisegnaNemico(t, n, fr)
            Next

            For Each p In _palliniG
                Segmento(t, p.X, p.Z, p.X, p.Z + 30.0, &HFFFFFF)
            Next
            For Each p In _palliniN
                DisegnaPallinoNemico(t, p)
            Next

            For Each e In _esplosioni
                DisegnaEsplosione(t, e.X, e.Z, 1.0 - e.T / DurataBot, 30.0, 70.0)
            Next

            If _esplosione > 0.0 Then
                DisegnaEsplosione(t, _espX, _espZ, 1.0 - _esplosione / DurataEsplosione, 40.0, 110.0)
            Else
                DisegnaPixel(t, GiocatoreX, ZGiocatore + CannonePattern.Length * 5.0 / 2.0, 5.0, CannonePattern, &H44FF77)
            End If

            Return t
        End Function

        Private Shared Sub Segmento(t As List(Of Tratto), x1 As Double, z1 As Double, x2 As Double, z2 As Double, colore As Integer)
            t.Add(New Tratto(New Vettore3(x1, z1, 0.0), New Vettore3(x2, z2, 0.0), colore))
        End Sub

        Private Shared Sub AggiungiRettangolo(t As List(Of Tratto), x1 As Double, z1 As Double, x2 As Double, z2 As Double, colore As Integer)
            Segmento(t, x1, z1, x2, z1, colore)
            Segmento(t, x2, z1, x2, z2, colore)
            Segmento(t, x2, z2, x1, z2, colore)
            Segmento(t, x1, z2, x1, z1, colore)
        End Sub

        ''' <summary>Disegna uno sprite a pixel come sequenza di segmenti orizzontali (run di '#' per riga).</summary>
        Private Shared Sub DisegnaPixel(t As List(Of Tratto), cx As Double, czTop As Double,
                                        px As Double, pattern() As String, colore As Integer)
            For r = 0 To pattern.Length - 1
                Dim riga = pattern(r)
                Dim z = czTop - r * px
                Dim c = 0
                While c < riga.Length
                    If riga(c) = "#"c Then
                        Dim c0 = c
                        While c < riga.Length AndAlso riga(c) = "#"c
                            c += 1
                        End While
                        Dim x1 = cx + (c0 - riga.Length / 2.0) * px
                        Dim x2 = cx + (c - riga.Length / 2.0) * px
                        Segmento(t, x1, z, x2, z, colore)
                    Else
                        c += 1
                    End If
                End While
            Next
        End Sub

        Private Shared Sub DisegnaNemico(t As List(Of Tratto), n As Nemico, frame As Integer)
            Dim pat() As String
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
            DisegnaPixel(t, n.X, n.Z + pat.Length * 3.0, 6.0, pat, col)
        End Sub

        Private Shared Sub DisegnaPallinoNemico(t As List(Of Tratto), p As Pallino)
            Dim col = &HFF5555
            Segmento(t, p.X - 3.0, p.Z, p.X + 3.0, p.Z - 7.0, col)
            Segmento(t, p.X + 3.0, p.Z - 7.0, p.X - 3.0, p.Z - 14.0, col)
            Segmento(t, p.X - 3.0, p.Z - 14.0, p.X + 3.0, p.Z - 21.0, col)
        End Sub

        Private Shared Sub DisegnaEsplosione(t As List(Of Tratto), cx As Double, cz As Double,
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

            Const n As Integer = 10
            Dim rc = 6.0 + 20.0 * p
            For i = 0 To n - 1
                Dim a = Math.PI * 2.0 * i / n
                Dim lung = If(i Mod 2 = 0, raggio, raggio * 0.6)
                Segmento(t, cx + Math.Cos(a) * rc, cz + Math.Sin(a) * rc, cx + Math.Cos(a) * lung, cz + Math.Sin(a) * lung, col)
            Next
            Dim anello = 12.0 + raggioMax * 0.55 * p
            For i = 0 To n - 1
                Dim a1 = Math.PI * 2.0 * i / n
                Dim a2 = Math.PI * 2.0 * (i + 1) / n
                Segmento(t, cx + Math.Cos(a1) * anello, cz + Math.Sin(a1) * anello, cx + Math.Cos(a2) * anello, cz + Math.Sin(a2) * anello, col)
            Next
        End Sub

    End Class

End Namespace
