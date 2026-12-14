' ComandiCentipede.vb: il comando CENTIPEDE. Riusa lo stesso motore di FACE3D:
' apre il pannello FormCentipede, inquadra il campo di gioco (vista Top) e disegna nel disegno le linee temporanee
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

        Private Shared _finestraCenti As FormCentipede
        Private Shared _disegnoCenti As Disegno
        Private Shared _docCenti As Document
        Private Shared _agganciatoCenti As Boolean

        ''' <summary>CENTIPEDE: Centipede in wireframe dentro il disegno CAD.</summary>
        <CommandMethod(NomiComandi.Centipede)>
        Public Sub ComandoCentipede()
            Dim doc = Inizia()
            If doc Is Nothing Then Return

            ' se il pannello e' gia' aperto, lo riporta davanti
            If _finestraCenti IsNot Nothing Then
                Try
                    _finestraCenti.Visible = True
                    _finestraCenti.Activate()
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

            _docCenti = doc
            _disegnoCenti = New Disegno(base)
            Dim gioco As New Centipede()
            _finestraCenti = New FormCentipede(gioco, _disegnoCenti)
            AddHandler _finestraCenti.Chiusa, AddressOf FinestraCentiChiusa

            If Not _agganciatoCenti Then
                AddHandler CAD_App.DocumentManager.DocumentToBeDestroyed, AddressOf DocumentoCentiChiuso
                _agganciatoCenti = True
            End If

            Try
                CAD_App.ShowModelessDialog(_finestraCenti)
                ed.WriteMessage(vbLf & "CENTIPEDE: pannello aperto. Il millepiedi si disegna nel disegno (linee temporanee).")
                ed.WriteMessage(vbLf & "Frecce o A/D muovono il cannone, SPAZIO spara, P pausa, R ricomincia, ESC chiude.")
            Catch ex As System.Exception
                CAD_App.ShowAlertDialog("CENTIPEDE: " & ex.Message)
                ChiudiCentipede()
            End Try
        End Sub

        ''' <summary>Chiude il pannello del gioco e toglie le linee temporanee dal disegno.</summary>
        Friend Shared Sub ChiudiCentipede()
            Dim f = _finestraCenti
            _finestraCenti = Nothing
            If f IsNot Nothing Then
                Try
                    f.Close()
                Catch
                End Try
            End If
            LiberaDisegnoCenti()
        End Sub

        Private Shared Sub LiberaDisegnoCenti()
            Dim d = _disegnoCenti
            _disegnoCenti = Nothing
            If d IsNot Nothing Then
                Try
                    d.Dispose()
                Catch
                End Try
            End If
        End Sub

        ''' <summary>Il pannello del gioco si e' chiuso: via le linee temporanee.</summary>
        Private Shared Sub FinestraCentiChiusa(sender As Object, e As EventArgs)
            _finestraCenti = Nothing
            LiberaDisegnoCenti()
        End Sub

        ''' <summary>Si chiude il disegno del gioco: ferma tutto.</summary>
        Private Shared Sub DocumentoCentiChiuso(sender As Object, e As DocumentCollectionEventArgs)
            If _docCenti Is Nothing OrElse e.Document IsNot _docCenti Then Return
            _docCenti = Nothing
            ChiudiCentipede()
        End Sub

    End Class

End Namespace
