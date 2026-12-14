' ComandiDoom.vb: il comando DOOM. Riusa lo stesso motore di FACE3D:
' apre il pannello FormDoom, inquadra lo "schermo" del gioco (vista Front) e disegna nel disegno le linee temporanee
' del raycasting (la stessa classe Disegno usata dal volto).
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

        Private Shared _finestraDoom As FormDoom
        Private Shared _disegnoDoom As Disegno
        Private Shared _docDoom As Document
        Private Shared _agganciatoDoom As Boolean

        ''' <summary>DOOM: raycasting in prima persona in wireframe dentro il disegno CAD.</summary>
        <CommandMethod(NomiComandi.Doom)>
        Public Sub ComandoDoom()
            Dim doc = Inizia()
            If doc Is Nothing Then Return

            ' se il pannello e' gia' aperto, lo riporta davanti
            If _finestraDoom IsNot Nothing Then
                Try
                    _finestraDoom.Visible = True
                    _finestraDoom.Activate()
                Catch
                End Try
                Return
            End If

            Dim ed = doc.Editor
            Dim base As New Point3d(0.0, 0.0, 0.0)

            ' inquadra lo schermo del gioco dalla vista Front (X a destra, Z in alto)
            Try
                Dim v As New ViewTableRecord()
                v.Target = New Point3d(base.X, base.Y, base.Z)
                v.CenterPoint = New Point2d(0.0, 0.0)
                v.ViewDirection = New Vector3d(0.0, -1.0, 0.0)
                v.Height = 1000.0
                v.Width = 1800.0
                ed.SetCurrentView(v)
            Catch
            End Try

            _docDoom = doc
            _disegnoDoom = New Disegno(base)
            Dim gioco As New Doom()
            _finestraDoom = New FormDoom(gioco, _disegnoDoom)
            AddHandler _finestraDoom.Chiusa, AddressOf FinestraDoomChiusa

            If Not _agganciatoDoom Then
                AddHandler CAD_App.DocumentManager.DocumentToBeDestroyed, AddressOf DocumentoDoomChiuso
                _agganciatoDoom = True
            End If

            Try
                CAD_App.ShowModelessDialog(_finestraDoom)
                ed.WriteMessage(vbLf & "DOOM: pannello aperto. Il livello si disegna nel disegno (linee temporanee).")
                ed.WriteMessage(vbLf & "W/S avanti-indietro, A/D o frecce per girare, Q/E strafe, F usa porte e interruttori, 1-7 armi.")
                ed.WriteMessage(vbLf & "SPAZIO spara, M mouse (solo vista), P pausa, R ricomincia, ESC chiude.")
            Catch ex As System.Exception
                CAD_App.ShowAlertDialog("DOOM: " & ex.Message)
                ChiudiDoom()
            End Try
        End Sub

        ''' <summary>Chiude il pannello del gioco e toglie le linee temporanee dal disegno.</summary>
        Friend Shared Sub ChiudiDoom()
            Dim f = _finestraDoom
            _finestraDoom = Nothing
            If f IsNot Nothing Then
                Try
                    f.Close()
                Catch
                End Try
            End If
            LiberaDisegnoDoom()
        End Sub

        Private Shared Sub LiberaDisegnoDoom()
            Dim d = _disegnoDoom
            _disegnoDoom = Nothing
            If d IsNot Nothing Then
                Try
                    d.Dispose()
                Catch
                End Try
            End If
        End Sub

        ''' <summary>Il pannello del gioco si e' chiuso: via le linee temporanee.</summary>
        Private Shared Sub FinestraDoomChiusa(sender As Object, e As EventArgs)
            _finestraDoom = Nothing
            LiberaDisegnoDoom()
        End Sub

        ''' <summary>Si chiude il disegno del gioco: ferma tutto.</summary>
        Private Shared Sub DocumentoDoomChiuso(sender As Object, e As DocumentCollectionEventArgs)
            If _docDoom Is Nothing OrElse e.Document IsNot _docDoom Then Return
            _docDoom = Nothing
            ChiudiDoom()
        End Sub

    End Class

End Namespace
