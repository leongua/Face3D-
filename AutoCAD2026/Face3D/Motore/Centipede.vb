' Centipede.vb: Centipede in wireframe, costruito SOPRA lo stesso motore di Face3D.
' Riusa Vettore3, Tratto e l'interfaccia IDisegnatore: la logica del gioco e la generazione dei tratti vivono nel
' livello Motore (nessun riferimento a AutoCAD), mentre le linee le disegna chi implementa IDisegnatore (livello
' AutoCAD, la stessa classe Disegno usata dagli altri giochi, nel piano XY con Z = 0, vista Top).
' Il millepiedi e' una catena: la testa avanza a scatti e il corpo segue il percorso della testa; ai bordi scende di
' una riga e inverte la marcia. Colpendo un segmento la catena si spezza e al suo posto nasce un fungo. Ci sono un
' ragno che attraversa il campo a zig-zag, funghi distruttibili e ondate sempre piu' veloci.
' Livello Motore.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic

Namespace Face3D

    ''' <summary>Centipede wireframe: stato del gioco e calcolo del fotogramma (elenco di Tratto).</summary>
    Public NotInheritable Class Centipede

        ' --- campo di gioco (unita' di disegno, piano XY) ---
        Public Const XMax As Double = 620.0
        Public Const ZMin As Double = -420.0
        Public Const ZMax As Double = 420.0
        Private Const ZGiocatore As Double = -362.0

        ' --- griglia dei funghi ---
        Private Const Cella As Double = 44.0
        Private Const Colonne As Integer = 27
        Private Const Righe As Integer = 14
        Private Const ZTop As Double = 360.0

        ' --- catena (12 segmenti, 12 ondate con teste multiple) ---
        Private Const SegmentiBase As Integer = 12
        Private Const OndateCiclo As Integer = 12
        Private Const PassoIniziale As Double = 0.18
        Private Const PassoMinimo As Double = 0.055

        ' --- velocita' (unita' al secondo) ---
        Private Const VelGiocatore As Double = 540.0
        Private Const VelPallino As Double = 900.0
        Private Const MaxPallini As Integer = 2
        Private Const Ricarica As Double = 0.16
        Private Const DurataEsplosione As Double = 0.9
        Private Const DurataInvulnerabilita As Double = 1.4

        ' --- collisioni ---
        Private Const RaggioGiocatoreX As Double = 24.0
        Private Const RaggioGiocatoreZ As Double = 15.0
        Private Const RaggioSegmentoX As Double = 18.0
        Private Const RaggioSegmentoZ As Double = 14.0
        Private Const RaggioRagnoX As Double = 30.0
        Private Const RaggioRagnoZ As Double = 18.0
        Private Const ZFondo As Double = -346.0

        ' --- ragno, pulce, scorpione ---
        Private Const VelRagno As Double = 190.0
        Private Const VelPulce As Double = 250.0
        Private Const VelScorpione As Double = 210.0
        Private Const PremioPulce As Integer = 200
        Private Const PremioScorpione As Integer = 1000

        ' --- sprite a pixel ---
        Private Shared ReadOnly FungoPattern() As String = {
            "...###...", "..#####..", ".#######.", "#########", "##.###.##"
        }
        Private Shared ReadOnly CorpoPattern() As String = {
            ".####.", "######", "######", "######", ".####."
        }
        Private Shared ReadOnly TestaPattern() As String = {
            "..#...#..", ".#######.", "##.###.##", ".#######.", "..#.#.#.."
        }
        Private Shared ReadOnly RagnoPattern0() As String = {
            "#...........#", ".#..#.#..#.#.", "..#.#####.#..", ".###########.",
            "##.#######.##", "..#.#####.#..", ".#..#.#..#.#."
        }
        Private Shared ReadOnly RagnoPattern1() As String = {
            "#...........#", ".#.#..#..#.#.", "..#.#####.#..", ".###########.",
            "##.#######.##", "..#.#####.#..", ".#.#..#..#.#."
        }
        Private Shared ReadOnly PulcePattern() As String = {
            "..###..", ".#####.", "##.#.##", ".#####.", "..#.#..", ".#...#."
        }
        Private Shared ReadOnly ScorpionePattern() As String = {
            "#...#...#", ".#..#..#.", "..#####..", ".#######.", "##.###.##", ".#.###.#."
        }
        Private Shared ReadOnly CannonePattern() As String = {
            ".......#.......", "......###......", "......###......", ".....#####.....",
            "..#..#####..#..", ".#############.", "###############", "##.#########.##",
            ".##.......##..."
        }

        Private Structure Segmento
            Public X As Double
            Public Z As Double
            Public Dir As Double
            Public Testa As Boolean
        End Structure

        Private Class Catena
            Public ReadOnly Segmenti As New List(Of Segmento)
        End Class

        Private Structure Pallino
            Public X As Double
            Public Z As Double
        End Structure

        Private ReadOnly _catene As New List(Of Catena)
        Private ReadOnly _pallini As New List(Of Pallino)
        Private ReadOnly _fungo(Colonne - 1, Righe - 1) As Boolean
        Private ReadOnly _vitaFungo(Colonne - 1, Righe - 1) As Integer
        Private ReadOnly _velenoso(Colonne - 1, Righe - 1) As Boolean
        Private ReadOnly _vitaInizio(Colonne - 1, Righe - 1) As Integer
        Private ReadOnly _velenosoInizio(Colonne - 1, Righe - 1) As Boolean

        Private _inputX As Double
        Private _attesaPasso As Double
        Private _ricarica As Double
        Private _fase As Double
        Private _esplosione As Double
        Private _espX As Double
        Private _espZ As Double
        Private _invulnerabile As Double
        Private _prossimaVita As Integer

        Private _ragnoAttivo As Boolean
        Private _ragnoX As Double
        Private _ragnoZ As Double
        Private _ragnoDir As Double
        Private _ragnoFase As Double
        Private _ragnoTempo As Double

        Private _pulceAttiva As Boolean
        Private _pulceX As Double
        Private _pulceZ As Double
        Private _pulceTempo As Double
        Private _pulceProssimoFungo As Double

        Private _scorpioneAttivo As Boolean
        Private _scorpioneX As Double
        Private _scorpioneZ As Double
        Private _scorpioneDir As Double
        Private _scorpioneTempo As Double

        Private ReadOnly _rnd As New Random()

        Public Property GiocatoreX As Double
        Public Property Punteggio As Integer
        Public Property Vite As Integer = 3
        Public Property Onda As Integer = 1
        Public Property Stato As StatoGioco = StatoGioco.InCorso

        Public Sub New()
            NuovaPartita()
        End Sub

        ''' <summary>Segmenti del millepiedi (sempre 12, come nell'originale).</summary>
        Public ReadOnly Property TotaleSegmenti As Integer
            Get
                Return SegmentiBase
            End Get
        End Property

        ''' <summary>Segmenti ancora vivi in tutte le catene.</summary>
        Public ReadOnly Property SegmentiVivi As Integer
            Get
                Dim n = 0
                For Each c In _catene
                    n += c.Segmenti.Count
                Next
                Return n
            End Get
        End Property

        ''' <summary>Numero di teste indipendenti nella ondata corrente.</summary>
        Public ReadOnly Property TesteVive As Integer
            Get
                Dim n = 0
                For Each c In _catene
                    n += If(c.Segmenti.Count > 0 AndAlso c.Segmenti(0).Testa, 1, 0)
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
            If _pallini.Count >= MaxPallini Then Return
            _pallini.Add(New Pallino() With {.X = GiocatoreX, .Z = ZGiocatore + 34.0})
            _ricarica = Ricarica
        End Sub

        ''' <summary>Ricomincia da capo (punteggio e vite azzerati).</summary>
        Public Sub NuovaPartita()
            Punteggio = 0
            Vite = 3
            Onda = 1
            _prossimaVita = 12000
            GeneraFunghi()
            NuovaOndata()
        End Sub

        Private Sub NuovaOndata()
            GiocatoreX = 0.0
            _inputX = 0.0
            _esplosione = 0.0
            _invulnerabile = 0.0
            _ricarica = 0.0
            _fase = 0.0
            Stato = StatoGioco.InCorso
            _pallini.Clear()
            SalvaCampo()
            RicreaMillepiedi()
            _ragnoAttivo = False
            _ragnoTempo = 6.0 + _rnd.NextDouble() * 5.0
            _pulceAttiva = False
            _pulceTempo = 7.0 + _rnd.NextDouble() * 5.0
            _scorpioneAttivo = False
            _scorpioneTempo = 9.0 + _rnd.NextDouble() * 6.0
            _attesaPasso = IntervalloPasso()
        End Sub

        Private Sub GeneraFunghi()
            Array.Clear(_fungo, 0, _fungo.Length)
            Array.Clear(_vitaFungo, 0, _vitaFungo.Length)
            Array.Clear(_velenoso, 0, _velenoso.Length)
            For r = 2 To Righe - 3
                For c = 0 To Colonne - 1
                    If _rnd.NextDouble() < 0.42 Then
                        _fungo(c, r) = True
                        _vitaFungo(c, r) = 4
                        _velenoso(c, r) = (_rnd.NextDouble() < 0.035)
                    End If
                Next
            Next
        End Sub

        Private Sub SalvaCampo()
            For r = 0 To Righe - 1
                For c = 0 To Colonne - 1
                    _vitaInizio(c, r) = _vitaFungo(c, r)
                    _velenosoInizio(c, r) = _velenoso(c, r)
                Next
            Next
        End Sub

        Private Sub RipristinaCampo()
            For r = 0 To Righe - 1
                For c = 0 To Colonne - 1
                    _vitaFungo(c, r) = _vitaInizio(c, r)
                    _velenoso(c, r) = _velenosoInizio(c, r)
                    _fungo(c, r) = (_vitaFungo(c, r) > 0)
                Next
            Next
        End Sub

        ''' <summary>Ondata 1: una catena da 12. Ondata N: N teste indipendenti.</summary>
        Private Sub RicreaMillepiedi()
            _catene.Clear()
            Dim ondata = ((Onda - 1) Mod OndateCiclo) + 1
            Dim totale = SegmentiBase
            For c = 0 To ondata - 1
                Dim quanti = If(c = 0, totale - (ondata - 1), 1)
                Dim cat As New Catena()
                Dim baseCol = Colonne - 3 - c * 2
                For i = 0 To quanti - 1
                    Dim col = baseCol - i
                    If col < 0 Then col += Colonne
                    cat.Segmenti.Add(New Segmento() With {
                        .X = CellaX(col), .Z = ZTop - c * Cella * 0.5,
                        .Dir = If(c Mod 2 = 0, -1.0, 1.0), .Testa = (i = 0)})
                Next
                _catene.Add(cat)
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
            If _invulnerabile > 0.0 Then
                _invulnerabile -= dt
                If _invulnerabile < 0.0 Then _invulnerabile = 0.0
            End If
            If _ricarica > 0.0 Then
                _ricarica -= dt
                If _ricarica < 0.0 Then _ricarica = 0.0
            End If
            If Stato <> StatoGioco.InCorso Then Return
            If _esplosione > 0.0 Then Return

            GiocatoreX += _inputX * VelGiocatore * dt
            If GiocatoreX > XMax - 70.0 Then GiocatoreX = XMax - 70.0
            If GiocatoreX < -XMax + 70.0 Then GiocatoreX = -XMax + 70.0

            If _invulnerabile <= 0.0 AndAlso UrtaMillepiedi() Then
                ColpitoGiocatore()
                Return
            End If

            AggiornaRagno(dt)
            AggiornaPulce(dt)
            AggiornaScorpione(dt)
            MuoviPallini(dt)

            _attesaPasso -= dt
            If _attesaPasso <= 0.0 Then
                PassoMillepiedi()
                _attesaPasso = IntervalloPasso()
            End If
        End Sub

        ''' <summary>Piu' le ondate avanzano, piu' il millepiedi e' rapido.</summary>
        Private Function IntervalloPasso() As Double
            Dim t = PassoIniziale - (Onda - 1) * 0.012
            If t < PassoMinimo Then t = PassoMinimo
            Return t
        End Function

        ''' <summary>Ogni testa avanza; il corpo di ogni catena segue il percorso della propria testa.</summary>
        Private Sub PassoMillepiedi()
            For Each cat In _catene
                Dim n = cat.Segmenti.Count
                If n = 0 Then Continue For

                Dim oldX(n - 1) As Double
                Dim oldZ(n - 1) As Double
                For i = 0 To n - 1
                    oldX(i) = cat.Segmenti(i).X
                    oldZ(i) = cat.Segmenti(i).Z
                Next

                Dim testa = cat.Segmenti(0)
                Dim col = ColonnaDi(testa.X)
                Dim riga = RigaDi(testa.Z)
                Dim tossico = Dentro(col, riga) AndAlso _velenoso(col, riga)

                If tossico AndAlso testa.Z > ZFondo Then
                    testa.Z -= Cella
                Else
                    Dim nx = testa.X + testa.Dir * Cella
                    If nx > XMax - 40.0 OrElse nx < -XMax + 40.0 Then
                        testa.Dir = -testa.Dir
                        Dim nz = testa.Z - Cella
                        If nz > ZFondo Then testa.Z = nz
                    Else
                        testa.X = nx
                    End If
                End If
                cat.Segmenti(0) = testa

                For i = 1 To n - 1
                    Dim s = cat.Segmenti(i)
                    s.X = oldX(i - 1)
                    s.Z = oldZ(i - 1)
                    s.Dir = testa.Dir
                    cat.Segmenti(i) = s
                Next
            Next

            If _invulnerabile <= 0.0 AndAlso UrtaMillepiedi() Then ColpitoGiocatore()
        End Sub

        ''' <summary>Vero se un segmento di una qualsiasi catena tocca davvero la navicella.</summary>
        Private Function UrtaMillepiedi() As Boolean
            For Each cat In _catene
                For Each s In cat.Segmenti
                    If Math.Abs(s.X - GiocatoreX) < RaggioGiocatoreX + RaggioSegmentoX AndAlso
                       Math.Abs(s.Z - ZGiocatore) < RaggioGiocatoreZ + RaggioSegmentoZ Then
                        Return True
                    End If
                Next
            Next
            Return False
        End Function

        Private Sub MuoviPallini(dt As Double)
            Dim i = 0
            While i < _pallini.Count
                Dim p = _pallini(i)
                p.Z += VelPallino * dt
                If p.Z > ZMax + 40.0 Then
                    _pallini.RemoveAt(i)
                Else
                    _pallini(i) = p
                    i += 1
                End If
            End While
            Collisioni()
        End Sub

        Private Sub AggiornaRagno(dt As Double)
            If _ragnoAttivo Then
                _ragnoX += _ragnoDir * VelRagno * 1.35 * dt
                _ragnoFase += dt * 5.0
                _ragnoZ = -110.0 + Math.Sin(_ragnoFase) * 225.0
                If _ragnoX > XMax - 46.0 AndAlso _ragnoDir > 0.0 Then _ragnoDir = -1.0
                If _ragnoX < -XMax + 46.0 AndAlso _ragnoDir < 0.0 Then _ragnoDir = 1.0
                _ragnoTempo -= dt
                If _ragnoTempo <= 0.0 Then _ragnoAttivo = False
            Else
                _ragnoTempo -= dt
                If _ragnoTempo <= 0.0 Then
                    _ragnoAttivo = True
                    _ragnoFase = 0.0
                    _ragnoTempo = 6.5 + _rnd.NextDouble() * 3.5
                    If _rnd.Next(2) = 0 Then
                        _ragnoX = -XMax - 40.0
                        _ragnoDir = 1.0
                    Else
                        _ragnoX = XMax + 40.0
                        _ragnoDir = -1.0
                    End If
                    _ragnoZ = -110.0
                End If
            End If
        End Sub

        ''' <summary>La pulce scende e lascia funghi; si puo' colpire.</summary>
        Private Sub AggiornaPulce(dt As Double)
            If _pulceAttiva Then
                _pulceZ -= VelPulce * dt
                _pulceX += Math.Sin(_fase * 9.0) * 30.0 * dt
                If _pulceX > XMax - 50.0 Then _pulceX = XMax - 50.0
                If _pulceX < -XMax + 50.0 Then _pulceX = -XMax + 50.0

                _pulceProssimoFungo -= dt
                If _pulceProssimoFungo <= 0.0 Then
                    Dim c = ColonnaDi(_pulceX)
                    Dim r = RigaDi(_pulceZ)
                    If Dentro(c, r) AndAlso Not _fungo(c, r) Then
                        _fungo(c, r) = True
                        _vitaFungo(c, r) = 4
                        _velenoso(c, r) = False
                    End If
                    _pulceProssimoFungo = 0.20
                End If

                If _pulceZ < ZFondo Then
                    _pulceAttiva = False
                    _pulceTempo = 7.0 + _rnd.NextDouble() * 5.0
                End If
            Else
                _pulceTempo -= dt
                If _pulceTempo <= 0.0 Then
                    _pulceAttiva = True
                    _pulceX = -XMax + 80.0 + _rnd.NextDouble() * (XMax * 2.0 - 160.0)
                    _pulceZ = ZTop
                    _pulceProssimoFungo = 0.0
                End If
            End If
        End Sub

        ''' <summary>Lo scorpione attraversa il campo e trasforma i funghi che tocca in funghi velenosi.</summary>
        Private Sub AggiornaScorpione(dt As Double)
            If _scorpioneAttivo Then
                _scorpioneX += _scorpioneDir * VelScorpione * dt
                Dim c = ColonnaDi(_scorpioneX)
                Dim r = RigaDi(_scorpioneZ)
                If Dentro(c, r) AndAlso _fungo(c, r) Then _velenoso(c, r) = True
                If _scorpioneX > XMax + 60.0 OrElse _scorpioneX < -XMax - 60.0 Then
                    _scorpioneAttivo = False
                    _scorpioneTempo = 9.0 + _rnd.NextDouble() * 6.0
                End If
            Else
                _scorpioneTempo -= dt
                If _scorpioneTempo <= 0.0 Then
                    _scorpioneAttivo = True
                    _scorpioneZ = ZTop - 2.0 * Cella
                    If _rnd.Next(2) = 0 Then
                        _scorpioneX = -XMax - 50.0
                        _scorpioneDir = 1.0
                    Else
                        _scorpioneX = XMax + 50.0
                        _scorpioneDir = -1.0
                    End If
                End If
            End If
        End Sub

        ' =====================================================================
        ' collisioni
        ' =====================================================================

        Private Sub Collisioni()
            Dim i = 0
            While i < _pallini.Count
                Dim p = _pallini(i)
                Dim colpito = False

                ' ragno: punteggio in base alla vicinanza al giocatore
                If Not colpito AndAlso _ragnoAttivo Then
                    If Math.Abs(p.X - _ragnoX) < 34.0 AndAlso Math.Abs(p.Z - _ragnoZ) < 30.0 Then
                        _ragnoAttivo = False
                        Punteggio += PremioRagno(Math.Abs(_ragnoX - GiocatoreX))
                        _ragnoTempo = 6.5 + _rnd.NextDouble() * 3.5
                        colpito = True
                    End If
                End If

                ' pulce
                If Not colpito AndAlso _pulceAttiva Then
                    If Math.Abs(p.X - _pulceX) < 22.0 AndAlso Math.Abs(p.Z - _pulceZ) < 24.0 Then
                        _pulceAttiva = False
                        _pulceTempo = 7.0 + _rnd.NextDouble() * 5.0
                        Punteggio += PremioPulce
                        colpito = True
                    End If
                End If

                ' scorpione
                If Not colpito AndAlso _scorpioneAttivo Then
                    If Math.Abs(p.X - _scorpioneX) < 28.0 AndAlso Math.Abs(p.Z - _scorpioneZ) < 22.0 Then
                        _scorpioneAttivo = False
                        _scorpioneTempo = 9.0 + _rnd.NextDouble() * 6.0
                        Punteggio += PremioScorpione
                        colpito = True
                    End If
                End If

                ' millepiedi: colpire un segmento spezza la catena in due teste
                If Not colpito Then
                    For ci = 0 To _catene.Count - 1
                        Dim cat = _catene(ci)
                        For si = 0 To cat.Segmenti.Count - 1
                            Dim s = cat.Segmenti(si)
                            If Math.Abs(p.X - s.X) < 24.0 AndAlso Math.Abs(p.Z - s.Z) < 24.0 Then
                                Punteggio += If(s.Testa, 100, 10)
                                CresceFungo(s.X, s.Z)
                                cat.Segmenti.RemoveAt(si)
                                DividiCatena(ci, si)
                                colpito = True
                                Exit For
                            End If
                        Next
                        If colpito Then Exit For
                    Next
                End If

                ' funghi: quattro colpi per distruggerli
                If Not colpito Then
                    Dim c = ColonnaDi(p.X)
                    Dim r = RigaDi(p.Z)
                    If Dentro(c, r) AndAlso _vitaFungo(c, r) > 0 Then
                        _vitaFungo(c, r) -= 1
                        If _vitaFungo(c, r) <= 0 Then
                            _vitaFungo(c, r) = 0
                            _fungo(c, r) = False
                            _velenoso(c, r) = False
                        End If
                        Punteggio += 1
                        colpito = True
                    End If
                End If

                If colpito Then
                    _pallini.RemoveAt(i)
                Else
                    i += 1
                End If
            End While

            PulisciCatene()
            ControllaVitaExtra()

            If SegmentiVivi = 0 Then
                Onda += 1
                Punteggio += 500
                ControllaVitaExtra()
                NuovaOndata()
                Return
            End If

            ' ragno e pulce toccano il giocatore solo se le sagome si sovrappongono davvero
            If _invulnerabile <= 0.0 AndAlso _ragnoAttivo AndAlso
               Math.Abs(_ragnoX - GiocatoreX) < RaggioGiocatoreX + RaggioRagnoX AndAlso
               Math.Abs(_ragnoZ - ZGiocatore) < RaggioGiocatoreZ + RaggioRagnoZ Then
                ColpitoGiocatore()
                Return
            End If
            If _invulnerabile <= 0.0 AndAlso _pulceAttiva AndAlso
               Math.Abs(_pulceX - GiocatoreX) < RaggioGiocatoreX + 18.0 AndAlso
               Math.Abs(_pulceZ - ZGiocatore) < RaggioGiocatoreZ + 15.0 Then
                ColpitoGiocatore()
            End If
        End Sub

        Private Shared Function PremioRagno(distanza As Double) As Integer
            If distanza < 140.0 Then Return 900
            If distanza < 320.0 Then Return 600
            Return 300
        End Function

        ''' <summary>Se il segmento colpito non era l'ultimo, la parte posteriore diventa una nuova catena.</summary>
        Private Sub DividiCatena(ci As Integer, indice As Integer)
            Dim cat = _catene(ci)
            If cat.Segmenti.Count = 0 Then Return

            If indice = 0 Then
                Dim testa = cat.Segmenti(0)
                testa.Testa = True
                cat.Segmenti(0) = testa
                Return
            End If

            If indice >= cat.Segmenti.Count Then Return

            Dim nuova As New Catena()
            For k = indice To cat.Segmenti.Count - 1
                Dim s = cat.Segmenti(k)
                s.Testa = False
                nuova.Segmenti.Add(s)
            Next
            cat.Segmenti.RemoveRange(indice, cat.Segmenti.Count - indice)

            Dim nuovaTesta = nuova.Segmenti(0)
            nuovaTesta.Testa = True
            nuova.Segmenti(0) = nuovaTesta
            _catene.Add(nuova)
        End Sub

        Private Sub PulisciCatene()
            Dim i = _catene.Count - 1
            While i >= 0
                If _catene(i).Segmenti.Count = 0 Then _catene.RemoveAt(i)
                i -= 1
            End While
        End Sub

        Private Sub ControllaVitaExtra()
            While Punteggio >= _prossimaVita
                Vite += 1
                _prossimaVita += 12000
            End While
        End Sub

        Private Shared Function Dentro(c As Integer, r As Integer) As Boolean
            Return c >= 0 AndAlso c < Colonne AndAlso r >= 0 AndAlso r < Righe
        End Function

        Private Shared Function CellaX(c As Integer) As Double
            Return -Colonne * Cella / 2.0 + (c + 0.5) * Cella
        End Function

        Private Shared Function CellaZ(r As Integer) As Double
            Return ZTop - r * Cella
        End Function

        Private Shared Function ColonnaDi(x As Double) As Integer
            Return CInt(Math.Floor((x + Colonne * Cella / 2.0) / Cella))
        End Function

        Private Shared Function RigaDi(z As Double) As Integer
            Return CInt(Math.Round((ZTop - z) / Cella))
        End Function

        ''' <summary>Un segmento colpito lascia un fungo nella cella in cui si trovava.</summary>
        Private Sub CresceFungo(x As Double, z As Double)
            Dim c = ColonnaDi(x)
            Dim r = RigaDi(z)
            If Dentro(c, r) Then
                _fungo(c, r) = True
                _vitaFungo(c, r) = 4
                _velenoso(c, r) = False
            End If
        End Sub

        Private Sub ColpitoGiocatore()
            If _esplosione > 0.0 OrElse _invulnerabile > 0.0 Then Return
            Vite -= 1
            If Vite <= 0 Then
                Vite = 0
                Stato = StatoGioco.Perso
            End If
            _esplosione = DurataEsplosione
            _invulnerabile = DurataInvulnerabilita
            _espX = GiocatoreX
            _espZ = ZGiocatore
            _pallini.Clear()
            _ragnoAttivo = False
            _ragnoTempo = 5.0 + _rnd.NextDouble() * 4.0
            _pulceAttiva = False
            _pulceTempo = 6.0 + _rnd.NextDouble() * 4.0
            _scorpioneAttivo = False
            _scorpioneTempo = 9.0 + _rnd.NextDouble() * 5.0
            If Stato = StatoGioco.InCorso Then
                RipristinaCampo()
                RicreaMillepiedi()
            End If
        End Sub

        ' =====================================================================
        ' fotogramma (wireframe)
        ' =====================================================================

        ''' <summary>Il fotogramma corrente come elenco di tratti colorati (piano XY, Z = 0).</summary>
        Public Function Fotogramma() As List(Of Tratto)
            Dim t As New List(Of Tratto)

            ' griglia tenue del campo
            For c = 1 To Colonne - 1
                Dim x = -Colonne * Cella / 2.0 + c * Cella
                Linea(t, x, ZMin + 10.0, x, ZMax - 10.0, &H122436)
            Next
            For r = 1 To Righe - 1
                Dim z = ZTop - r * Cella
                If z > ZMin + 10.0 AndAlso z < ZMax - 10.0 Then
                    Linea(t, -XMax + 10.0, z, XMax - 10.0, z, &H122436)
                End If
            Next

            ' doppio bordo e pista di atterraggio
            AggiungiRettangolo(t, -XMax, ZMin, XMax, ZMax, &H1E3A5F)
            AggiungiRettangolo(t, -XMax + 8.0, ZMin + 8.0, XMax - 8.0, ZMax - 8.0, &H254A6A)
            Linea(t, -XMax, ZGiocatore - 30.0, XMax, ZGiocatore - 30.0, &H2E5E8E)
            For x = -XMax + 40.0 To XMax - 40.0 Step 80.0
                Linea(t, x, ZGiocatore - 30.0, x, ZGiocatore - 22.0, &H2E5E8E)
            Next

            For r = 0 To Righe - 1
                For c = 0 To Colonne - 1
                    If _fungo(c, r) Then DisegnaFungo(t, CellaX(c), CellaZ(r), ColoreFungo(c, r))
                Next
            Next

            For Each cat In _catene
                For i = cat.Segmenti.Count - 1 To 0 Step -1
                    DisegnaSegmento(t, cat.Segmenti(i), i)
                Next
            Next

            If _ragnoAttivo Then
                Dim pat = If((CInt(_ragnoFase * 2.0) Mod 2) = 0, RagnoPattern0, RagnoPattern1)
                Dim scala = 5.0
                DisegnaPixel(t, _ragnoX, _ragnoZ + pat.Length * scala / 2.0, scala, pat, &HFF5AD0)
                Linea(t, _ragnoX - 9.0, _ragnoZ + 5.0, _ragnoX - 4.0, _ragnoZ + 5.0, &HFFFFFF)
                Linea(t, _ragnoX + 4.0, _ragnoZ + 5.0, _ragnoX + 9.0, _ragnoZ + 5.0, &HFFFFFF)
            End If

            If _pulceAttiva Then
                DisegnaPixel(t, _pulceX, _pulceZ + PulcePattern.Length * 3.5, 5.0, PulcePattern, &HFFB050)
            End If

            If _scorpioneAttivo Then
                DisegnaPixel(t, _scorpioneX, _scorpioneZ + ScorpionePattern.Length * 3.5, 5.0,
                             ScorpionePattern, &HFF4A9A)
            End If

            If _esplosione > 0.0 Then
                AggiungiEsplosione(t, _espX, _espZ)
            Else
                DisegnaGiocatore(t)
            End If

            For Each p In _pallini
                Linea(t, p.X, p.Z, p.X, p.Z + 28.0, &HFFFFFF)
            Next

            Return t
        End Function

        Private Sub DisegnaSegmento(t As List(Of Tratto), s As Segmento, indice As Integer)
            Dim pat = If(s.Testa, TestaPattern, CorpoPattern)
            Dim col = If(s.Testa, &HFFE060, If(indice Mod 2 = 0, &H66FF99, &H3FD06A))
            DisegnaPixel(t, s.X, s.Z + pat.Length * 3.0, 6.0, pat, col)

            ' zampe
            Dim arti = Scurisci(col, 0.55)
            For k = -1 To 1
                Dim dx = k * 9.0
                Linea(t, s.X + dx, s.Z + 9.0, s.X + dx * 1.6, s.Z + 16.0, arti)
                Linea(t, s.X + dx, s.Z - 9.0, s.X + dx * 1.6, s.Z - 16.0, arti)
            Next

            If s.Testa Then
                Dim d = s.Dir
                Linea(t, s.X + d * 10.0, s.Z + 10.0, s.X + d * 23.0, s.Z + 18.0, col)
                Linea(t, s.X + d * 10.0, s.Z - 10.0, s.X + d * 23.0, s.Z - 18.0, col)
                Linea(t, s.X + d * 2.0, s.Z + 4.0, s.X + d * 7.0, s.Z + 4.0, &HFFFFFF)
                Linea(t, s.X + d * 2.0, s.Z - 4.0, s.X + d * 7.0, s.Z - 4.0, &HFFFFFF)
            End If
        End Sub

        Private Sub DisegnaGiocatore(t As List(Of Tratto))
            If _invulnerabile > 0.0 Then
                Dim raggio = 46.0 + 2.0 * Math.Sin(_fase * 22.0)
                DisegnaAnello(t, GiocatoreX, ZGiocatore, raggio,
                              If((CInt(_invulnerabile * 18.0) Mod 2) = 0, &H66FFFF, &H2080A0))
            End If

            DisegnaPixel(t, GiocatoreX, ZGiocatore + CannonePattern.Length * 5.0 / 2.0, 5.0, CannonePattern, &H44FF77)
            Linea(t, GiocatoreX - 9.0, ZGiocatore + 4.0, GiocatoreX + 9.0, ZGiocatore + 4.0, &HCCFFFF)

            Dim fiamma = 7.0 + 5.0 * Math.Abs(Math.Sin(_fase * 24.0))
            Linea(t, GiocatoreX - 14.0, ZGiocatore - 24.0, GiocatoreX - 10.0, ZGiocatore - 24.0 - fiamma, &HFFB040)
            Linea(t, GiocatoreX + 14.0, ZGiocatore - 24.0, GiocatoreX + 10.0, ZGiocatore - 24.0 - fiamma, &HFFB040)
        End Sub

        Private Shared Sub DisegnaAnello(t As List(Of Tratto), cx As Double, cz As Double,
                                         raggio As Double, colore As Integer)
            Const n As Integer = 20
            For i = 0 To n - 1
                Dim a1 = Math.PI * 2.0 * i / n
                Dim a2 = Math.PI * 2.0 * (i + 1) / n
                Linea(t, cx + Math.Cos(a1) * raggio, cz + Math.Sin(a1) * raggio,
                         cx + Math.Cos(a2) * raggio, cz + Math.Sin(a2) * raggio, colore)
            Next
        End Sub

        Private Function ColoreFungo(c As Integer, r As Integer) As Integer
            If _velenoso(c, r) Then Return &HFF40FF
            Dim col As Integer
            Select Case (c * 3 + r * 5) Mod 4
                Case 0 : col = &HFF7A6A
                Case 1 : col = &HFFB25A
                Case 2 : col = &HE07AFF
                Case Else : col = &H6AA8FF
            End Select
            If _vitaFungo(c, r) <= 1 Then col = Scurisci(col, 0.55)
            Return col
        End Function

        Private Shared Function Scurisci(colore As Integer, k As Double) As Integer
            Dim r = CInt(((colore >> 16) And &HFF) * k)
            Dim g = CInt(((colore >> 8) And &HFF) * k)
            Dim b = CInt((colore And &HFF) * k)
            Return (r << 16) Or (g << 8) Or b
        End Function

        Private Shared Sub Linea(t As List(Of Tratto), x1 As Double, z1 As Double, x2 As Double, z2 As Double, colore As Integer)
            t.Add(New Tratto(New Vettore3(x1, z1, 0.0), New Vettore3(x2, z2, 0.0), colore))
        End Sub

        Private Shared Sub AggiungiRettangolo(t As List(Of Tratto), x1 As Double, z1 As Double, x2 As Double, z2 As Double, colore As Integer)
            Linea(t, x1, z1, x2, z1, colore)
            Linea(t, x2, z1, x2, z2, colore)
            Linea(t, x2, z2, x1, z2, colore)
            Linea(t, x1, z2, x1, z1, colore)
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
                        Linea(t, x1, z, x2, z, colore)
                    Else
                        c += 1
                    End If
                End While
            Next
        End Sub

        Private Shared Sub DisegnaFungo(t As List(Of Tratto), cx As Double, cz As Double, colore As Integer)
            Dim scala = 4.8
            Dim cima = cz + 18.0
            DisegnaPixel(t, cx, cima, scala, FungoPattern, colore)

            Dim gambo = Scurisci(colore, 0.50)
            Dim baseGambo = cima - FungoPattern.Length * scala
            Linea(t, cx - 5.0, baseGambo, cx - 5.0, cz - 18.0, gambo)
            Linea(t, cx + 5.0, baseGambo, cx + 5.0, cz - 18.0, gambo)

            Dim luce = Scurisci(colore, 0.45)
            luce = (luce Or &H404040)
            Linea(t, cx - 9.0, cima - 8.0, cx - 5.0, cima - 8.0, luce)
            Linea(t, cx + 3.0, cima - 15.0, cx + 7.0, cima - 15.0, luce)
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
                Linea(t, cx + Math.Cos(a) * rc, cz + Math.Sin(a) * rc, cx + Math.Cos(a) * lung, cz + Math.Sin(a) * lung, col)
            Next
            Dim anello = 18.0 + 70.0 * p
            For i = 0 To n - 1
                Dim a1 = Math.PI * 2.0 * i / n
                Dim a2 = Math.PI * 2.0 * (i + 1) / n
                Linea(t, cx + Math.Cos(a1) * anello, cz + Math.Sin(a1) * anello, cx + Math.Cos(a2) * anello, cz + Math.Sin(a2) * anello, col)
            Next
        End Sub

    End Class

End Namespace
