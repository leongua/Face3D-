' ComandiDonkeyKong.vb: comando DONKEYKONG e gestione del pannello modeless.
' Il gioco si disegna sul piano XZ, in vista Front.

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

        Private Shared _finestraDonkey As FormDonkeyKong
        Private Shared _disegnoDonkey As Disegno
        Private Shared _docDonkey As Document
        Private Shared _agganciatoDonkey As Boolean

        <CommandMethod(NomiComandi.DonkeyKong)>
        Public Sub ComandoDonkeyKong()
            Dim doc = Inizia()
            If doc Is Nothing Then Return

            If _finestraDonkey IsNot Nothing Then
                Try
                    _finestraDonkey.Visible = True
                    _finestraDonkey.Activate()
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
                v.ViewDirection = New Vector3d(0.0, -1.0, 0.0)
                v.ViewTwist = 0.0
                v.Height = 1000.0
                v.Width = 1600.0
                ed.SetCurrentView(v)
            Catch
            End Try

            _docDonkey = doc
            _disegnoDonkey = New Disegno(base)
            Dim gioco As New DonkeyKong()
            _finestraDonkey = New FormDonkeyKong(gioco, _disegnoDonkey)
            AddHandler _finestraDonkey.Chiusa, AddressOf FinestraDonkeyChiusa

            If Not _agganciatoDonkey Then
                AddHandler CAD_App.DocumentManager.DocumentToBeDestroyed, AddressOf DocumentoDonkeyChiuso
                _agganciatoDonkey = True
            End If

            Try
                CAD_App.ShowModelessDialog(_finestraDonkey)
                ed.WriteMessage(vbLf & "DONKEYKONG: piattaforme, scale e barili in vista Front.")
                ed.WriteMessage(vbLf & "Frecce o A/D camminano, W/S salgono e scendono, SPAZIO salta, P pausa, R ricomincia, ESC chiude.")
            Catch ex As System.Exception
                CAD_App.ShowAlertDialog("DONKEYKONG: " & ex.Message)
                ChiudiDonkeyKong()
            End Try
        End Sub

        Friend Shared Sub ChiudiDonkeyKong()
            Dim f = _finestraDonkey
            _finestraDonkey = Nothing
            If f IsNot Nothing Then
                Try
                    f.Close()
                Catch
                End Try
            End If
            LiberaDisegnoDonkey()
        End Sub

        Private Shared Sub LiberaDisegnoDonkey()
            Dim d = _disegnoDonkey
            _disegnoDonkey = Nothing
            If d IsNot Nothing Then
                Try
                    d.Dispose()
                Catch
                End Try
            End If
        End Sub

        Private Shared Sub FinestraDonkeyChiusa(sender As Object, e As EventArgs)
            _finestraDonkey = Nothing
            LiberaDisegnoDonkey()
        End Sub

        Private Shared Sub DocumentoDonkeyChiuso(sender As Object, e As DocumentCollectionEventArgs)
            If _docDonkey Is Nothing OrElse e.Document IsNot _docDonkey Then Return
            _docDonkey = Nothing
            ChiudiDonkeyKong()
        End Sub

    End Class

End Namespace
