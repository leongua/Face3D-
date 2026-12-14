' DonkeyKong.vb: platform arcade a schermata fissa sul piano XZ, con scale e barili.
' Il motore produce tratti wireframe indipendenti dalle API CAD.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic

Namespace Face3D

    ''' <summary>Donkey Kong a schermata fissa: piattaforme, scale, salto e barili.</summary>
    Public NotInheritable Class DonkeyKong

        Public Const XMax As Double = 600.0
        Public Const ZMin As Double = -420.0
        Public Const ZMax As Double = 420.0

        Private Const LivelliMassimi As Integer = 4
        Private Const NumeroPiattaforme As Integer = 4
        Private Const VelocitaGiocatore As Double = 270.0
        Private Const VelocitaScala As Double = 210.0
        Private Const VelocitaSalto As Double = 480.0
        Private Const Gravita As Double = 980.0
        Private Const IntervalloBarili As Double = 1.65

        Private Shared ReadOnly AltezzePiattaforme() As Double = {-315.0, -125.0, 65.0, 255.0}
        Private Shared ReadOnly PendenzePiattaforme() As Double = {-0.055, 0.055, -0.055, 0.055}
        Private Shared ReadOnly PosizioniScale(,) As Double = {
            {-430.0, -90.0, 260.0, 470.0},
            {-470.0, -170.0, 150.0, 430.0},
            {-420.0, -60.0, 300.0, 500.0}
        }

        Private Shared ReadOnly MarioFermo() As String = {
            "...RRR...", "..RRRRR..", "...SSS...", "..SSSSS..", ".KSSSSSK.", "..BBBBB..",
            "..BBYBB..", "...BBB...", "..BB.BB..", ".BBB.BBB."
        }
        Private Shared ReadOnly MarioPasso() As String = {
            "...RRR...", "..RRRRR..", "...SSS...", "..SSSSS..", ".KSSSSSK.", "..BBBBB..",
            "..BBYBB..", "...BBB...", ".BBB.....", "...BBBBB."
        }
        Private Shared ReadOnly KongFigura() As String = {
            "...KKKKKK...", ".KKKKKKKKKK.", "KKKYYKKYYKKK", "KKKYYKKYYKKK", ".KKKKKKKKKK.",
            "..KDDDDDDK..", ".KKDDDDDDKK.", "KKKKKKKKKKKK", ".KKKKKKKKKK.", "..KK....KK.."
        }
        Private Shared ReadOnly PaulineFigura() As String = {
            "...PPPP...", "..PPPPPP..", "..SSSSSS..", "...SSSS...", "..PPPPPP..",
            ".PPPPPPPP.", "..PP..PP..", "..PP..PP..", ".PP....PP."
        }

        Private Structure Scala
            Public X As Double
            Public LivelloBasso As Integer
        End Structure

        Private Structure Barile
            Public X As Double
            Public Livello As Integer
            Public Direzione As Integer
            Public Velocita As Double
            Public InCaduta As Boolean
            Public TempoCaduta As Double
            Public ZPartenza As Double
            Public ZArrivo As Double
            Public BonusSalto As Boolean
            Public Tipo As Integer
        End Structure

        Private Structure Ascensore
            Public X As Double
            Public Z As Double
            Public Direzione As Integer
            Public Pausa As Double
        End Structure

        Private Structure Rivetto
            Public X As Double
            Public Livello As Integer
            Public Rimosso As Boolean
        End Structure

        Private ReadOnly _scale As New List(Of Scala)
        Private ReadOnly _barili As New List(Of Barile)
        Private ReadOnly _ascensori As New List(Of Ascensore)
        Private ReadOnly _rivetti As New List(Of Rivetto)
        Private ReadOnly _rnd As New Random()

        Private _giocatoreX As Double = -520.0
        Private _livelloGiocatore As Integer
        Private _inputX As Double
        Private _inputZ As Double
        Private _suScala As Boolean
        Private _scalaGiocatore As Integer = -1
        Private _suAscensore As Boolean
        Private _ascensoreGiocatore As Integer = -1
        Private _zScala As Double
        Private _altezzaSalto As Double
        Private _velocitaSalto As Double
        Private _invulnerabile As Double
        Private _martelloTempo As Double
        Private _martelloPreso As Boolean
        Private _tempoBarili As Double
        Private _fase As Double

        Public Property Vite As Integer = 3
        Public Property Punteggio As Integer
        Public Property Livello As Integer = 1
        Public Property Stato As StatoGioco = StatoGioco.InCorso
        Public ReadOnly Property BariliPresenti As Integer
            Get
                Return _barili.Count
            End Get
        End Property
        Public ReadOnly Property PericoliPresenti As Integer
            Get
                Return _barili.Count
            End Get
        End Property
        Public ReadOnly Property RivettiRimasti As Integer
            Get
                Dim rimasti = 0
                For Each r In _rivetti
                    If Not r.Rimosso Then rimasti += 1
                Next
                Return rimasti
            End Get
        End Property
        Public ReadOnly Property FaseDescrizione As String
            Get
                Select Case FaseAttuale()
                    Case 0 : Return "25 m - barili"
                    Case 1 : Return "50 m - nastri e vasche"
                    Case 2 : Return "75 m - ascensori"
                    Case Else : Return "100 m - rivetti"
                End Select
            End Get
        End Property
        Public ReadOnly Property SuScala As Boolean
            Get
                Return _suScala
            End Get
        End Property

        Public Sub New()
            NuovaPartita()
        End Sub

        Public Sub NuovaPartita()
            _barili.Clear()
            _giocatoreX = -520.0
            _livelloGiocatore = 0
            _inputX = 0.0
            _inputZ = 0.0
            _suScala = False
            _scalaGiocatore = -1
            _suAscensore = False
            _ascensoreGiocatore = -1
            _altezzaSalto = 0.0
            _velocitaSalto = 0.0
            _invulnerabile = 0.0
            _martelloTempo = 0.0
            _martelloPreso = False
            _tempoBarili = 1.2
            _fase = 0.0
            Livello = 1
            Punteggio = 0
            Vite = 3
            Stato = StatoGioco.InCorso
            PreparaLivello()
        End Sub

        Private Function FaseAttuale() As Integer
            Return (Livello - 1) Mod 4
        End Function

        Private Sub PreparaLivello()
            _scale.Clear()
            _ascensori.Clear()
            _rivetti.Clear()
            If FaseAttuale() <> 2 Then
                For indiceLivello = 0 To NumeroPiattaforme - 2
                    For i = 0 To PosizioniScale.GetLength(1) - 1
                        _scale.Add(New Scala With {.X = PosizioniScale(indiceLivello, i), .LivelloBasso = indiceLivello})
                    Next
                Next
            End If
            If FaseAttuale() = 2 Then
                _ascensori.Add(New Ascensore With {.X = -235.0, .Z = ZPiattaforma(0, -235.0), .Direzione = 1, .Pausa = 1.8})
                _ascensori.Add(New Ascensore With {.X = 235.0, .Z = ZPiattaforma(3, 235.0), .Direzione = -1, .Pausa = 1.8})
            ElseIf FaseAttuale() = 3 Then
                For indicePiano = 0 To NumeroPiattaforme - 1
                    _rivetti.Add(New Rivetto With {.X = -370.0, .Livello = indicePiano})
                    _rivetti.Add(New Rivetto With {.X = 370.0, .Livello = indicePiano})
                Next
            End If
        End Sub

        Public Sub Sinistra()
            _inputX = -1.0
        End Sub

        Public Sub Destra()
            _inputX = 1.0
        End Sub

        Public Sub FermaOrizzontale()
            _inputX = 0.0
        End Sub

        Public Sub Sali()
            _inputZ = 1.0
        End Sub

        Public Sub Scendi()
            _inputZ = -1.0
        End Sub

        Public Sub FermaVerticale()
            _inputZ = 0.0
        End Sub

        Public Sub Salta()
            If Stato <> StatoGioco.InCorso OrElse _suScala OrElse _suAscensore OrElse _altezzaSalto > 0.0 Then Return
            _velocitaSalto = VelocitaSalto
        End Sub

        Public Sub Avanza(dt As Double)
            If dt <= 0.0 OrElse Stato <> StatoGioco.InCorso Then Return
            If dt > 0.10 Then dt = 0.10
            _fase += dt
            If _invulnerabile > 0.0 Then _invulnerabile = Math.Max(0.0, _invulnerabile - dt)
            If _martelloTempo > 0.0 Then _martelloTempo = Math.Max(0.0, _martelloTempo - dt)

            AggiornaAscensori(dt)
            MuoviGiocatore(dt)
            RaccogliMartello()
            RaccogliRivetti()
            If HaRaggiuntoPauline() Then
                CompletaLivello()
                If Stato <> StatoGioco.InCorso Then Return
            End If

            AggiornaPericoli(dt)
            ControllaCollisioniPericoli()
        End Sub

        Private Sub MuoviGiocatore(dt As Double)
            If _suAscensore Then
                Dim piattaformaMobile = _ascensori(_ascensoreGiocatore)
                _giocatoreX = piattaformaMobile.X
                If _inputX <> 0.0 Then
                    For indicePiano = 0 To NumeroPiattaforme - 1
                        If Math.Abs(piattaformaMobile.Z - ZPiattaforma(indicePiano, piattaformaMobile.X)) <= 20.0 Then
                            _livelloGiocatore = indicePiano
                            _suAscensore = False
                            _ascensoreGiocatore = -1
                            _giocatoreX += _inputX * VelocitaGiocatore * dt
                            _giocatoreX = Clamp(_giocatoreX, -XMax + 42.0, XMax - 42.0)
                            Return
                        End If
                    Next
                End If
                Return
            End If

            If _suScala Then
                Dim scala = _scale(_scalaGiocatore)
                Dim basso = ZPiattaforma(scala.LivelloBasso, scala.X)
                Dim alto = ZPiattaforma(scala.LivelloBasso + 1, scala.X)
                _zScala += _inputZ * VelocitaScala * dt
                If _zScala >= alto Then
                    _zScala = alto
                    _livelloGiocatore = scala.LivelloBasso + 1
                    _suScala = False
                    _scalaGiocatore = -1
                ElseIf _zScala <= basso Then
                    _zScala = basso
                    _livelloGiocatore = scala.LivelloBasso
                    _suScala = False
                    _scalaGiocatore = -1
                End If
                Return
            End If

            If _inputZ <> 0.0 AndAlso _velocitaSalto <= 0.0 AndAlso _altezzaSalto <= 0.0 Then
                AgganciaAscensore()
                If _suAscensore Then Return
                AgganciaScala()
                If _suScala Then Return
            End If

            _giocatoreX += _inputX * VelocitaGiocatore * dt
            If FaseAttuale() = 1 AndAlso _altezzaSalto <= 0.0 Then
                _giocatoreX += DirezioneNastro(_livelloGiocatore) * 68.0 * dt
            End If
            _giocatoreX = Clamp(_giocatoreX, -XMax + 42.0, XMax - 42.0)

            If _velocitaSalto <> 0.0 OrElse _altezzaSalto > 0.0 Then
                _altezzaSalto += _velocitaSalto * dt
                _velocitaSalto -= Gravita * dt
                If _altezzaSalto <= 0.0 Then
                    _altezzaSalto = 0.0
                    _velocitaSalto = 0.0
                End If
            End If
        End Sub

        Private Sub AggiornaAscensori(dt As Double)
            For i = 0 To _ascensori.Count - 1
                Dim piattaformaMobile = _ascensori(i)
                Dim minimo = ZPiattaforma(0, piattaformaMobile.X)
                Dim massimo = ZPiattaforma(NumeroPiattaforme - 1, piattaformaMobile.X)
                If piattaformaMobile.Pausa > 0.0 Then
                    piattaformaMobile.Pausa = Math.Max(0.0, piattaformaMobile.Pausa - dt)
                Else
                    piattaformaMobile.Z += piattaformaMobile.Direzione * 50.0 * dt
                    If piattaformaMobile.Z >= massimo Then
                        piattaformaMobile.Z = massimo
                        piattaformaMobile.Direzione = -1
                        piattaformaMobile.Pausa = 1.0
                    ElseIf piattaformaMobile.Z <= minimo Then
                        piattaformaMobile.Z = minimo
                        piattaformaMobile.Direzione = 1
                        piattaformaMobile.Pausa = 1.0
                    End If
                End If
                _ascensori(i) = piattaformaMobile

                If _suAscensore AndAlso _ascensoreGiocatore = i Then
                    If piattaformaMobile.Z <= minimo + 0.5 Then
                        _livelloGiocatore = 0
                        _suAscensore = False
                        _ascensoreGiocatore = -1
                    ElseIf piattaformaMobile.Z >= massimo - 0.5 Then
                        _livelloGiocatore = NumeroPiattaforme - 1
                        _suAscensore = False
                        _ascensoreGiocatore = -1
                    End If
                End If
            Next
        End Sub

        Private Sub AgganciaAscensore()
            If FaseAttuale() <> 2 Then Return
            For i = 0 To _ascensori.Count - 1
                Dim piattaformaMobile = _ascensori(i)
                If Math.Abs(piattaformaMobile.X - _giocatoreX) > 58.0 Then Continue For
                If Math.Abs(piattaformaMobile.Z - ZPiattaforma(_livelloGiocatore, piattaformaMobile.X)) > 62.0 Then Continue For
                _giocatoreX = piattaformaMobile.X
                _suAscensore = True
                _ascensoreGiocatore = i
                Return
            Next
        End Sub

        Private Function DirezioneNastro(livello As Integer) As Integer
            Return If(livello Mod 2 = 0, 1, -1)
        End Function

        Private Sub AgganciaScala()
            Dim livelloBasso = If(_inputZ > 0.0, _livelloGiocatore, _livelloGiocatore - 1)
            If livelloBasso < 0 OrElse livelloBasso >= NumeroPiattaforme - 1 Then Return

            Dim migliore = -1
            Dim distanza = 38.0
            For i = 0 To _scale.Count - 1
                If _scale(i).LivelloBasso <> livelloBasso Then Continue For
                Dim d = Math.Abs(_scale(i).X - _giocatoreX)
                If d < distanza Then
                    distanza = d
                    migliore = i
                End If
            Next
            If migliore < 0 Then Return

            _suScala = True
            _scalaGiocatore = migliore
            _giocatoreX = _scale(migliore).X
            _altezzaSalto = 0.0
            _velocitaSalto = 0.0
            _zScala = If(_inputZ > 0.0,
                         ZPiattaforma(livelloBasso, _giocatoreX),
                         ZPiattaforma(livelloBasso + 1, _giocatoreX))
        End Sub

        Private Sub AggiornaPericoli(dt As Double)
            _tempoBarili -= dt
            If _tempoBarili <= 0.0 AndAlso _barili.Count < 9 Then
                CreaPericolo()
                Dim intervallo = IntervalloBarili - (Livello - 1) * 0.12
                If FaseAttuale() = 1 Then intervallo += 0.3
                _tempoBarili = Math.Max(0.82, intervallo)
            End If

            Dim i = 0
            While i < _barili.Count
                Dim b = _barili(i)
                If b.InCaduta Then
                    b.TempoCaduta -= dt
                    If b.TempoCaduta <= 0.0 Then
                        b.Livello -= 1
                        If b.Livello < 0 Then
                            Punteggio += 100
                            _barili.RemoveAt(i)
                            Continue While
                        End If
                        b.InCaduta = False
                        b.BonusSalto = False
                    End If
                Else
                    Dim xPrecedente = b.X
                    Dim direzioneMovimento = If(b.Tipo = 1 AndAlso FaseAttuale() = 1,
                                                DirezioneNastro(b.Livello), b.Direzione)
                    b.X += direzioneMovimento * b.Velocita * dt
                    If b.Tipo = 0 AndAlso b.Livello = _livelloGiocatore AndAlso _altezzaSalto > 48.0 AndAlso Not b.BonusSalto AndAlso
                       ((b.Direzione > 0 AndAlso xPrecedente < _giocatoreX AndAlso b.X >= _giocatoreX) OrElse
                        (b.Direzione < 0 AndAlso xPrecedente > _giocatoreX AndAlso b.X <= _giocatoreX)) Then
                        b.BonusSalto = True
                        Punteggio += 100
                    End If

                    If ProvaDiscesaScala(b, xPrecedente) Then
                        _barili(i) = b
                        i += 1
                        Continue While
                    End If

                    If b.X < -XMax + 35.0 OrElse b.X > XMax - 35.0 Then
                        If b.Livello = 0 Then
                            Punteggio += 100
                            _barili.RemoveAt(i)
                            Continue While
                        End If
                        b.InCaduta = True
                        b.TempoCaduta = 0.32
                        b.ZPartenza = ZPiattaforma(b.Livello, b.X) + 18.0
                        b.ZArrivo = ZPiattaforma(b.Livello - 1, b.X) + 18.0
                        b.Direzione = -b.Direzione
                    End If
                End If
                _barili(i) = b
                i += 1
            End While
        End Sub

        Private Function ProvaDiscesaScala(ByRef b As Barile, xPrecedente As Double) As Boolean
            If FaseAttuale() <> 0 OrElse b.Tipo <> 0 OrElse b.Livello <= 0 Then Return False
            Dim xMin = Math.Min(xPrecedente, b.X)
            Dim xMax = Math.Max(xPrecedente, b.X)
            For Each scala In _scale
                If scala.LivelloBasso <> b.Livello - 1 Then Continue For
                If xMax < scala.X - 20.0 OrElse xMin > scala.X + 20.0 Then Continue For
                If _rnd.NextDouble() >= 0.08 Then Continue For
                b.X = scala.X
                b.InCaduta = True
                b.TempoCaduta = 0.45
                b.ZPartenza = ZPiattaforma(b.Livello, b.X) + 18.0
                b.ZArrivo = ZPiattaforma(b.Livello - 1, b.X) + 18.0
                Return True
            Next
            Return False
        End Function

        Private Sub CreaPericolo()
            Dim direzione = -1
            Dim x = 438.0
            Dim b As New Barile With {
                .X = x,
                .Livello = NumeroPiattaforme - 1,
                .Direzione = direzione,
                .Velocita = 175.0 + Livello * 22.0 + _rnd.NextDouble() * 35.0,
                .InCaduta = False,
                .TempoCaduta = 0.0,
                .BonusSalto = False,
                .Tipo = If(FaseAttuale() = 0, 0, If(FaseAttuale() = 1, 1, 2))
            }
            If b.Tipo <> 0 Then b.Velocita *= 0.82
            _barili.Add(b)
        End Sub

        Private Sub ControllaCollisioniPericoli()
            Dim zPiedi = ZGiocatore()
            Dim zTesta = zPiedi + If(_suScala, 62.0, 76.0)
            For i = _barili.Count - 1 To 0 Step -1
                Dim b = _barili(i)
                If Math.Abs(b.X - _giocatoreX) > 38.0 Then Continue For
                Dim altezzaBarile = ZBarile(b)
                If zPiedi > altezzaBarile + 22.0 OrElse zTesta < altezzaBarile - 22.0 Then Continue For

                If _martelloTempo > 0.0 Then
                    _barili.RemoveAt(i)
                    Punteggio += 300
                    Continue For
                End If
                If _invulnerabile > 0.0 Then Continue For
                PerdiVita()
                Return
            Next
        End Sub

        Private Sub PerdiVita()
            Vite -= 1
            _barili.Clear()
            _tempoBarili = 1.2
            _giocatoreX = -520.0
            _livelloGiocatore = 0
            _suScala = False
            _scalaGiocatore = -1
            _suAscensore = False
            _ascensoreGiocatore = -1
            _altezzaSalto = 0.0
            _velocitaSalto = 0.0
            _invulnerabile = 1.7
            _martelloTempo = 0.0
            _martelloPreso = False
            If Vite <= 0 Then
                Vite = 0
                Stato = StatoGioco.Perso
                _inputX = 0.0
                _inputZ = 0.0
            End If
        End Sub

        Private Sub RaccogliMartello()
            If _martelloPreso OrElse _suScala Then Return
            If _livelloGiocatore <> 1 OrElse Math.Abs(_giocatoreX - 120.0) > 34.0 OrElse _altezzaSalto > 20.0 Then Return
            _martelloPreso = True
            _martelloTempo = 8.0
        End Sub

        Private Function HaRaggiuntoPauline() As Boolean
            If FaseAttuale() = 3 Then Return RivettiRimasti = 0
            Return Not _suScala AndAlso _livelloGiocatore = NumeroPiattaforme - 1 AndAlso
                   Math.Abs(_giocatoreX + 500.0) < 48.0
        End Function

        Private Sub CompletaLivello()
            Punteggio += 5000
            Livello += 1
            If Livello > LivelliMassimi Then
                Livello = LivelliMassimi
                _barili.Clear()
                Stato = StatoGioco.Vinto
                _inputX = 0.0
                _inputZ = 0.0
                Return
            End If
            _barili.Clear()
            _giocatoreX = -520.0
            _livelloGiocatore = 0
            _suScala = False
            _scalaGiocatore = -1
            _suAscensore = False
            _ascensoreGiocatore = -1
            _altezzaSalto = 0.0
            _velocitaSalto = 0.0
            _invulnerabile = 1.0
            _martelloTempo = 0.0
            _martelloPreso = False
            _tempoBarili = 1.2
            PreparaLivello()
        End Sub

        Private Sub RaccogliRivetti()
            If FaseAttuale() <> 3 OrElse _suScala OrElse _suAscensore OrElse _altezzaSalto > 18.0 Then Return
            For i = 0 To _rivetti.Count - 1
                Dim r = _rivetti(i)
                If r.Rimosso OrElse r.Livello <> _livelloGiocatore OrElse Math.Abs(r.X - _giocatoreX) > 32.0 Then Continue For
                r.Rimosso = True
                _rivetti(i) = r
                Punteggio += 500
            Next
        End Sub

        Private Function ZPiattaforma(livello As Integer, x As Double) As Double
            Dim altezza = AltezzePiattaforme(livello)
            Dim pendenza = PendenzePiattaforme(livello)
            Select Case FaseAttuale()
                Case 1
                    Dim variazioni() As Double = {-12.0, 18.0, -16.0, 10.0}
                    altezza += variazioni(livello)
                    pendenza = -pendenza
                Case 2
                    Dim variazioni() As Double = {0.0, -22.0, 18.0, -8.0}
                    altezza += variazioni(livello)
                    pendenza *= 0.65
                Case 3
                    Dim variazioni() As Double = {0.0, 12.0, -8.0, 6.0}
                    altezza += variazioni(livello)
            End Select
            Return altezza + pendenza * x
        End Function

        Private Function ZGiocatore() As Double
            If _suAscensore Then Return _ascensori(_ascensoreGiocatore).Z + 12.0
            If _suScala Then Return _zScala
            Return ZPiattaforma(_livelloGiocatore, _giocatoreX) + _altezzaSalto
        End Function

        Private Function ZBarile(b As Barile) As Double
            If b.InCaduta Then
                Dim p = 1.0 - b.TempoCaduta / 0.32
                Return b.ZPartenza + (b.ZArrivo - b.ZPartenza) * Clamp(p, 0.0, 1.0)
            End If
            Return ZPiattaforma(b.Livello, b.X) + 18.0
        End Function

        Public Function Fotogramma() As List(Of Tratto)
            Dim t As New List(Of Tratto)
            DisegnaSfondo(t)
            DisegnaScale(t)
            DisegnaPiattaforme(t)
            If FaseAttuale() = 1 Then DisegnaNastri(t)
            If FaseAttuale() = 2 Then DisegnaAscensori(t)
            If FaseAttuale() = 3 Then DisegnaRivetti(t)
            DisegnaKong(t)
            DisegnaPauline(t)
            If Not _martelloPreso AndAlso _livelloGiocatore >= 0 Then DisegnaMartello(t, 120.0, ZPiattaforma(1, 120.0))
            For Each b In _barili
                DisegnaPericolo(t, b)
            Next
            If _invulnerabile <= 0.0 OrElse CInt(_fase * 14.0) Mod 2 = 0 Then DisegnaMario(t)
            If _martelloTempo > 0.0 Then DisegnaMartello(t, _giocatoreX + 25.0, ZGiocatore() + 38.0)
            DisegnaHud(t)
            Return t
        End Function

        Private Shared Sub DisegnaSfondo(t As List(Of Tratto))
            Rettangolo(t, -XMax, ZMin, XMax, ZMax, &H304050)
            Segmento(t, -XMax + 14.0, ZMin + 18.0, XMax - 14.0, ZMin + 18.0, &H203040)
        End Sub

        Private Sub DisegnaPiattaforme(t As List(Of Tratto))
            For indiceLivello = 0 To NumeroPiattaforme - 1
                Dim colore = If(indiceLivello = 3, &HFFB040, &H60C8E8)
                Dim x1 = -XMax + 32.0, x2 = XMax - 32.0
                Segmento(t, x1, ZPiattaforma(indiceLivello, x1), x2, ZPiattaforma(indiceLivello, x2), colore)
                Segmento(t, x1, ZPiattaforma(indiceLivello, x1) - 15.0, x2, ZPiattaforma(indiceLivello, x2) - 15.0, &H407898)
                For x = -500.0 To 500.0 Step 100.0
                    Segmento(t, x, ZPiattaforma(indiceLivello, x) - 2.0,
                             x + 34.0, ZPiattaforma(indiceLivello, x) - 13.0, &H306078)
                Next
            Next
        End Sub

        Private Sub DisegnaNastri(t As List(Of Tratto))
            For indicePiano = 0 To NumeroPiattaforme - 1
                Dim verso = DirezioneNastro(indicePiano)
                For x = -500.0 To 440.0 Step 80.0
                    Dim z = ZPiattaforma(indicePiano, x) - 23.0
                    Dim punta = x + If(verso > 0, 18.0, -18.0)
                    Segmento(t, x, z, punta, z, &HFFE080)
                    Segmento(t, punta, z, punta - verso * 8.0, z + 6.0, &HFFE080)
                    Segmento(t, punta, z, punta - verso * 8.0, z - 6.0, &HFFE080)
                Next
            Next
        End Sub

        Private Sub DisegnaAscensori(t As List(Of Tratto))
            For Each piattaformaMobile In _ascensori
                Segmento(t, piattaformaMobile.X - 45.0, ZPiattaforma(0, piattaformaMobile.X), piattaformaMobile.X - 45.0,
                         ZPiattaforma(3, piattaformaMobile.X), &H607080)
                Segmento(t, piattaformaMobile.X + 45.0, ZPiattaforma(0, piattaformaMobile.X), piattaformaMobile.X + 45.0,
                         ZPiattaforma(3, piattaformaMobile.X), &H607080)
                Rettangolo(t, piattaformaMobile.X - 40.0, piattaformaMobile.Z, piattaformaMobile.X + 40.0, piattaformaMobile.Z + 12.0, &HFFE080)
                Segmento(t, piattaformaMobile.X - 34.0, piattaformaMobile.Z + 5.0, piattaformaMobile.X + 34.0, piattaformaMobile.Z + 5.0, &HFFFFFF)
            Next
        End Sub

        Private Sub DisegnaRivetti(t As List(Of Tratto))
            For Each r In _rivetti
                If r.Rimosso Then Continue For
                Dim z = ZPiattaforma(r.Livello, r.X) - 10.0
                Cerchio(t, r.X, z, 8.0, &HFFE080)
                Segmento(t, r.X - 4.0, z, r.X + 4.0, z, &HFFFFFF)
                Segmento(t, r.X, z - 4.0, r.X, z + 4.0, &HFFFFFF)
            Next
        End Sub

        Private Sub DisegnaScale(t As List(Of Tratto))
            For Each s In _scale
                Dim z1 = ZPiattaforma(s.LivelloBasso, s.X)
                Dim z2 = ZPiattaforma(s.LivelloBasso + 1, s.X)
                Segmento(t, s.X - 16.0, z1, s.X - 16.0, z2, &HFFD060)
                Segmento(t, s.X + 16.0, z1, s.X + 16.0, z2, &HFFD060)
                Dim z = z1 + 12.0
                While z < z2 - 4.0
                    Segmento(t, s.X - 16.0, z, s.X + 16.0, z, &HFFC040)
                    z += 22.0
                End While
            Next
        End Sub

        Private Sub DisegnaPericolo(t As List(Of Tratto), b As Barile)
            Dim z = ZBarile(b)
            If b.Tipo = 1 Then
                Segmento(t, b.X - 25.0, z - 14.0, b.X - 18.0, z + 13.0, &HC0C0C0)
                Segmento(t, b.X - 18.0, z + 13.0, b.X + 18.0, z + 13.0, &HC0C0C0)
                Segmento(t, b.X + 18.0, z + 13.0, b.X + 25.0, z - 14.0, &HC0C0C0)
                Segmento(t, b.X + 25.0, z - 14.0, b.X - 25.0, z - 14.0, &HC0C0C0)
                Segmento(t, b.X - 17.0, z + 5.0, b.X + 17.0, z + 5.0, &H80E8FF)
                Segmento(t, b.X - 15.0, z - 8.0, b.X - 9.0, z + 5.0, &HFFFFFF)
                Segmento(t, b.X + 5.0, z - 8.0, b.X + 11.0, z + 5.0, &HFFFFFF)
                Return
            ElseIf b.Tipo = 2 Then
                Cerchio(t, b.X, z, 21.0, &HFF6020)
                Cerchio(t, b.X, z, 13.0, &HFFE040)
                Segmento(t, b.X - 8.0, z - 2.0, b.X + 5.0, z + 8.0, &HFFFFFF)
                Return
            End If
            Cerchio(t, b.X, z, 20.0, &HC08040)
            Cerchio(t, b.X, z, 15.0, &H805020)
            Segmento(t, b.X - 17.0, z - 7.0, b.X + 17.0, z - 7.0, &HFFE080)
            Segmento(t, b.X - 17.0, z + 7.0, b.X + 17.0, z + 7.0, &HFFE080)
            Dim a = _fase * b.Direzione * 5.0
            Segmento(t, b.X, z, b.X + Math.Cos(a) * 12.0, z + Math.Sin(a) * 12.0, &HFFFFFF)
        End Sub

        Private Sub DisegnaMario(t As List(Of Tratto))
            Dim piedi = ZGiocatore()
            Dim pattern = If(Math.Abs(_inputX) > 0.0 AndAlso CInt(_fase * 10.0) Mod 2 = 0, MarioPasso, MarioFermo)
            DisegnaPixel(t, _giocatoreX, piedi, pattern, 8.0)
        End Sub

        Private Sub DisegnaKong(t As List(Of Tratto))
            DisegnaPixel(t, 478.0, ZPiattaforma(3, 478.0), KongFigura, 9.0)
        End Sub

        Private Sub DisegnaPauline(t As List(Of Tratto))
            DisegnaPixel(t, -500.0, ZPiattaforma(3, -500.0), PaulineFigura, 8.0)
        End Sub

        Private Sub DisegnaMartello(t As List(Of Tratto), x As Double, z As Double)
            Segmento(t, x, z - 18.0, x + 17.0, z + 12.0, &HFFE060)
            Segmento(t, x - 8.0, z + 10.0, x + 19.0, z + 25.0, &HFFE060)
            Segmento(t, x - 11.0, z + 7.0, x + 7.0, z + 27.0, &HFFFFFF)
            Segmento(t, x + 7.0, z + 27.0, x + 22.0, z + 13.0, &HFFFFFF)
        End Sub

        Private Sub DisegnaHud(t As List(Of Tratto))
            Testo(t, -550.0, 394.0, "SCORE " & Punteggio.ToString("000000"), &HFFFFFF, 4.0)
            Testo(t, -80.0, 394.0, "STAGE " & Livello.ToString("00"), &HFFE080, 4.0)
            Testo(t, 340.0, 394.0, "VITE " & Vite.ToString(), &H80E8FF, 4.0)
            If FaseAttuale() = 3 Then
                Testo(t, -88.0, -380.0, "RIVETTI " & (8 - RivettiRimasti).ToString() & "/8", &HFFE080, 3.0)
            ElseIf _suAscensore Then
                Testo(t, -78.0, -380.0, "ASCENSORE", &HFFE080, 3.0)
            End If
            If _martelloTempo > 0.0 Then
                Segmento(t, -95.0, -390.0, 95.0, -390.0, &HFFE060)
            End If
        End Sub

        Private Shared Sub DisegnaPixel(t As List(Of Tratto), centroX As Double, baseZ As Double,
                                        pattern As String(), cella As Double)
            Dim colori As New Dictionary(Of Char, Integer) From {
                {"R"c, &HE03030}, {"B"c, &H3060D0}, {"S"c, &HFFC080}, {"Y"c, &HFFE040},
                {"K"c, &H704020}, {"D"c, &H302018}, {"P"c, &HFF70B0}
            }
            Dim larghezza = pattern(0).Length * cella
            For r = 0 To pattern.Length - 1
                For c = 0 To pattern(r).Length - 1
                    Dim colore As Integer
                    If colori.TryGetValue(pattern(r)(c), colore) Then
                        Dim x1 = centroX - larghezza / 2.0 + c * cella
                        Dim z1 = baseZ + (pattern.Length - 1 - r) * cella
                        Rettangolo(t, x1, z1, x1 + cella, z1 + cella, colore)
                    End If
                Next
            Next
        End Sub

        Private Shared Sub Rettangolo(t As List(Of Tratto), x1 As Double, z1 As Double,
                                      x2 As Double, z2 As Double, colore As Integer)
            Segmento(t, x1, z1, x2, z1, colore)
            Segmento(t, x2, z1, x2, z2, colore)
            Segmento(t, x2, z2, x1, z2, colore)
            Segmento(t, x1, z2, x1, z1, colore)
        End Sub

        Private Shared Sub Cerchio(t As List(Of Tratto), x As Double, z As Double, r As Double, colore As Integer)
            Const punti As Integer = 12
            For i = 0 To punti - 1
                Dim a1 = i * 2.0 * Math.PI / punti
                Dim a2 = (i + 1) * 2.0 * Math.PI / punti
                Segmento(t, x + Math.Cos(a1) * r, z + Math.Sin(a1) * r,
                         x + Math.Cos(a2) * r, z + Math.Sin(a2) * r, colore)
            Next
        End Sub

        Private Shared Sub Testo(t As List(Of Tratto), x0 As Double, z0 As Double,
                                 testo As String, colore As Integer, scala As Double)
            Dim x = x0
            For Each ch In testo.ToUpperInvariant()
                Dim pattern As String() = Glifo(ch)
                If pattern IsNot Nothing Then
                    For r = 0 To pattern.Length - 1
                        For c = 0 To pattern(r).Length - 1
                            If pattern(r)(c) = "#"c Then
                                Segmento(t, x + c * scala, z0 - r * scala,
                                         x + (c + 1) * scala, z0 - r * scala, colore)
                            End If
                        Next
                    Next
                End If
                x += 4.0 * scala
            Next
        End Sub

        Private Shared Function Glifo(ch As Char) As String()
            Select Case ch
                Case "0"c : Return {"###", "#.#", "#.#", "#.#", "###"}
                Case "1"c : Return {".#.", "##.", ".#.", ".#.", "###"}
                Case "2"c : Return {"###", "..#", "###", "#..", "###"}
                Case "3"c : Return {"###", "..#", "###", "..#", "###"}
                Case "4"c : Return {"#.#", "#.#", "###", "..#", "..#"}
                Case "5"c : Return {"###", "#..", "###", "..#", "###"}
                Case "6"c : Return {"###", "#..", "###", "#.#", "###"}
                Case "7"c : Return {"###", "..#", "..#", "..#", "..#"}
                Case "8"c : Return {"###", "#.#", "###", "#.#", "###"}
                Case "9"c : Return {"###", "#.#", "###", "..#", "###"}
                Case "A"c : Return {"###", "#.#", "###", "#.#", "#.#"}
                Case "C"c : Return {"###", "#..", "#..", "#..", "###"}
                Case "E"c : Return {"###", "#..", "##.", "#..", "###"}
                Case "G"c : Return {"###", "#..", "#.#", "#.#", "###"}
                Case "I"c : Return {"###", ".#.", ".#.", ".#.", "###"}
                Case "L"c : Return {"#..", "#..", "#..", "#..", "###"}
                Case "O"c : Return {"###", "#.#", "#.#", "#.#", "###"}
                Case "R"c : Return {"###", "#.#", "##.", "#.#", "#.#"}
                Case "S"c : Return {"###", "#..", "###", "..#", "###"}
                Case "T"c : Return {"###", ".#.", ".#.", ".#.", ".#."}
                Case "V"c : Return {"#.#", "#.#", "#.#", "#.#", ".#."}
                Case " "c : Return {"...", "...", "...", "...", "..."}
                Case Else : Return Nothing
            End Select
        End Function

        Private Shared Sub Segmento(t As List(Of Tratto), x1 As Double, z1 As Double,
                                    x2 As Double, z2 As Double, colore As Integer)
            t.Add(New Tratto(New Vettore3(x1, 0.0, z1), New Vettore3(x2, 0.0, z2), colore))
        End Sub

        Private Shared Function Clamp(v As Double, minimo As Double, massimo As Double) As Double
            Return Math.Max(minimo, Math.Min(massimo, v))
        End Function

    End Class

End Namespace
