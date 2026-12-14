' Disegno.vb: disegna il volto NEL DISEGNO come linee temporanee (transient), aggiornate a ogni fotogramma.
' E' il corrispondente del "grdraw + ridisegna" del LISP FACE3D: le linee non entrano nel disegno e non si salvano,
' spariscono appena si chiude l'animazione (o il disegno). Le linee si riusano (pool) e si aggiornano con
' UpdateTransient, cosi' non si ricreano a ogni fotogramma. Con Congela si scrive il fotogramma corrente come linee
' VERE sul layer FACE3D.
' Livello AutoCAD.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports Autodesk.AutoCAD.ApplicationServices
Imports Autodesk.AutoCAD.DatabaseServices
Imports Autodesk.AutoCAD.Geometry
Imports Autodesk.AutoCAD.GraphicsInterface
Imports CAD_App = Autodesk.AutoCAD.ApplicationServices.Application
Imports ColoreCad = Autodesk.AutoCAD.Colors.Color
Imports ColorMethod = Autodesk.AutoCAD.Colors.ColorMethod

Namespace Face3D

    ''' <summary>Il volto disegnato nel disegno con linee temporanee (transient).</summary>
    Friend NotInheritable Class Disegno
        Implements IDisegnatore
        Implements IDisposable

        ''' <summary>Il layer su cui finiscono le linee quando si "congela" il volto.</summary>
        Public Const LayerFace As String = "FACE3D"

        Private ReadOnly _base As Point3d
        Private ReadOnly _pool As New List(Of Line)
        Private ReadOnly _vuoto As New IntegerCollection()
        Private _disposto As Boolean

        Public Sub New(base As Point3d)
            Me._base = base
        End Sub

        ''' <summary>Aggiorna (o crea) le linee temporanee per il fotogramma dato.</summary>
        Public Sub Aggiorna(tratti As IReadOnlyList(Of Tratto)) Implements IDisegnatore.Aggiorna
            If _disposto Then Return
            Dim tm = TransientManager.CurrentTransientManager

            While _pool.Count < tratti.Count
                Dim ln As New Line()
                ln.SetDatabaseDefaults()
                ln.Color = ColoreCad.FromRgb(0, 200, 255)
                tm.AddTransient(ln, TransientDrawingMode.DirectTopmost, 128, _vuoto)
                _pool.Add(ln)
            End While

            For i = 0 To tratti.Count - 1
                Dim t = tratti(i)
                Dim ln = _pool(i)
                ln.StartPoint = Punto(t.A)
                ln.EndPoint = Punto(t.B)
                ln.Color = ColoreCad.FromRgb(CByte(t.Rosso), CByte(t.Verde), CByte(t.Blu))
                tm.UpdateTransient(ln, _vuoto)
            Next

            If _pool.Count > tratti.Count Then
                For i = tratti.Count To _pool.Count - 1
                    Try
                        tm.EraseTransient(_pool(i), _vuoto)
                    Catch
                    End Try
                    Try
                        _pool(i).Dispose()
                    Catch
                    End Try
                Next
                _pool.RemoveRange(tratti.Count, _pool.Count - tratti.Count)
            End If

            AggiornaSchermo()
        End Sub

        ''' <summary>Toglie tutte le linee temporanee.</summary>
        Public Sub Pulisci() Implements IDisegnatore.Pulisci
            Dim tm = TransientManager.CurrentTransientManager
            For Each ln In _pool
                Try
                    tm.EraseTransient(ln, _vuoto)
                Catch
                End Try
                Try
                    ln.Dispose()
                Catch
                End Try
            Next
            _pool.Clear()
            AggiornaSchermo()
        End Sub

        ''' <summary>Scrive il fotogramma corrente nel disegno come linee vere (layer FACE3D).</summary>
        Public Sub Congela(scena As Scena) Implements IDisegnatore.Congela
            Dim doc = CAD_App.DocumentManager.MdiActiveDocument
            If doc Is Nothing Then Return
            Dim tratti = scena.Fotogramma()
            Using doc.LockDocument()
                Using tr = doc.Database.TransactionManager.StartTransaction()
                    Dim db = doc.Database
                    AssicuraLayer(db, tr, LayerFace, 4)
                    Dim bt = DirectCast(tr.GetObject(db.BlockTableId, OpenMode.ForRead), BlockTable)
                    Dim ms = DirectCast(tr.GetObject(bt(BlockTableRecord.ModelSpace), OpenMode.ForWrite), BlockTableRecord)
                    For Each t In tratti
                        Dim ln As New Line()
                        ln.SetDatabaseDefaults()
                        ln.Layer = LayerFace
                        ln.StartPoint = Punto(t.A)
                        ln.EndPoint = Punto(t.B)
                        ln.Color = ColoreCad.FromRgb(CByte(t.Rosso), CByte(t.Verde), CByte(t.Blu))
                        ms.AppendEntity(ln)
                        tr.AddNewlyCreatedDBObject(ln, True)
                    Next
                    tr.Commit()
                End Using
            End Using
            Try
                doc.Editor.UpdateScreen()
            Catch
            End Try
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            If _disposto Then Return
            _disposto = True
            Pulisci()
        End Sub

        Private Function Punto(v As Vettore3) As Point3d
            Return New Point3d(_base.X + v.X, _base.Y + v.Y, _base.Z + v.Z)
        End Function

        Private Shared Sub AggiornaSchermo()
            Try
                Dim doc = CAD_App.DocumentManager.MdiActiveDocument
                If doc IsNot Nothing Then doc.Editor.UpdateScreen()
            Catch
            End Try
        End Sub

        ''' <summary>Il layer (creato se manca) con il colore dato.</summary>
        Private Shared Function AssicuraLayer(db As Database, tr As Transaction, nome As String, colore As Integer) As ObjectId
            Dim lt = DirectCast(tr.GetObject(db.LayerTableId, OpenMode.ForRead), LayerTable)
            If lt.Has(nome) Then Return lt(nome)
            lt.UpgradeOpen()
            Dim l As New LayerTableRecord() With {.Name = nome, .Color = ColoreCad.FromColorIndex(ColorMethod.ByAci, CShort(Math.Max(1, Math.Min(255, colore))))}
            Dim id = lt.Add(l)
            tr.AddNewlyCreatedDBObject(l, True)
            Return id
        End Function

    End Class

End Namespace
