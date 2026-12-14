' ComandiArkanoid.vb: comando ARKANOID e gestione del pannello modeless.
' Inquadra il piano XY dall'alto e disegna il gioco come linee temporanee.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports Autodesk.AutoCAD.ApplicationServices
Imports Autodesk.AutoCAD.DatabaseServices
Imports Autodesk.AutoCAD.EditorInput
Imports Autodesk.AutoCAD.Geometry
Imports Autodesk.AutoCAD.Runtime
Imports CAD_App = Autodesk.AutoCAD.ApplicationServices.Application

Namespace Face3D

    Partial Public Class Comandi

        Private Shared _finestraArkanoid As FormArkanoid
        Private Shared _disegnoArkanoid As Disegno
        Private Shared _docArkanoid As Document
        Private Shared _agganciatoArkanoid As Boolean

        <CommandMethod(NomiComandi.Arkanoid)>
        Public Sub ComandoArkanoid()
            Dim doc = Inizia()
            If doc Is Nothing Then Return

            If _finestraArkanoid IsNot Nothing Then
                Try
                    _finestraArkanoid.Visible = True
                    _finestraArkanoid.Activate()
                Catch
                End Try
                Return
            End If

            Dim ed = doc.Editor
            Dim base As New Point3d(0.0, 0.0, 0.0)
            Try
                Dim v As New ViewTableRecord()
                v.Target = base
                v.CenterPoint = New Point2d(0.0, 0.0)
                v.ViewDirection = New Vector3d(0.0, 0.0, 1.0)
                v.ViewTwist = 0.0
                v.Height = 1000.0
                v.Width = 1600.0
                ed.SetCurrentView(v)
            Catch
            End Try

            _docArkanoid = doc
            _disegnoArkanoid = New Disegno(base)
            Dim gioco As New Arkanoid()
            _finestraArkanoid = New FormArkanoid(gioco, _disegnoArkanoid)
            AddHandler _finestraArkanoid.Chiusa, AddressOf FinestraArkanoidChiusa

            If Not _agganciatoArkanoid Then
                AddHandler CAD_App.DocumentManager.DocumentToBeDestroyed, AddressOf DocumentoArkanoidChiuso
                _agganciatoArkanoid = True
            End If

            Try
                CAD_App.ShowModelessDialog(_finestraArkanoid)
                ed.WriteMessage(vbLf & "ARKANOID: pannello aperto in vista Top.")
                ed.WriteMessage(vbLf & "Frecce o A/D muovono la racchetta, SPAZIO lancia, P pausa, R ricomincia, ESC chiude.")
            Catch ex As System.Exception
                CAD_App.ShowAlertDialog("ARKANOID: " & ex.Message)
                ChiudiArkanoid()
            End Try
        End Sub

        Friend Shared Sub ChiudiArkanoid()
            Dim f = _finestraArkanoid
            _finestraArkanoid = Nothing
            If f IsNot Nothing Then
                Try
                    f.Close()
                Catch
                End Try
            End If
            LiberaDisegnoArkanoid()
        End Sub

        Private Shared Sub LiberaDisegnoArkanoid()
            Dim d = _disegnoArkanoid
            _disegnoArkanoid = Nothing
            If d IsNot Nothing Then
                Try
                    d.Dispose()
                Catch
                End Try
            End If
        End Sub

        Private Shared Sub FinestraArkanoidChiusa(sender As Object, e As EventArgs)
            _finestraArkanoid = Nothing
            LiberaDisegnoArkanoid()
        End Sub

        Private Shared Sub DocumentoArkanoidChiuso(sender As Object, e As DocumentCollectionEventArgs)
            If _docArkanoid Is Nothing OrElse e.Document IsNot _docArkanoid Then Return
            _docArkanoid = Nothing
            ChiudiArkanoid()
        End Sub

    End Class

End Namespace
