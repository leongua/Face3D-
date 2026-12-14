' Invasori.vb: Space Invaders in wireframe, costruito SOPRA lo stesso motore di Face3D.
' Riusa Vettore3, Tratto e l'interfaccia IDisegnatore: la logica del gioco e la generazione dei tratti vivono nel
' livello Motore (nessun riferimento a AutoCAD), mentre le linee le disegna chi implementa IDisegnatore (livello
' AutoCAD, la stessa classe Disegno usata dal volto, nel piano XY con Z = 0, vista Top).
' Versione "realistica": sprite a pixel autentici (squid/crab/octopus) con due fotogrammi, formazione 11x5 che
' avanza a scatti e accelera, 4 bunker distruttibili a blocchi, UFO bonus, proiettili animati ed esplosioni.
' Livello Motore.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic

Namespace Face3D

    ''' <summary>Lo stato di una partita.</summary>
    Public Enum StatoGioco
        InCorso
        Perso
        Vinto
    End Enum

    ''' <summary>Space Invaders wireframe: stato del gioco e calcolo del fotogramma (elenco di Tratto).</summary>
    Public NotInheritable Class Invasori

        ' --- campo di gioco (unita' di disegno, piano XY) ---
        Public Const XMax As Double = 620.0
        Public Const ZMin As Double = -420.0
        Public Const ZMax As Double = 420.0
        Private Const ZGiocatore As Double = -360.0

        ' --- formazione ---
        Private Const Colonne As Integer = 11
        Private Const Righe As Integer = 5
        Private Const PassoX As Double = 9.0
        Private Const PassoGiu As Double = 20.0

        ' --- velocita' (unita' al secondo) ---
        Private Const VelGiocatore As Double = 560.0
        Private Const VelPallinoGiocatore As Double = 820.0
        Private Const VelPallinoInvasore As Double = 330.0
        Private Const MaxPalliniGiocatore As Integer = 1
        Private Const MaxPalliniInvasori As Integer = 3
        Private Const DurataEsplosione As Double = 0.9
        Private Const SogliaVitaExtra As Integer = 1500

        ' --- bunker ---
        Private Const BunkerCols As Integer = 11
        Private Const BunkerRows As Integer = 5
        Private Const BunkerBlock As Double = 8.0

        ' --- sprite a pixel ---
        Private Shared ReadOnly Squid0() As String = {
            "...##...", "..####..", ".######.", "##.##.##",
            "########", "..#..#..", ".#.##.#.", "#.#..#.#"
        }
        Private Shared ReadOnly Squid1() As String = {
            "...##...", "..####..", ".######.", "##.##.##",
            "########", "#.#..#.#", ".#.##.#.", "..#..#.."
        }
        Private Shared ReadOnly Crab0() As String = {
            "..#.....#..", "...#...#...", "..#######..", ".##.###.##.",
            "###########", "#.#######.#", "#.#.....#.#", "...##.##..."
        }
        Private Shared ReadOnly Crab1() As String = {
            "..#.....#..", "#..#...#..#", "#.#######.#", "###.###.###",
            "###########", ".#########.", "..#.....#..", ".#.......#."
        }
        Private Shared ReadOnly Octo0() As String = {
            "....####....", ".##########.", "############", "###..##..###",
            "############", "...#.##.#...", "..#.#..#.#..", "....#..#...."
        }
        Private Shared ReadOnly Octo1() As String = {
            "....####....", ".##########.", "############", "###..##..###",
            "############", "..##.##.##..", ".#.#....#.#.", "#..........#"
        }
        Private Shared ReadOnly UfoPattern() As String = {
            ".....######.....", "...##########...", "..############..",
            ".##############.", "################", "#..##..##..##..#"
        }
        Private Shared ReadOnly CannonePattern() As String = {
            "......#......", ".....###.....", ".....###.....", ".###########.",
            "#############", "#############", ".##.......##."
        }

        ' sequenza dei premi UFO, basata sul numero di colpi sparati (ciclo di 15)
        Private Shared ReadOnly PuntiUfo() As Integer = {100, 50, 50, 100, 150, 100, 100, 50, 300, 100, 100, 100, 50, 150, 100}

        Private Structure Invasore
            Public X As Double
            Public Z As Double
            Public Riga As Integer
            Public Vivo As Boolean
        End Structure

        Private Structure Pallino
            Public X As Double
            Public Z As Double
            Public Vz As Double
        End Structure

        Private Structure Bunker
            Public X As Double
            Public Z As Double
            Public Blocchi(,) As Boolean
        End Structure

        Private ReadOnly _invasori As New List(Of Invasore)
        Private ReadOnly _palliniGiocatore As New List(Of Pallino)
        Private ReadOnly _palliniInvasori As New List(Of Pallino)
        Private ReadOnly _bunker As New List(Of Bunker)

        Private _direzione As Double = 1.0
        Private _inputX As Double
        Private _attesaPasso As Double
        Private _frame As Integer
        Private _fase As Double
        Private _esplosione As Double
        Private _espX As Double
        Private _espZ As Double
        Private _ufoX As Double
        Private _ufoDir As Double
        Private _ufoPremio As Integer
        Private _ufoAttivo As Boolean
        Private _ufoIndice As Integer
        Private _colpiSparati As Integer
        Private _ufoProssimoColpo As Integer
        Private _prossimaVita As Integer
        Private ReadOnly _rnd As New Random()

        Public Property GiocatoreX As Double
        Public Property Punteggio As Integer
        Public Property Vite As Integer = 3
        Public Property Onda As Integer = 1
        Public Property Stato As StatoGioco = StatoGioco.InCorso
        Public Property InvasoriVivi As Integer

        Public Sub New()
            NuovaPartita()
        End Sub

        ''' <summary>Numero di invasori di una ondata completa.</summary>
        Public ReadOnly Property Totale As Integer
            Get
                Return Righe * Colonne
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

        ''' <summary>Spara un colpo (un solo pallino per volta).</summary>
        Public Sub Spara()
            If Stato <> StatoGioco.InCorso Then Return
            If _esplosione > 0.0 Then Return
            If _palliniGiocatore.Count >= MaxPalliniGiocatore Then Return
            _palliniGiocatore.Add(New Pallino() With {.X = GiocatoreX, .Z = ZGiocatore + 40.0, .Vz = VelPallinoGiocatore})
            _colpiSparati += 1
            ProvaUfo()
        End Sub

        ''' <summary>L'UFO appare al 23esimo colpo e poi ogni 25 colpi, se restano almeno 8 invasori.</summary>
        Private Sub ProvaUfo()
            If _ufoAttivo OrElse InvasoriVivi < 8 Then Return
            If _colpiSparati < _ufoProssimoColpo Then Return

            _ufoAttivo = True
            _ufoDir = If((_ufoIndice Mod 2) = 0, 1.0, -1.0)
            _ufoX = If(_ufoDir > 0.0, -XMax - 50.0, XMax + 50.0)
            _ufoPremio = PuntiUfo(_ufoIndice Mod PuntiUfo.Length)
            _ufoIndice += 1
            _ufoProssimoColpo += 25
        End Sub

        ''' <summary>Ricomincia da capo (punteggio e vite azzerati).</summary>
        Public Sub NuovaPartita()
            Punteggio = 0
            Vite = 3
            Onda = 1
            _colpiSparati = 0
            _ufoProssimoColpo = 23
            _ufoIndice = 0
            _prossimaVita = SogliaVitaExtra
            NuovaOndata()
        End Sub

        Private Sub NuovaOndata()
            _invasori.Clear()
            _palliniGiocatore.Clear()
            _palliniInvasori.Clear()
            _bunker.Clear()
            GiocatoreX = 0.0
            _inputX = 0.0
            _direzione = 1.0
            _esplosione = 0.0
            _frame = 0
            Stato = StatoGioco.InCorso

            Dim dx = 96.0
            Dim dz = 86.0
            Dim x0 = -dx * (Colonne - 1) / 2.0
            ' ogni ondata parte una riga piu' in basso, fino alla settima
            Dim z0 = 356.0 - Math.Min(Onda - 1, 7) * PassoGiu
            For r = 0 To Righe - 1
                For col = 0 To Colonne - 1
                    _invasori.Add(New Invasore() With {.X = x0 + col * dx, .Z = z0 - r * dz, .Riga = r, .Vivo = True})
                Next
            Next
            InvasoriVivi = Righe * Colonne

            For Each bx In {-420.0, -140.0, 140.0, 420.0}
                _bunker.Add(NuovoBunker(bx, -262.0))
            Next

            _ufoAttivo = False
            _attesaPasso = CalcolaIntervallo()
        End Sub

        Private Shared Function NuovoBunker(cx As Double, cz As Double) As Bunker
            Dim blocchi(BunkerCols - 1, BunkerRows - 1) As Boolean
            For r = 0 To BunkerRows - 1
                For c = 0 To BunkerCols - 1
                    blocchi(c, r) = True
                Next
            Next
            ' angoli superiori smussati
            blocchi(0, 0) = False
            blocchi(1, 0) = False
            blocchi(BunkerCols - 1, 0) = False
            blocchi(BunkerCols - 2, 0) = False
            ' arco alla base
            blocchi(4, BunkerRows - 1) = False
            blocchi(5, BunkerRows - 1) = False
            blocchi(6, BunkerRows - 1) = False
            Return New Bunker() With {.X = cx, .Z = cz, .Blocchi = blocchi}
        End Function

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
            If Stato <> StatoGioco.InCorso Then Return
            If _esplosione > 0.0 Then Return

            ' cannone
            GiocatoreX += _inputX * VelGiocatore * dt
            If GiocatoreX > XMax - 60.0 Then GiocatoreX = XMax - 60.0
            If GiocatoreX < -XMax + 60.0 Then GiocatoreX = -XMax + 60.0

            ' UFO
            AggiornaUfo(dt)

            ' passo degli invasori
            _attesaPasso -= dt
            If _attesaPasso <= 0.0 Then
                PassoInvasori()
                _attesaPasso = CalcolaIntervallo()
                If _rnd.NextDouble() < ProbabilitaFuoco() Then FuocoInvasore()
            End If

            MuoviPallini(_palliniGiocatore, dt)
            MuoviPallini(_palliniInvasori, dt)
            Collisioni()
        End Sub

        ''' <summary>Più' invasori restano (e più' le ondate avanzano), più' il passo e' rapido.</summary>
        Private Function CalcolaIntervallo() As Double
            If InvasoriVivi <= 0 Then Return 0.5
            Dim k = InvasoriVivi / CDbl(Totale)
            Dim t = 0.06 + 0.52 * k
            t *= Math.Pow(0.9, Onda - 1)
            If t < 0.035 Then t = 0.035
            Return t
        End Function

        ''' <summary>La cadenza di fuoco nemica cresce con il punteggio, come nell'originale.</summary>
        Private Function ProbabilitaFuoco() As Double
            Dim k = Math.Min(Punteggio, 3000) / 3000.0
            Return 0.25 + 0.45 * k
        End Function

        Private Sub PassoInvasori()
            Dim bordoSx = False
            Dim bordoDx = False
            For i = 0 To _invasori.Count - 1
                If _invasori(i).Vivo Then
                    Dim nx = _invasori(i).X + _direzione * PassoX
                    Dim hw = MezzaLarghezza(_invasori(i).Riga)
                    If nx + hw > XMax Then bordoDx = True
                    If nx - hw < -XMax Then bordoSx = True
                End If
            Next

            Dim scendi = bordoSx OrElse bordoDx
            For i = 0 To _invasori.Count - 1
                Dim inv = _invasori(i)
                If inv.Vivo Then
                    If scendi Then
                        inv.Z -= PassoGiu
                    Else
                        inv.X += _direzione * PassoX
                    End If
                    If inv.Z <= ZGiocatore + 70.0 Then Stato = StatoGioco.Perso
                    _invasori(i) = inv
                End If
            Next
            If scendi Then _direzione = -_direzione
            _frame = 1 - _frame
        End Sub

        Private Sub AggiornaUfo(dt As Double)
            If Not _ufoAttivo Then Return
            _ufoX += _ufoDir * 210.0 * dt
            If _ufoX > XMax + 60.0 OrElse _ufoX < -XMax - 60.0 Then _ufoAttivo = False
        End Sub

        Private Sub MuoviPallini(lista As List(Of Pallino), dt As Double)
            Dim i = 0
            While i < lista.Count
                Dim p = lista(i)
                p.Z += p.Vz * dt
                If p.Z > ZMax + 40.0 OrElse p.Z < ZMin - 40.0 Then
                    lista.RemoveAt(i)
                Else
                    lista(i) = p
                    i += 1
                End If
            End While
        End Sub

        ''' <summary>Spara da una colonna, dall'invasore vivo più' in basso.</summary>
        Private Sub FuocoInvasore()
            If _palliniInvasori.Count >= MaxPalliniInvasori Then Return

            Dim colonne As New List(Of Double)
            For Each inv In _invasori
                If inv.Vivo Then
                    Dim trovata = False
                    For Each c In colonne
                        If Math.Abs(c - inv.X) < 2.0 Then trovata = True
                    Next
                    If Not trovata Then colonne.Add(inv.X)
                End If
            Next
            If colonne.Count = 0 Then Return
            Dim scelta = colonne(_rnd.Next(colonne.Count))

            Dim zMin = Double.MaxValue
            Dim sparaX As Double = 0.0
            Dim sparaZ As Double = 0.0
            Dim trovato = False
            For Each inv In _invasori
                If inv.Vivo AndAlso Math.Abs(inv.X - scelta) < 2.0 AndAlso inv.Z < zMin Then
                    zMin = inv.Z
                    sparaX = inv.X
                    sparaZ = inv.Z
                    trovato = True
                End If
            Next
            If trovato Then
                _palliniInvasori.Add(New Pallino() With {.X = sparaX, .Z = sparaZ - 26.0, .Vz = -VelocitaPallinoInvasore()})
            End If
        End Sub

        Private Function VelocitaPallinoInvasore() As Double
            Dim v = VelPallinoInvasore + 20.0 * (Onda - 1)
            If v > 480.0 Then v = 480.0
            Return v
        End Function

        Private Sub Collisioni()
            ' pallini del giocatore: invasori, UFO, poi bunker
            Dim i = 0
            While i < _palliniGiocatore.Count
                Dim p = _palliniGiocatore(i)
                Dim colpito = False

                For j = 0 To _invasori.Count - 1
                    Dim inv = _invasori(j)
                    If inv.Vivo Then
                        Dim hw = MezzaLarghezza(inv.Riga) + 2.0
                        Dim hh = MezzaAltezza(inv.Riga) + 2.0
                        If Math.Abs(p.X - inv.X) < hw AndAlso Math.Abs(p.Z - inv.Z) < hh Then
                            inv.Vivo = False
                            _invasori(j) = inv
                            InvasoriVivi -= 1
                            Punteggio += PuntiRiga(inv.Riga)
                            ControllaVitaExtra()
                            colpito = True
                            Exit For
                        End If
                    End If
                Next

                If Not colpito AndAlso _ufoAttivo Then
                    If Math.Abs(p.X - _ufoX) < 34.0 AndAlso Math.Abs(p.Z - (ZMax - 74.0)) < 26.0 Then
                        _ufoAttivo = False
                        Punteggio += _ufoPremio
                        ControllaVitaExtra()
                        colpito = True
                    End If
                End If

                If Not colpito Then colpito = ColpisciBunker(p.X, p.Z)
                If colpito Then
                    _palliniGiocatore.RemoveAt(i)
                Else
                    i += 1
                End If
            End While

            If InvasoriVivi <= 0 Then
                Onda += 1
                NuovaOndata()
                Return
            End If

            ' pallini degli invasori: giocatore, poi bunker
            Dim m = 0
            While m < _palliniInvasori.Count
                Dim p = _palliniInvasori(m)
                If Math.Abs(p.X - GiocatoreX) < 44.0 AndAlso p.Z < ZGiocatore + 36.0 AndAlso p.Z > ZGiocatore - 20.0 Then
                    Vite -= 1
                    If Vite <= 0 Then
                        Vite = 0
                        Stato = StatoGioco.Perso
                    End If
                    _esplosione = DurataEsplosione
                    _espX = GiocatoreX
                    _espZ = ZGiocatore
                    _palliniGiocatore.Clear()
                    _palliniInvasori.Clear()
                    Exit While
                End If
                If ColpisciBunker(p.X, p.Z) Then
                    _palliniInvasori.RemoveAt(m)
                Else
                    m += 1
                End If
            End While
        End Sub

        ''' <summary>Un colpo che tocca un bunker vivo ne distrugge un pezzo (blocco + vicini).</summary>
        Private Function ColpisciBunker(x As Double, z As Double) As Boolean
            For k = 0 To _bunker.Count - 1
                Dim b = _bunker(k)
                Dim larg = BunkerCols * BunkerBlock
                Dim alt = BunkerRows * BunkerBlock
                Dim left = b.X - larg / 2.0
                Dim top = b.Z + alt / 2.0
                If x >= left AndAlso x < left + larg AndAlso z <= top AndAlso z > top - alt Then
                    Dim c = CInt(Math.Floor((x - left) / BunkerBlock))
                    Dim r = CInt(Math.Floor((top - z) / BunkerBlock))
                    If c < 0 Then c = 0
                    If c > BunkerCols - 1 Then c = BunkerCols - 1
                    If r < 0 Then r = 0
                    If r > BunkerRows - 1 Then r = BunkerRows - 1

                    Dim qualcuno = False
                    For rr = Math.Max(0, r - 1) To Math.Min(BunkerRows - 1, r + 1)
                        For cc = Math.Max(0, c - 1) To Math.Min(BunkerCols - 1, c + 1)
                            If b.Blocchi(cc, rr) Then qualcuno = True
                        Next
                    Next
                    If Not qualcuno Then Continue For

                    For rr = Math.Max(0, r - 1) To Math.Min(BunkerRows - 1, r + 1)
                        For cc = Math.Max(0, c - 1) To Math.Min(BunkerCols - 1, c + 1)
                            b.Blocchi(cc, rr) = False
                        Next
                    Next
                    _bunker(k) = b
                    Return True
                End If
            Next
            Return False
        End Function

        Private Sub ControllaVitaExtra()
            If _prossimaVita > 0 AndAlso Punteggio >= _prossimaVita Then
                Vite += 1
                _prossimaVita = 0
            End If
        End Sub

        Private Shared Function PuntiRiga(riga As Integer) As Integer
            Select Case riga
                Case 0
                    Return 30
                Case 1, 2
                    Return 20
                Case Else
                    Return 10
            End Select
        End Function

        ' =====================================================================
        ' sprite
        ' =====================================================================

        Private Shared Function Pattern(riga As Integer, frame As Integer) As String()
            If riga = 0 Then Return If(frame = 0, Squid0, Squid1)
            If riga <= 2 Then Return If(frame = 0, Crab0, Crab1)
            Return If(frame = 0, Octo0, Octo1)
        End Function

        Private Shared Function Pixel(riga As Integer) As Double
            If riga = 0 Then Return 6.0
            If riga <= 2 Then Return 4.6
            Return 4.3
        End Function

        Private Shared Function MezzaLarghezza(riga As Integer) As Double
            Return Pattern(riga, 0)(0).Length * Pixel(riga) / 2.0
        End Function

        Private Shared Function MezzaAltezza(riga As Integer) As Double
            Return Pattern(riga, 0).Length * Pixel(riga) / 2.0
        End Function

        Private Shared Function ColoreRiga(riga As Integer) As Integer
            Select Case riga
                Case 0
                    Return &HFFFFFF
                Case 1, 2
                    Return &H7CFF7C
                Case Else
                    Return &H3CD85A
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

            For Each b In _bunker
                DisegnaBunker(t, b)
            Next
            For Each inv In _invasori
                If inv.Vivo Then DisegnaInvasore(t, inv.X, inv.Z, inv.Riga, _frame)
            Next
            If _ufoAttivo Then DisegnaPixel(t, _ufoX, ZMax - 74.0 + UfoPattern.Length * 4.0 / 2.0, 4.0, UfoPattern, &HFF4040)

            If _esplosione > 0.0 Then
                AggiungiEsplosione(t, _espX, _espZ)
            Else
                DisegnaPixel(t, GiocatoreX, ZGiocatore + CannonePattern.Length * 5.0 / 2.0, 5.0, CannonePattern, &H44FF77)
            End If

            For Each p In _palliniGiocatore
                Segmento(t, p.X, p.Z, p.X, p.Z + 30.0, &HFFFFFF)
            Next
            For Each p In _palliniInvasori
                DisegnaPallinoInvasore(t, p.X, p.Z)
            Next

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

        Private Shared Sub DisegnaInvasore(t As List(Of Tratto), cx As Double, cz As Double, riga As Integer, frame As Integer)
            Dim pat = Pattern(riga, frame)
            Dim px = Pixel(riga)
            Dim czTop = cz + pat.Length * px / 2.0
            DisegnaPixel(t, cx, czTop, px, pat, ColoreRiga(riga))
        End Sub

        ''' <summary>I bunker sono una griglia di blocchi: si disegnano i run di blocchi ancora vivi.</summary>
        Private Shared Sub DisegnaBunker(t As List(Of Tratto), b As Bunker)
            Dim larg = BunkerCols * BunkerBlock
            Dim alt = BunkerRows * BunkerBlock
            Dim left = b.X - larg / 2.0
            Dim top = b.Z + alt / 2.0
            For r = 0 To BunkerRows - 1
                Dim z = top - (r + 0.5) * BunkerBlock
                Dim c = 0
                While c < BunkerCols
                    If b.Blocchi(c, r) Then
                        Dim c0 = c
                        While c < BunkerCols AndAlso b.Blocchi(c, r)
                            c += 1
                        End While
                        Dim x1 = left + c0 * BunkerBlock
                        Dim x2 = left + c * BunkerBlock
                        Segmento(t, x1, z, x2, z, &H66E0FF)
                    Else
                        c += 1
                    End If
                End While
            Next
        End Sub

        Private Shared Sub DisegnaPallinoInvasore(t As List(Of Tratto), x As Double, z As Double)
            ' scarica a zig-zag
            Dim col = &HFF5555
            Segmento(t, x - 3.0, z, x + 3.0, z - 7.0, col)
            Segmento(t, x + 3.0, z - 7.0, x - 3.0, z - 14.0, col)
            Segmento(t, x - 3.0, z - 14.0, x + 3.0, z - 21.0, col)
        End Sub

        Private Sub AggiungiEsplosione(t As List(Of Tratto), cx As Double, cz As Double)
            Dim p = 1.0 - _esplosione / DurataEsplosione
            Dim raggio = 40.0 + 110.0 * p
            Dim col As Integer
            If p < 0.3 Then
                col = &HFFFFE0
            ElseIf p < 0.65 Then
                col = &HFFC040
            Else
                col = &HFF5030
            End If

            Const n As Integer = 12
            Dim rc = 10.0 + 30.0 * p
            For i = 0 To n - 1
                Dim a = Math.PI * 2.0 * i / n
                Dim lung = If(i Mod 2 = 0, raggio, raggio * 0.6)
                Segmento(t, cx + Math.Cos(a) * rc, cz + Math.Sin(a) * rc, cx + Math.Cos(a) * lung, cz + Math.Sin(a) * lung, col)
            Next
            Dim anello = 18.0 + 70.0 * p
            For i = 0 To n - 1
                Dim a1 = Math.PI * 2.0 * i / n
                Dim a2 = Math.PI * 2.0 * (i + 1) / n
                Segmento(t, cx + Math.Cos(a1) * anello, cz + Math.Sin(a1) * anello, cx + Math.Cos(a2) * anello, cz + Math.Sin(a2) * anello, col)
            Next
        End Sub

    End Class

End Namespace
