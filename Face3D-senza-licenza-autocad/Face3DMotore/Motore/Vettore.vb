' Vettore.vb: la matematica 3D del volto (punti, rotazioni di Eulero come nel LISP). Nessun riferimento a AutoCAD.
' Convenzione degli assi: X a destra, Z in alto, Y in profondita' (il viso guarda verso +Y, cioe' verso la vista
' Front di AutoCAD, che e' il piano XZ). Cosi' il volto "in piedi" si vede subito dalla vista Front.
' I giochi arcade (Space Invaders, Centipede, Galaga) mappano invece lo schermo sul piano XY e si guardano in vista Top.
' Livello Motore.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System

Namespace Face3D

    ''' <summary>Un punto/vettore nello spazio (X a destra, Z in alto, Y in profondita').</summary>
    Public Structure Vettore3

        Public ReadOnly X As Double
        Public ReadOnly Y As Double
        Public ReadOnly Z As Double

        Public Sub New(x As Double, y As Double, z As Double)
            Me.X = x
            Me.Y = y
            Me.Z = z
        End Sub

        Public ReadOnly Property Lunghezza As Double
            Get
                Return Math.Sqrt(X * X + Y * Y + Z * Z)
            End Get
        End Property

        Public Function Piu(o As Vettore3) As Vettore3
            Return New Vettore3(X + o.X, Y + o.Y, Z + o.Z)
        End Function

        Public Function Meno(o As Vettore3) As Vettore3
            Return New Vettore3(X - o.X, Y - o.Y, Z - o.Z)
        End Function

        Public Function Per(k As Double) As Vettore3
            Return New Vettore3(X * k, Y * k, Z * k)
        End Function

        ''' <summary>
        ''' Ruota il punto con gli angoli di Eulero del LISP: prima X (pitch/nuota), poi Y (yaw/imbarco), poi Z
        ''' (roll/beccheggio). Gli stessi tre angoli dei tasti W/S (X), A/D (Y) e Q/E (Z).
        ''' </summary>
        Public Shared Function Ruota(v As Vettore3, rx As Double, ry As Double, rz As Double) As Vettore3
            Dim cx = Math.Cos(rx)
            Dim sx = Math.Sin(rx)
            Dim cy = Math.Cos(ry)
            Dim sy = Math.Sin(ry)
            Dim cz = Math.Cos(rz)
            Dim sz = Math.Sin(rz)

            Dim x = v.X
            Dim y = v.Y
            Dim z = v.Z

            ' asse X (pitch): il volto guarda su/giu'
            Dim y1 = y * cx - z * sx
            Dim z1 = y * sx + z * cx
            y = y1
            z = z1

            ' asse Y (yaw): il volto gira a sinistra/destra
            Dim x1 = x * cy + z * sy
            Dim z2 = z * cy - x * sy
            x = x1
            z = z2

            ' asse Z (roll): il volto inclina la testa
            Dim x2 = x * cz - y * sz
            Dim y2 = x * sz + y * cz
            x = x2
            y = y2

            Return New Vettore3(x, y, z)
        End Function

        Public Overrides Function ToString() As String
            Return String.Format(Globalization.CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###}, {2:0.###})", X, Y, Z)
        End Function

    End Structure

End Namespace
