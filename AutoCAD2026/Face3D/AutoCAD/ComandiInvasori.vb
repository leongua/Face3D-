' ComandiInvasori.vb: il comando SPACEINVADERS. Riusa lo stesso motore di FACE3D:
' apre il pannello FormInvasori, inquadra il campo di gioco (vista Top) e disegna nel disegno le linee temporanee
' del gioco (la stessa classe Disegno usata dal volto).
' Livello AutoCAD. E' una parte dello stesso Partial Class Comandi di Comandi.vb.
' Parte di Face3D: vedi LEGGIMI.md.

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

        Private Shared _finestraInv As FormInvasori
        Private Shared _disegnoInv As Disegno
        Private Shared _docInv As Document
        Private Shared _agganciatoInv As Boolean

        ''' <summary>SPACEINVADERS: Space Invaders in wireframe dentro il disegno CAD.</summary>
        <CommandMethod(NomiComandi.SpaceInvaders)>
        Public Sub ComandoSpaceInvaders()
            Dim doc = Inizia()
            If doc Is Nothing Then Return

            ' se il pannello e' gia' aperto, lo riporta davanti
            If _finestraInv IsNot Nothing Then
                Try
                    _finestraInv.Visible = True
                    _finestraInv.Activate()
                Catch
                End Try
                Return
            End If

            Dim ed = doc.Editor
            Dim base As New Point3d(0.0, 0.0, 0.0)

            ' inquadra il campo di gioco dalla vista Top (X a destra, Y in alto)
            Try
                Dim v As New ViewTableRecord()
                v.Target = New Point3d(base.X, base.Y, base.Z)
                v.CenterPoint = New Point2d(0.0, 0.0)
                v.ViewDirection = New Vector3d(0.0, 0.0, 1.0)
                v.Height = 1000.0
                v.Width = 1600.0
                ed.SetCurrentView(v)
            Catch
            End Try

            _docInv = doc
            _disegnoInv = New Disegno(base)
            Dim gioco As New Invasori()
            _finestraInv = New FormInvasori(gioco, _disegnoInv)
            AddHandler _finestraInv.Chiusa, AddressOf FinestraInvChiusa

            If Not _agganciatoInv Then
                AddHandler CAD_App.DocumentManager.DocumentToBeDestroyed, AddressOf DocumentoInvChiuso
                _agganciatoInv = True
            End If

            Try
                CAD_App.ShowModelessDialog(_finestraInv)
                ed.WriteMessage(vbLf & "SPACEINVADERS: pannello aperto. I nemici si disegnano nel disegno (linee temporanee).")
                ed.WriteMessage(vbLf & "Frecce o A/D muovono il cannone, SPAZIO spara, P pausa, R ricomincia, ESC chiude.")
            Catch ex As System.Exception
                CAD_App.ShowAlertDialog("SPACEINVADERS: " & ex.Message)
                ChiudiInvasori()
            End Try
        End Sub

        ''' <summary>Chiude il pannello del gioco e toglie le linee temporanee dal disegno.</summary>
        Friend Shared Sub ChiudiInvasori()
            Dim f = _finestraInv
            _finestraInv = Nothing
            If f IsNot Nothing Then
                Try
                    f.Close()
                Catch
                End Try
            End If
            LiberaDisegnoInv()
        End Sub

        Private Shared Sub LiberaDisegnoInv()
            Dim d = _disegnoInv
            _disegnoInv = Nothing
            If d IsNot Nothing Then
                Try
                    d.Dispose()
                Catch
                End Try
            End If
        End Sub

        ''' <summary>Il pannello del gioco si e' chiuso: via le linee temporanee.</summary>
        Private Shared Sub FinestraInvChiusa(sender As Object, e As EventArgs)
            _finestraInv = Nothing
            LiberaDisegnoInv()
        End Sub

        ''' <summary>Si chiude il disegno del gioco: ferma tutto.</summary>
        Private Shared Sub DocumentoInvChiuso(sender As Object, e As DocumentCollectionEventArgs)
            If _docInv Is Nothing OrElse e.Document IsNot _docInv Then Return
            _docInv = Nothing
            ChiudiInvasori()
        End Sub

    End Class

End Namespace
