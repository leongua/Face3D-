' Volto.vb: modello 3D di una testa realistica (test), migliorato rispetto al LISP FACE3D.
' Rispetto al LISP: la superficie non e' piu' un uovo ma una testa a sezioni orizzontali con profilo laterale reale
' (nuca sporgente, fronte sfuggente, zigomi, mandibola angolare, mento arrotondato e collo), spessore frontale
' appiattito (faccia piatta, non sferica) e feature craniometriche corrette (occhi a meta' altezza, naso con
' ponte/punta/ali/narici, bocca con labbra, orecchie alla stessa altezza di sopracciglia e base del naso).
' Tutto definito sulla meta' destra e poi SPECCHIATO: la testa e' simmetrica per costruzione.
' Le curve sono campionate (Catmull-Rom) per essere morbide. Coordinate: X a destra, Z in alto, Y in profondita'
' (faccia verso +Y). Nessun riferimento a AutoCAD. Livello Motore. Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic

Namespace Face3D

    ''' <summary>Un lato del wireframe: due indici dentro l'elenco dei vertici.</summary>
    Public Structure Segmento
        Public ReadOnly A As Integer
        Public ReadOnly B As Integer
        Public Sub New(a As Integer, b As Integer)
            Me.A = a
            Me.B = b
        End Sub
    End Structure

    ''' <summary>La testa pronta da disegnare: i vertici, i lati e il raggio (per l'inquadratura e i colori).</summary>
    Public NotInheritable Class Modello

        Public ReadOnly Vertici As IReadOnlyList(Of Vettore3)
        Public ReadOnly Segmenti As IReadOnlyList(Of Segmento)
        Public ReadOnly Raggio As Double

        Public Sub New(vertici As List(Of Vettore3), segmenti As List(Of Segmento), raggio As Double)
            Me.Vertici = vertici
            Me.Segmenti = segmenti
            Me.Raggio = raggio
        End Sub

    End Class

    ''' <summary>Costruisce la testa 3D (una volta sola, poi si riusa).</summary>
    Public NotInheritable Class Volto

        Private Sub New()
        End Sub

        ' Esponenti della sezione trasversale: >2 appiattisce il fronte (faccia piatta) e arrotonda la nuca.
        Private Const NF As Double = 2.6
        Private Const NB As Double = 2.1

        ' Profilo della testa lungo l'altezza Z (livelli dall'alto verso il basso: calotta -> mento).
        ' Zr: quota; Rx: semilarghezza (asse X); F: profondita' fronte (+Y); B: profondita' nuca (-Y).
        ' Rx ha un altipiano su tempie/zigomi (non e' un'ellisse): cranio largo in alto, mandibola e mento che stringono.
        Private Shared ReadOnly Zr() As Double = {0.95, 0.87, 0.76, 0.63, 0.48, 0.32, 0.16, 0.02, -0.13, -0.27, -0.39, -0.48, -0.55, -0.6}
        Private Shared ReadOnly Rx() As Double = {0.12, 0.28, 0.39, 0.47, 0.525, 0.56, 0.575, 0.575, 0.555, 0.51, 0.43, 0.33, 0.2, 0.09}
        Private Shared ReadOnly Ff() As Double = {0.02, 0.16, 0.26, 0.33, 0.38, 0.41, 0.42, 0.42, 0.42, 0.415, 0.41, 0.4, 0.37, 0.33}
        Private Shared ReadOnly Bb() As Double = {0.02, 0.19, 0.31, 0.41, 0.47, 0.5, 0.49, 0.46, 0.42, 0.36, 0.3, 0.24, 0.17, 0.12}

        Private Shared _modello As Modello

        ''' <summary>La testa (costruita la prima volta, poi sempre la stessa).</summary>
        Public Shared Function Costruisci() As Modello
            If _modello Is Nothing Then _modello = CostruisciNuovo()
            Return _modello
        End Function

        Private Shared Function CostruisciNuovo() As Modello
            Dim c As New Costruttore()
            AggiungiTesta(c)
            AggiungiOcchi(c)
            AggiungiSopracciglia(c)
            AggiungiNaso(c)
            AggiungiBocca(c)
            AggiungiMascella(c)
            AggiungiOrecchie(c)

            Dim raggio = 0.0
            For Each v In c.Vertici
                Dim r = v.Lunghezza
                If r > raggio Then raggio = r
            Next
            Return New Modello(c.Vertici, c.Segmenti, raggio)
        End Function

        ' =====================================================================
        ' testa (sezioni orizzontali a profilo reale)
        ' =====================================================================

        ''' <summary>Sezione trasversale interpolata a una certa quota Z.</summary>
        Private Structure Sezione
            Public Rx As Double
            Public F As Double
            Public B As Double
        End Structure

        Private Shared Function SezioneA(z As Double) As Sezione
            Dim n = Zr.Length
            If z >= Zr(0) Then Return New Sezione() With {.Rx = Rx(0), .F = Ff(0), .B = Bb(0)}
            If z <= Zr(n - 1) Then Return New Sezione() With {.Rx = Rx(n - 1), .F = Ff(n - 1), .B = Bb(n - 1)}
            Dim i = 0
            While i < n - 2 AndAlso z < Zr(i + 1)
                i += 1
            End While
            Dim t = (z - Zr(i)) / (Zr(i + 1) - Zr(i))
            Dim im = Math.Max(0, i - 1)
            Dim ip = Math.Min(n - 1, i + 2)
            Return New Sezione() With {
                .Rx = Cr(Rx(im), Rx(i), Rx(i + 1), Rx(ip), t),
                .F = Cr(Ff(im), Ff(i), Ff(i + 1), Ff(ip), t),
                .B = Cr(Bb(im), Bb(i), Bb(i + 1), Bb(ip), t)}
        End Function

        ''' <summary>Punto sulla superficie della testa a quota Z e angolo theta (superellisse: faccia piatta, nuca tonda).</summary>
        Private Shared Function PuntoTesta(z As Double, theta As Double) As Vettore3
            Dim s = SezioneA(z)
            Dim cs = Math.Cos(theta)
            Dim sn = Math.Sin(theta)
            Dim fronte = sn >= 0
            Dim ex = If(fronte, NF, NB)
            Dim r = If(fronte, s.F, s.B)
            Dim px = Segno(cs) * Math.Abs(cs) ^ (2.0 / ex)
            Dim py = Math.Abs(sn) ^ (2.0 / ex)
            Dim y = If(fronte, s.F * py, -s.B * py)
            Return New Vettore3(s.Rx * px, y, z)
        End Function

        Private Shared Sub AggiungiTesta(c As Costruttore)
            Const nlat As Integer = 28
            Const nlon As Integer = 22
            Dim zTop = Zr(0)
            Dim zBot = Zr(Zr.Length - 1)
            ' anelli di latitudine (sezioni orizzontali)
            For ilat = 1 To nlat
                Dim z = zTop + (zBot - zTop) * ilat / nlat
                Dim anello As New List(Of Vettore3)
                For ilon = 0 To nlon - 1
                    anello.Add(PuntoTesta(z, ilon * 2.0 * Math.PI / nlon))
                Next
                c.Linea(anello, True)
            Next
            ' archi di longitudine (dalla calotta al collo)
            For ilon = 0 To nlon - 1
                Dim theta = ilon * 2.0 * Math.PI / nlon
                Dim arco As New List(Of Vettore3)
                For ilat = 0 To nlat
                    Dim z = zTop + (zBot - zTop) * ilat / nlat
                    arco.Add(PuntoTesta(z, theta))
                Next
                c.Linea(arco, False)
            Next
        End Sub

        ' =====================================================================
        ' occhi (a meta' altezza della testa)
        ' =====================================================================

        Private Shared Sub AggiungiOcchi(c As Costruttore)
            Const cx As Double = 0.215
            Const cz As Double = 0.055
            Const w As Double = 0.110
            Const h As Double = 0.046
            Const n As Integer = 28

            ' contorno a mandorla: appuntito agli angoli, bombato al centro
            Dim contorno As New List(Of Vettore3)
            For i = 0 To n - 1
                Dim a = i * 2.0 * Math.PI / n
                Dim ca = Math.Cos(a)
                Dim sa = Math.Sin(a)
                Dim ex = cx + w * ca
                Dim ez = cz + h * sa * (0.58 + 0.42 * Math.Abs(ca))
                contorno.Add(Fronte(ex, ez, 0.008))
            Next
            Curva(c, contorno, True)

            ' iride: cerchio piu' piccolo e centrato (lascia il bianco attorno)
            Dim iride As New List(Of Vettore3)
            For i = 0 To 19
                Dim a = i * 2.0 * Math.PI / 20
                iride.Add(Fronte(cx + 0.030 * Math.Cos(a), cz + 0.030 * Math.Sin(a), 0.016))
            Next
            Curva(c, iride, True)

            ' palpebra superiore: arco appena sopra il contorno
            Dim sopra As New List(Of Vettore3)
            For i = 0 To 12
                Dim k = i / 12.0
                Dim ex = cx - w + 2.0 * w * k
                Dim ez = cz + h * (0.58 + 0.42 * Math.Abs(Math.Cos(Math.PI * k))) + 0.020
                sopra.Add(Fronte(ex, ez, 0.010))
            Next
            Curva(c, sopra, False)
        End Sub

        ' =====================================================================
        ' sopracciglia (sopra l'occhio)
        ' =====================================================================

        Private Shared Sub AggiungiSopracciglia(c As Costruttore)
            Dim ctrl = {
                New Vettore3(0.05, 0, 0.135),
                New Vettore3(0.16, 0, 0.168),
                New Vettore3(0.28, 0, 0.158),
                New Vettore3(0.38, 0, 0.120)
            }
            Dim p As New List(Of Vettore3)
            For Each v In ctrl
                p.Add(Fronte(v.X, v.Z, 0.012))
            Next
            Curva(c, Campiona(p, 6), False)
        End Sub

        ' =====================================================================
        ' naso (dalla radice fra le sopracciglia alla base)
        ' =====================================================================

        Private Shared Sub AggiungiNaso(c As Costruttore)
            ' ponte/cresta: dalla radice alla punta, sporgendo sempre di piu'
            Dim cresta = {
                Fronte(0.0, 0.105, 0.004),
                Fronte(0.0, 0.04, 0.024),
                Fronte(0.0, -0.03, 0.052),
                Fronte(0.0, -0.1, 0.092),
                Fronte(0.0, -0.142, 0.112)
            }
            Curva(c, Campiona(Lista(cresta), 6), False)

            ' fianchi del naso: dalla radice verso l'ala
            Dim fianco = {
                Fronte(0.018, 0.085, 0.003),
                Fronte(0.044, 0.0, 0.018),
                Fronte(0.066, -0.08, 0.048),
                Fronte(0.084, -0.125, 0.070)
            }
            Curva(c, Campiona(Lista(fianco), 6), False)

            ' base/ala: dalla punta verso la guancia
            Dim ala = {
                Fronte(0.0, -0.142, 0.112),
                Fronte(0.042, -0.15, 0.092),
                Fronte(0.072, -0.144, 0.070),
                Fronte(0.09, -0.122, 0.050)
            }
            Curva(c, Campiona(Lista(ala), 6), False)

            ' narice (arco interno)
            Dim narice = {
                Fronte(0.02, -0.14, 0.1),
                Fronte(0.05, -0.134, 0.08),
                Fronte(0.078, -0.112, 0.052)
            }
            Curva(c, Campiona(Lista(narice), 6), False)
        End Sub

        ' =====================================================================
        ' bocca (labbra con arco di Cupido)
        ' =====================================================================

        Private Shared Sub AggiungiBocca(c As Costruttore)
            ' labbro superiore (centro -> angolo), con leggera incavatura al centro
            Dim sup = {
                Fronte(0.0, -0.262, 0.046),
                Fronte(0.045, -0.250, 0.034),
                Fronte(0.090, -0.264, 0.018),
                Fronte(0.130, -0.276, 0.0)
            }
            Curva(c, Campiona(Lista(sup), 6), False)

            ' labbro inferiore (centro -> angolo)
            Dim inf = {
                Fronte(0.0, -0.322, 0.040),
                Fronte(0.05, -0.316, 0.030),
                Fronte(0.10, -0.298, 0.012),
                Fronte(0.130, -0.276, 0.0)
            }
            Curva(c, Campiona(Lista(inf), 6), False)

            ' linea della bocca (fra i due labbri)
            Dim linea = {
                Fronte(0.0, -0.290, 0.048),
                Fronte(0.06, -0.292, 0.030),
                Fronte(0.130, -0.276, 0.0)
            }
            Curva(c, Campiona(Lista(linea), 6), False)
        End Sub

        ' =====================================================================
        ' mascella e mento
        ' =====================================================================

        Private Shared Sub AggiungiMascella(c As Costruttore)
            ' linea della mandibola: dall'orecchio al mento
            Dim mandibola = {
                Fronte(0.50, -0.22, 0.0),
                Fronte(0.44, -0.34, 0.008),
                Fronte(0.32, -0.44, 0.016),
                Fronte(0.17, -0.50, 0.026),
                Fronte(0.0, -0.53, 0.032)
            }
            Curva(c, Campiona(Lista(mandibola), 7), False)

            ' solco mento-labiale (centrale)
            Dim solco = {
                Fronte(0.0, -0.33, 0.040),
                Fronte(0.0, -0.45, 0.038),
                Fronte(0.0, -0.53, 0.032)
            }
            Curva(c, Campiona(Lista(solco), 6), False)
        End Sub

        ' =====================================================================
        ' orecchie (fra il livello delle sopracciglia e la base del naso)
        ' =====================================================================

        Private Shared Sub AggiungiOrecchie(c As Costruttore)
            Const zc As Double = 0.02
            Const n As Integer = 20

            Dim contorno As New List(Of Vettore3)
            For i = 0 To n - 1
                Dim a = i * 2.0 * Math.PI / n
                Dim z = zc + 0.15 * Math.Cos(a)
                Dim s = SezioneA(z)
                Dim y0 = (s.F - s.B) / 2.0
                contorno.Add(New Vettore3(s.Rx * 0.99, y0 - 0.015 + 0.085 * Math.Sin(a), z))
            Next
            Curva(c, contorno, True)

            Dim conca As New List(Of Vettore3)
            For i = 0 To 15
                Dim a = i * 2.0 * Math.PI / 16
                Dim z = zc + 0.085 * Math.Cos(a)
                Dim s = SezioneA(z)
                Dim y0 = (s.F - s.B) / 2.0
                conca.Add(New Vettore3(s.Rx * 1.01, y0 - 0.015 + 0.045 * Math.Sin(a), z))
            Next
            Curva(c, conca, True)
        End Sub

        ' =====================================================================
        ' aiuti
        ' =====================================================================

        ''' <summary>Punto sulla superficie frontale per (x, z), sporgente di 'extra' verso l'osservatore (+Y).</summary>
        Private Shared Function Fronte(x As Double, z As Double, extra As Double) As Vettore3
            Dim s = SezioneA(z)
            Dim st = 0.0
            If s.Rx > 0.000001 Then
                Dim xr = Math.Abs(x) / s.Rx
                If xr > 1.0 Then xr = 1.0
                st = (1.0 - xr ^ NF) ^ (1.0 / NF)
            End If
            Return New Vettore3(x, s.F * st + extra, z)
        End Function

        Private Shared Function Segno(v As Double) As Double
            If v < 0.0 Then Return -1.0
            Return 1.0
        End Function

        ''' <summary>Aggiunge una curva e la sua specchiata (x -> -x), cosi' la testa resta simmetrica.</summary>
        Private Shared Sub Curva(c As Costruttore, punti As IReadOnlyList(Of Vettore3), chiusa As Boolean)
            c.Linea(punti, chiusa)
            Dim m As New List(Of Vettore3)
            For Each p In punti
                m.Add(New Vettore3(-p.X, p.Y, p.Z))
            Next
            c.Linea(m, chiusa)
        End Sub

        Private Shared Function Lista(punti As Vettore3()) As List(Of Vettore3)
            Return New List(Of Vettore3)(punti)
        End Function

        ''' <summary>Campiona una curva morbida (Catmull-Rom) passante per i punti di controllo.</summary>
        Private Shared Function Campiona(punti As IReadOnlyList(Of Vettore3), passi As Integer) As List(Of Vettore3)
            Dim r As New List(Of Vettore3)
            Dim n = punti.Count
            If n = 0 Then Return r
            If n = 1 Then
                r.Add(punti(0))
                Return r
            End If
            For i = 0 To n - 2
                Dim p0 = If(i = 0, punti(0), punti(i - 1))
                Dim p1 = punti(i)
                Dim p2 = punti(i + 1)
                Dim p3 = If(i + 2 >= n, punti(n - 1), punti(i + 2))
                Dim salti = If(i = n - 2, passi, passi - 1)
                For s = 0 To salti
                    r.Add(CatmullRom(p0, p1, p2, p3, s / CDbl(passi)))
                Next
            Next
            Return r
        End Function

        Private Shared Function CatmullRom(a As Vettore3, b As Vettore3, c As Vettore3, d As Vettore3, t As Double) As Vettore3
            Dim f = Function(p0 As Double, p1 As Double, p2 As Double, p3 As Double) As Double
                        Return Cr(p0, p1, p2, p3, t)
                    End Function
            Return New Vettore3(f(a.X, b.X, c.X, d.X), f(a.Y, b.Y, c.Y, d.Y), f(a.Z, b.Z, c.Z, d.Z))
        End Function

        Private Shared Function Cr(p0 As Double, p1 As Double, p2 As Double, p3 As Double, t As Double) As Double
            Dim t2 = t * t
            Dim t3 = t2 * t
            Return 0.5 * (2.0 * p1 + (-p0 + p2) * t + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2 + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3)
        End Function

        ''' <summary>Costruisce la testa unendo le curve: fonde i vertici uguali e non ripete i lati.</summary>
        Friend NotInheritable Class Costruttore

            Private ReadOnly _vertici As New List(Of Vettore3)
            Private ReadOnly _segmenti As New List(Of Segmento)

            Public ReadOnly Property Vertici As List(Of Vettore3)
                Get
                    Return _vertici
                End Get
            End Property

            Public ReadOnly Property Segmenti As List(Of Segmento)
                Get
                    Return _segmenti
                End Get
            End Property

            ''' <summary>L'indice del vertice (lo aggiunge se nuovo).</summary>
            Public Function Vertice(v As Vettore3) As Integer
                For i = 0 To _vertici.Count - 1
                    Dim d = _vertici(i)
                    If Math.Abs(d.X - v.X) < 0.00001 AndAlso Math.Abs(d.Y - v.Y) < 0.00001 AndAlso Math.Abs(d.Z - v.Z) < 0.00001 Then Return i
                Next
                _vertici.Add(v)
                Return _vertici.Count - 1
            End Function

            ''' <summary>Collega due vertici (niente lati doppi o degeneri).</summary>
            Public Sub Collega(a As Integer, b As Integer)
                If a = b Then Return
                For Each s In _segmenti
                    If (s.A = a AndAlso s.B = b) OrElse (s.A = b AndAlso s.B = a) Then Return
                Next
                _segmenti.Add(New Segmento(a, b))
            End Sub

            ''' <summary>Aggiunge una polilinea (i vertici si fondono con quelli gia' presenti).</summary>
            Public Sub Linea(punti As IReadOnlyList(Of Vettore3), chiusa As Boolean)
                If punti.Count < 2 Then Return
                Dim idx As New List(Of Integer)
                For Each p In punti
                    idx.Add(Vertice(p))
                Next
                For i = 0 To idx.Count - 2
                    Collega(idx(i), idx(i + 1))
                Next
                If chiusa Then Collega(idx(idx.Count - 1), idx(0))
            End Sub

        End Class

    End Class

End Namespace
