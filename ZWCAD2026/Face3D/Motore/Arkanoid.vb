' Arkanoid.vb: Arkanoid in wireframe sul piano XY, con palla, racchetta, mattoni e capsule bonus.
' Il motore calcola lo stato e il fotogramma; il disegno CAD riceve solo tratti temporanei.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic

Namespace Face3D

    ''' <summary>Arkanoid wireframe: logica e rendering del gioco sul piano XY.</summary>
    Public NotInheritable Class Arkanoid

        Public Const XMax As Double = 600.0
        Public Const ZMin As Double = -420.0
        Public Const ZMax As Double = 420.0

        Private Const Colonne As Integer = 12
        Private Const Righe As Integer = 8
        Private Const LivelliMassimi As Integer = 10
        Private Const LarghezzaMattone As Double = 88.0
        Private Const AltezzaMattone As Double = 34.0
        Private Const SpazioMattone As Double = 10.0
        Private Const CentroRacchettaZ As Double = -345.0
        Private Const AltezzaRacchetta As Double = 18.0
        Private Const MezzaRacchetta As Double = 76.0
        Private Const RaggioPalla As Double = 11.0
        Private Const VelocitaRacchetta As Double = 900.0
        Private Const VelocitaBase As Double = 430.0
        Private Const VelocitaMassima As Double = 760.0
        Private Const DurataAllarga As Double = 12.0
        Private Const DurataLento As Double = 8.0
        Private Const MassimoVite As Integer = 9

        Private Enum TipoCapsula
            RacchettaLarga
            PallaLenta
            VitaExtra
        End Enum

        Private Structure Mattone
            Public X As Double
            Public Z As Double
            Public Vita As Integer
            Public VitaMassima As Integer
            Public Colore As Integer
        End Structure

        Private Structure Capsula
            Public X As Double
            Public Z As Double
            Public Tipo As TipoCapsula
        End Structure

        Private ReadOnly _mattoni As New List(Of Mattone)
        Private ReadOnly _capsule As New List(Of Capsula)
        Private ReadOnly _rnd As New Random()

        Private _racchettaX As Double
        Private _inputX As Double
        Private _pallaX As Double
        Private _pallaZ As Double
        Private _pallaVx As Double
        Private _pallaVz As Double
        Private _pallaAttaccata As Boolean
        Private _velocitaPalla As Double
        Private _tempoAllarga As Double
        Private _tempoLento As Double
        Private _fase As Double
        Private _prossimaVita As Integer = 10000

        Public Property Vite As Integer = 3
        Public Property Punteggio As Integer
        Public Property Livello As Integer = 1
        Public Property Stato As StatoGioco = StatoGioco.InCorso

        Public ReadOnly Property MattoniRimasti As Integer
            Get
                Return _mattoni.Count
            End Get
        End Property

        Public ReadOnly Property PallaInAttesa As Boolean
            Get
                Return _pallaAttaccata
            End Get
        End Property

        Public Sub New()
            NuovaPartita()
        End Sub

        Public Sub NuovaPartita()
            _racchettaX = 0.0
            _inputX = 0.0
            Punteggio = 0
            _prossimaVita = 10000
            Vite = 3
            Livello = 1
            Stato = StatoGioco.InCorso
            _tempoAllarga = 0.0
            _tempoLento = 0.0
            _fase = 0.0
            PreparaLivello()
        End Sub

        Private Sub PreparaLivello()
            _mattoni.Clear()
            _capsule.Clear()
            _velocitaPalla = Math.Min(VelocitaBase + (Livello - 1) * 22.0, VelocitaMassima)
            _pallaVx = 0.0
            _pallaVz = 0.0
            _pallaAttaccata = True
            AggiornaPosizionePalla()

            Dim larghezzaCampo = Colonne * LarghezzaMattone + (Colonne - 1) * SpazioMattone
            Dim xIniziale = -larghezzaCampo / 2.0 + LarghezzaMattone / 2.0
            Dim zAlto = 365.0 - AltezzaMattone / 2.0

            For r = 0 To Righe - 1
                For c = 0 To Colonne - 1
                    ' I livelli successivi cambiano il disegno, ma ogni mattoncino resta raggiungibile.
                    If Livello > 1 AndAlso ((r * 5 + c * 3 + Livello) Mod 19 = 0) Then Continue For

                    Dim vita = If(r < 2, 2, 1)
                    If Livello >= 4 AndAlso r = 0 Then vita = 3
                    Dim colore = ColoreRiga(r, vita)
                    _mattoni.Add(New Mattone With {
                        .X = xIniziale + c * (LarghezzaMattone + SpazioMattone),
                        .Z = zAlto - r * (AltezzaMattone + SpazioMattone),
                        .Vita = vita,
                        .VitaMassima = vita,
                        .Colore = colore
                    })
                Next
            Next
        End Sub

        Public Sub MuoviSinistra()
            _inputX = -1.0
        End Sub

        Public Sub MuoviDestra()
            _inputX = 1.0
        End Sub

        Public Sub Ferma()
            _inputX = 0.0
        End Sub

        Public Sub Lancia()
            If Stato <> StatoGioco.InCorso OrElse Not _pallaAttaccata Then Return
            _pallaAttaccata = False
            Dim velocita = VelocitaAttuale()
            _pallaVx = velocita * 0.18
            _pallaVz = Math.Sqrt(velocita * velocita - _pallaVx * _pallaVx)
        End Sub

        Public Sub Avanza(dt As Double)
            If dt <= 0.0 OrElse Stato <> StatoGioco.InCorso Then Return
            If dt > 0.10 Then dt = 0.10
            _fase += dt

            If _tempoAllarga > 0.0 Then _tempoAllarga = Math.Max(0.0, _tempoAllarga - dt)
            Dim eraLenta = _tempoLento > 0.0
            If eraLenta Then _tempoLento = Math.Max(0.0, _tempoLento - dt)
            If eraLenta AndAlso _tempoLento = 0.0 Then AdattaVelocitaPalla()

            Dim mezza = MezzaRacchettaCorrente()
            _racchettaX += _inputX * VelocitaRacchetta * dt
            _racchettaX = Clamp(_racchettaX, -XMax + mezza + 4.0, XMax - mezza - 4.0)

            AggiornaCapsule(dt)
            If _pallaAttaccata Then
                AggiornaPosizionePalla()
                Return
            End If

            Dim tempoRimanente = dt
            While tempoRimanente > 0.000001 AndAlso Not _pallaAttaccata AndAlso Stato = StatoGioco.InCorso
                Dim velocita = Math.Sqrt(_pallaVx * _pallaVx + _pallaVz * _pallaVz)
                If velocita < 0.001 Then Exit While
                Dim passo = Math.Min(tempoRimanente, 4.0 / velocita)
                MuoviPalla(passo)
                tempoRimanente -= passo
            End While
        End Sub

        Private Sub MuoviPalla(dt As Double)
            Dim zPrecedente = _pallaZ
            _pallaX += _pallaVx * dt
            _pallaZ += _pallaVz * dt

            If _pallaX - RaggioPalla < -XMax Then
                _pallaX = -XMax + RaggioPalla
                _pallaVx = Math.Abs(_pallaVx)
            ElseIf _pallaX + RaggioPalla > XMax Then
                _pallaX = XMax - RaggioPalla
                _pallaVx = -Math.Abs(_pallaVx)
            End If

            If _pallaZ + RaggioPalla >= ZMax Then
                _pallaZ = ZMax - RaggioPalla
                _pallaVz = -Math.Abs(_pallaVz)
            End If

            Dim bordoRacchetta = CentroRacchettaZ + AltezzaRacchetta / 2.0
            If _pallaVz < 0.0 AndAlso zPrecedente - RaggioPalla >= bordoRacchetta AndAlso
               _pallaZ - RaggioPalla <= bordoRacchetta AndAlso
               Math.Abs(_pallaX - _racchettaX) <= MezzaRacchettaCorrente() + RaggioPalla Then
                _pallaZ = bordoRacchetta + RaggioPalla
                RimbalzaSullaRacchetta()
                Return
            End If

            If ControllaCollisioneMattone() Then Return

            If _pallaZ + RaggioPalla < ZMin Then PerdiVita()
        End Sub

        Private Sub RimbalzaSullaRacchetta()
            Dim velocita = Math.Min(VelocitaAttuale() + 3.0, VelocitaMassima)
            Dim scarto = Clamp((_pallaX - _racchettaX) / MezzaRacchettaCorrente(), -1.0, 1.0)
            scarto += _inputX * 0.14
            scarto = Clamp(scarto, -1.0, 1.0)
            Dim angolo = scarto * 1.02
            _pallaVx = Math.Sin(angolo) * velocita
            _pallaVz = Math.Cos(angolo) * velocita
        End Sub

        Private Function ControllaCollisioneMattone() As Boolean
            For i = 0 To _mattoni.Count - 1
                Dim m = _mattoni(i)
                Dim dx = _pallaX - m.X
                Dim dz = _pallaZ - m.Z
                Dim penX = LarghezzaMattone / 2.0 + RaggioPalla - Math.Abs(dx)
                Dim penZ = AltezzaMattone / 2.0 + RaggioPalla - Math.Abs(dz)
                If penX <= 0.0 OrElse penZ <= 0.0 Then Continue For

                If penX < penZ Then
                    _pallaVx = If(dx < 0.0, -Math.Abs(_pallaVx), Math.Abs(_pallaVx))
                    _pallaX = m.X + Math.Sign(dx) * (LarghezzaMattone / 2.0 + RaggioPalla)
                Else
                    _pallaVz = If(dz < 0.0, -Math.Abs(_pallaVz), Math.Abs(_pallaVz))
                    _pallaZ = m.Z + Math.Sign(dz) * (AltezzaMattone / 2.0 + RaggioPalla)
                End If

                m.Vita -= 1
                If m.Vita <= 0 Then
                    Punteggio += (Righe - CInt(Math.Floor((365.0 - m.Z) / (AltezzaMattone + SpazioMattone)))) * 10
                    _mattoni.RemoveAt(i)
                    CreaCapsula(m.X, m.Z)
                    ControllaVitaExtra()
                Else
                    m.Colore = Schiarisci(m.Colore, 0.70)
                    _mattoni(i) = m
                    Punteggio += 5
                End If

                _velocitaPalla = Math.Min(_velocitaPalla + 2.0, VelocitaMassima)
                AdattaVelocitaPalla()
                If _mattoni.Count = 0 Then AvanzaLivello()
                Return True
            Next
            Return False
        End Function

        Private Sub CreaCapsula(x As Double, z As Double)
            If _rnd.NextDouble() >= 0.14 Then Return
            Dim tipo = CType(_rnd.Next(0, 3), TipoCapsula)
            _capsule.Add(New Capsula With {.X = x, .Z = z, .Tipo = tipo})
        End Sub

        Private Sub AggiornaCapsule(dt As Double)
            Dim i = 0
            While i < _capsule.Count
                Dim c = _capsule(i)
                c.Z -= 150.0 * dt
                If c.Z < ZMin - 20.0 Then
                    _capsule.RemoveAt(i)
                    Continue While
                End If

                If c.Z <= CentroRacchettaZ + 24.0 AndAlso c.Z >= CentroRacchettaZ - 20.0 AndAlso
                   Math.Abs(c.X - _racchettaX) <= MezzaRacchettaCorrente() + 14.0 Then
                    ApplicaCapsula(c.Tipo)
                    _capsule.RemoveAt(i)
                    Continue While
                End If

                _capsule(i) = c
                i += 1
            End While
        End Sub

        Private Sub ApplicaCapsula(tipo As TipoCapsula)
            Select Case tipo
                Case TipoCapsula.RacchettaLarga
                    _tempoAllarga = DurataAllarga
                Case TipoCapsula.PallaLenta
                    _tempoLento = DurataLento
                    AdattaVelocitaPalla()
                Case TipoCapsula.VitaExtra
                    If Vite < MassimoVite Then Vite += 1
            End Select
        End Sub

        Private Sub PerdiVita()
            Vite -= 1
            _pallaVx = 0.0
            _pallaVz = 0.0
            _pallaAttaccata = True
            _capsule.Clear()
            AggiornaPosizionePalla()
            If Vite <= 0 Then
                Vite = 0
                Stato = StatoGioco.Perso
                _inputX = 0.0
            End If
        End Sub

        Private Sub AvanzaLivello()
            Punteggio += 1000 * Livello
            ControllaVitaExtra()
            Livello += 1
            If Livello > LivelliMassimi Then
                Stato = StatoGioco.Vinto
                _pallaAttaccata = True
                _inputX = 0.0
                Return
            End If
            _tempoAllarga = 0.0
            _tempoLento = 0.0
            PreparaLivello()
        End Sub

        Private Sub ControllaVitaExtra()
            While Punteggio >= _prossimaVita
                If Vite < MassimoVite Then Vite += 1
                _prossimaVita += 10000
            End While
        End Sub

        Private Sub AggiornaPosizionePalla()
            _pallaX = _racchettaX
            _pallaZ = CentroRacchettaZ + AltezzaRacchetta / 2.0 + RaggioPalla + 2.0
        End Sub

        Private Function MezzaRacchettaCorrente() As Double
            Return If(_tempoAllarga > 0.0, MezzaRacchetta * 1.55, MezzaRacchetta)
        End Function

        Private Function VelocitaAttuale() As Double
            Return _velocitaPalla * If(_tempoLento > 0.0, 0.72, 1.0)
        End Function

        Private Sub AdattaVelocitaPalla()
            Dim velocita = Math.Sqrt(_pallaVx * _pallaVx + _pallaVz * _pallaVz)
            If velocita < 0.001 Then Return
            Dim desiderata = VelocitaAttuale()
            _pallaVx *= desiderata / velocita
            _pallaVz *= desiderata / velocita
        End Sub

        Private Function ColoreRiga(riga As Integer, vita As Integer) As Integer
            Dim colori() As Integer = {&HFF5050, &HFF9A40, &HFFE050, &H60E070, &H50D8E8, &H588CFF, &HB078F0, &HF080C0}
            Dim colore = colori(Math.Max(0, Math.Min(Righe - 1, riga)))
            If vita >= 2 Then Return Schiarisci(colore, 1.0)
            Return Schiarisci(colore, 0.72)
        End Function

        Public Function Fotogramma() As List(Of Tratto)
            Dim tratti As New List(Of Tratto)
            DisegnaSfondo(tratti)
            For Each m In _mattoni
                DisegnaMattone(tratti, m)
            Next
            DisegnaRacchetta(tratti)
            DisegnaPalla(tratti)
            For Each c In _capsule
                DisegnaCapsula(tratti, c)
            Next
            DisegnaHud(tratti)
            Return tratti
        End Function

        Private Sub DisegnaSfondo(t As List(Of Tratto))
            Rettangolo(t, -XMax, ZMin, XMax, ZMax, &H304860)
            Segmento(t, -XMax, CentroRacchettaZ - 40.0, XMax, CentroRacchettaZ - 40.0, &H304050)
            Segmento(t, -XMax + 8.0, ZMin + 12.0, XMax - 8.0, ZMin + 12.0, &H203040)
        End Sub

        Private Shared Sub DisegnaMattone(t As List(Of Tratto), m As Mattone)
            Dim x1 = m.X - LarghezzaMattone / 2.0, x2 = m.X + LarghezzaMattone / 2.0
            Dim z1 = m.Z - AltezzaMattone / 2.0, z2 = m.Z + AltezzaMattone / 2.0
            Rettangolo(t, x1, z1, x2, z2, m.Colore)
            Segmento(t, x1 + 5.0, z2 - 5.0, x2 - 5.0, z2 - 5.0, Schiarisci(m.Colore, 1.35))
            If m.VitaMassima > 1 AndAlso m.Vita = 1 Then
                Segmento(t, x1 + 8.0, z1 + 5.0, x2 - 8.0, z1 + 5.0, &H202030)
            End If
        End Sub

        Private Sub DisegnaRacchetta(t As List(Of Tratto))
            Dim half = MezzaRacchettaCorrente()
            Dim z1 = CentroRacchettaZ - AltezzaRacchetta / 2.0
            Dim z2 = CentroRacchettaZ + AltezzaRacchetta / 2.0
            Rettangolo(t, _racchettaX - half, z1, _racchettaX + half, z2, &H58C8F0)
            Segmento(t, _racchettaX - half + 10.0, z2 - 4.0, _racchettaX + half - 10.0, z2 - 4.0, &HFFFFFF)
            Segmento(t, _racchettaX - 14.0, z1, _racchettaX + 14.0, z1, &H3078B0)
        End Sub

        Private Sub DisegnaPalla(t As List(Of Tratto))
            For r = 3 To 11 Step 4
                Cerchio(t, _pallaX, _pallaZ, r, If(r = 11, &H80D8FF, &HFFFFFF))
            Next
            Segmento(t, _pallaX - 4.0, _pallaZ, _pallaX + 4.0, _pallaZ, &HFFFFFF)
        End Sub

        Private Shared Sub DisegnaCapsula(t As List(Of Tratto), c As Capsula)
            Dim colore = If(c.Tipo = TipoCapsula.RacchettaLarga, &H40E0FF,
                            If(c.Tipo = TipoCapsula.PallaLenta, &H80FF80, &HFF7070))
            Cerchio(t, c.X, c.Z, 15.0, colore)
            Select Case c.Tipo
                Case TipoCapsula.RacchettaLarga
                    Segmento(t, c.X - 8.0, c.Z, c.X + 8.0, c.Z, &HFFFFFF)
                Case TipoCapsula.PallaLenta
                    Segmento(t, c.X, c.Z - 8.0, c.X, c.Z + 8.0, &HFFFFFF)
                Case TipoCapsula.VitaExtra
                    Segmento(t, c.X - 7.0, c.Z, c.X + 7.0, c.Z, &HFFFFFF)
                    Segmento(t, c.X, c.Z - 7.0, c.X, c.Z + 7.0, &HFFFFFF)
            End Select
        End Sub

        Private Sub DisegnaHud(t As List(Of Tratto))
            Testo(t, -560.0, 394.0, "SCORE " & Punteggio.ToString("000000"), &HFFFFFF, 4.0)
            Testo(t, -80.0, 394.0, "LV " & Livello.ToString("00"), &HFFE080, 4.0)
            Testo(t, 290.0, 394.0, "VITE " & Vite.ToString(), &H80E8FF, 4.0)
            If _pallaAttaccata AndAlso Stato = StatoGioco.InCorso Then
                Dim battito = 0.65 + 0.35 * Math.Sin(_fase * 5.0)
                Segmento(t, -45.0 * battito, -275.0, 45.0 * battito, -275.0, &HFFE080)
                Testo(t, -34.0, -260.0, "SPACE", &HFFE080, 3.0)
            End If
        End Sub

        Private Shared Sub Rettangolo(t As List(Of Tratto), x1 As Double, z1 As Double,
                                      x2 As Double, z2 As Double, colore As Integer)
            Segmento(t, x1, z1, x2, z1, colore)
            Segmento(t, x2, z1, x2, z2, colore)
            Segmento(t, x2, z2, x1, z2, colore)
            Segmento(t, x1, z2, x1, z1, colore)
        End Sub

        Private Shared Sub Cerchio(t As List(Of Tratto), cx As Double, cz As Double, r As Double, colore As Integer)
            Const lati As Integer = 10
            For i = 0 To lati - 1
                Dim a1 = i * 2.0 * Math.PI / lati
                Dim a2 = (i + 1) * 2.0 * Math.PI / lati
                Segmento(t, cx + Math.Cos(a1) * r, cz + Math.Sin(a1) * r,
                         cx + Math.Cos(a2) * r, cz + Math.Sin(a2) * r, colore)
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
                Case "I"c : Return {"###", ".#.", ".#.", ".#.", "###"}
                Case "L"c : Return {"#..", "#..", "#..", "#..", "###"}
                Case "O"c : Return {"###", "#.#", "#.#", "#.#", "###"}
                Case "R"c : Return {"###", "#.#", "##.", "#.#", "#.#"}
                Case "S"c : Return {"###", "#..", "###", "..#", "###"}
                Case "V"c : Return {"#.#", "#.#", "#.#", "#.#", ".#."}
                Case " "c : Return {"...", "...", "...", "...", "..."}
                Case Else : Return Nothing
            End Select
        End Function

        Private Shared Sub Segmento(t As List(Of Tratto), x1 As Double, z1 As Double,
                                    x2 As Double, z2 As Double, colore As Integer)
            t.Add(New Tratto(New Vettore3(x1, z1, 0.0), New Vettore3(x2, z2, 0.0), colore))
        End Sub

        Private Shared Function Schiarisci(colore As Integer, fattore As Double) As Integer
            Dim r = CInt(Clamp(((colore >> 16) And &HFF) * fattore, 0.0, 255.0))
            Dim g = CInt(Clamp(((colore >> 8) And &HFF) * fattore, 0.0, 255.0))
            Dim b = CInt(Clamp((colore And &HFF) * fattore, 0.0, 255.0))
            Return (r << 16) Or (g << 8) Or b
        End Function

        Private Shared Function Clamp(v As Double, minimo As Double, massimo As Double) As Double
            Return Math.Max(minimo, Math.Min(massimo, v))
        End Function

    End Class

End Namespace
