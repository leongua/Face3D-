' Scena.vb: lo stato dell'animazione e il calcolo del fotogramma. Prende il volto (Volto.vb), lo ruota, lo scala e
' produce i lati da disegnare con il loro colore (sfumatura per profondita'), piu' l'alone esterno con raggi e
' particelle. E' il cuore del LISP FACE3D (rotazione + grdraw) ma in versione pulita e con i colori veri (RGB).
' Nessun riferimento a AutoCAD: le linee le disegna chi implementa IDisegnatore (livello AutoCAD).
' Livello Motore.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic

Namespace Face3D

    ''' <summary>Un tratto pronto da disegnare: due punti (gia' ruotati e scalati) e un colore RGB (0xRRGGBB).</summary>
    Public Structure Tratto
        Public ReadOnly A As Vettore3
        Public ReadOnly B As Vettore3
        Public ReadOnly Colore As Integer
        Public Sub New(a As Vettore3, b As Vettore3, colore As Integer)
            Me.A = a
            Me.B = b
            Me.Colore = colore
        End Sub
        Public ReadOnly Property Rosso As Integer
            Get
                Return (Colore >> 16) And &HFF
            End Get
        End Property
        Public ReadOnly Property Verde As Integer
            Get
                Return (Colore >> 8) And &HFF
            End Get
        End Property
        Public ReadOnly Property Blu As Integer
            Get
                Return Colore And &HFF
            End Get
        End Property
    End Structure

    ''' <summary>Chi disegna i tratti (nel disegno CAD). Lo implementa il livello AutoCAD.</summary>
    Public Interface IDisegnatore
        ''' <summary>Disegna (o aggiorna) il fotogramma corrente.</summary>
        Sub Aggiorna(tratti As IReadOnlyList(Of Tratto))
        ''' <summary>Toglie tutto (a fine animazione).</summary>
        Sub Pulisci()
        ''' <summary>Scrive il fotogramma corrente nel disegno come linee vere.</summary>
        Sub Congela(scena As Scena)
    End Interface

    ''' <summary>Lo stato dell'animazione e il calcolo del fotogramma corrente.</summary>
    Public NotInheritable Class Scena

        Public Property Rx As Double
        Public Property Ry As Double
        Public Property Rz As Double

        ''' <summary>Scala del modello in unita' di disegno (l'altezza della testa e' circa 1,48 x Scala).</summary>
        Public Property Scala As Double = 200.0

        Public Property AutoRotazione As Boolean = True
        Public Property ColoriProfondita As Boolean = True
        Public Property Alone As Boolean = True

        ''' <summary>Velocita' dell'animazione (0,1 lenta ... 4 veloce).</summary>
        Public Property Velocita As Double = 1.0

        Public Property Fase As Double

        Private ReadOnly _modello As Modello

        Public Sub New()
            _modello = Volto.Costruisci()
        End Sub

        Public ReadOnly Property Modello As Modello
            Get
                Return _modello
            End Get
        End Property

        Public Sub Ruota(dx As Double, dy As Double, dz As Double)
            Rx += dx
            Ry += dy
            Rz += dz
        End Sub

        Public Sub Azzera()
            Rx = 0.0
            Ry = 0.0
            Rz = 0.0
        End Sub

        ''' <summary>Avanza l'animazione di un passo.</summary>
        Public Sub Avanza()
            If AutoRotazione Then Ry += 0.02 * Velocita
            Fase += 0.05 * Velocita
            If Fase > 2.0 * Math.PI Then Fase -= 2.0 * Math.PI
        End Sub

        ''' <summary>Il fotogramma: i vertici ruotati e scalati, tutti i lati del volto colorati, piu' l'alone.</summary>
        Public Function Fotogramma() As List(Of Tratto)
            Dim n = _modello.Vertici.Count
            Dim ruotati(n - 1) As Vettore3
            For i = 0 To n - 1
                Dim v = Vettore3.Ruota(_modello.Vertici(i), Rx, Ry, Rz)
                ruotati(i) = New Vettore3(v.X * Scala, v.Y * Scala, v.Z * Scala)
            Next

            Dim tratti As New List(Of Tratto)
            Dim denom = 2.0 * _modello.Raggio * Scala
            For Each s In _modello.Segmenti
                Dim a = ruotati(s.A)
                Dim b = ruotati(s.B)
                If ColoriProfondita Then
                    Dim t = (a.Y + b.Y) / denom
                    tratti.Add(New Tratto(a, b, Sfumatura(t)))
                Else
                    tratti.Add(New Tratto(a, b, &HC8C8C8))
                End If
            Next

            If Alone Then AggiungiAlone(tratti)
            Return tratti
        End Function

        ' =====================================================================
        ' colori
        ' =====================================================================

        ''' <summary>Sfumatura per profondita': t in [-1,1] (dietro -> davanti).</summary>
        Private Shared Function Sfumatura(t As Double) As Integer
            Dim u = (t + 1.0) / 2.0
            If u < 0 Then u = 0.0
            If u > 1 Then u = 1.0
            ' tre fermate: blu profondo (dietro) -> ciano (meta') -> rosa (davanti)
            Dim r As Integer, g As Integer, b As Integer
            If u < 0.5 Then
                Dim k = u / 0.5
                r = Mescola(24, 0, k)
                g = Mescola(36, 210, k)
                b = Mescola(140, 255, k)
            Else
                Dim k = (u - 0.5) / 0.5
                r = Mescola(0, 255, k)
                g = Mescola(210, 90, k)
                b = Mescola(255, 200, k)
            End If
            Return (r << 16) Or (g << 8) Or b
        End Function

        Private Shared Function Mescola(da As Integer, a As Integer, k As Double) As Integer
            Return CInt(Math.Round(da + (a - da) * k))
        End Function

        ' =====================================================================
        ' alone esterno (anello, raggi, particelle) - come il cerchio decorativo del LISP
        ' =====================================================================

        Private Sub AggiungiAlone(tratti As List(Of Tratto))
            Dim raggioBase = _modello.Raggio * Scala
            Dim raggio = raggioBase * 1.38 * (1.0 + 0.04 * Math.Sin(Fase))
            Dim giro = Fase * 0.5

            ' anello arcobaleno a spicchi
            Const n As Integer = 72
            For i = 0 To n - 1
                Dim a1 = i * 2.0 * Math.PI / n + giro
                Dim a2 = (i + 1) * 2.0 * Math.PI / n + giro
                Dim p1 = New Vettore3(raggio * Math.Cos(a1), 0.0, raggio * Math.Sin(a1))
                Dim p2 = New Vettore3(raggio * Math.Cos(a2), 0.0, raggio * Math.Sin(a2))
                tratti.Add(New Tratto(p1, p2, Arcobaleno(i, n)))
            Next

            ' raggi verso l'interno
            Const m As Integer = 24
            For i = 0 To m - 1
                If i Mod 3 <> 0 Then Continue For
                Dim a = i * 2.0 * Math.PI / m - giro
                Dim p1 = New Vettore3(raggio * 0.97 * Math.Cos(a), 0.0, raggio * 0.97 * Math.Sin(a))
                Dim p2 = New Vettore3(raggio * 0.74 * Math.Cos(a), 0.0, raggio * 0.74 * Math.Sin(a))
                tratti.Add(New Tratto(p1, p2, &H606060))
            Next

            ' particelle (crocette) che orbitano
            For i = 0 To 15
                Dim a = i * 2.0 * Math.PI / 16 + Fase * 1.3
                Dim rr = raggioBase * (1.15 + 0.12 * Math.Sin(i * 2.1 + Fase))
                Dim y = raggioBase * 0.55 * Math.Sin(i * 1.7 + Fase * 0.7)
                Dim px = rr * Math.Cos(a)
                Dim pz = rr * Math.Sin(a)
                Dim d = raggioBase * 0.05
                tratti.Add(New Tratto(New Vettore3(px - d, y, pz), New Vettore3(px + d, y, pz), &HE0E0E0))
                tratti.Add(New Tratto(New Vettore3(px, y, pz - d), New Vettore3(px, y, pz + d), &HE0E0E0))
            Next
        End Sub

        Private Shared Function Arcobaleno(i As Integer, n As Integer) As Integer
            Dim k = CInt(Math.Floor(i * 6.0 / n)) Mod 6
            Select Case k
                Case 0
                    Return &HFF4040
                Case 1
                    Return &HFFFF40
                Case 2
                    Return &H40FF40
                Case 3
                    Return &H40FFFF
                Case 4
                    Return &H4040FF
                Case Else
                    Return &HFF40FF
            End Select
        End Function

    End Class

End Namespace
