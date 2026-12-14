' ComandiGalaga.vb: il comando GALAGA. Riusa lo stesso motore di FACE3D:
' apre il pannello FormGalaga, inquadra il campo di gioco (vista Top) e disegna nel disegno le linee temporanee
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

        Private Shared _finestraGala As FormGalaga
        Private Shared _disegnoGala As Disegno
        Private Shared _docGala As Document
        Private Shared _agganciatoGala As Boolean

        Private Shared _finestraGala8 As FormGalaga8
        Private Shared _disegnoGala8 As Disegno
        Private Shared _docGala8 As Document
        Private Shared _agganciatoGala8 As Boolean

        ''' <summary>GALAGA: Galaga in wireframe dentro il disegno CAD.</summary>
        <CommandMethod(NomiComandi.Galaga)>
        Public Sub ComandoGalaga()
            Dim doc = Inizia()
            If doc Is Nothing Then Return

            ' se il pannello e' gia' aperto, lo riporta davanti
            If _finestraGala IsNot Nothing Then
                Try
                    _finestraGala.Visible = True
                    _finestraGala.Activate()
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
                v.ViewTwist = 0.0
                v.Height = 1000.0
                v.Width = 1600.0
                ed.SetCurrentView(v)
            Catch
            End Try

            _docGala = doc
            _disegnoGala = New Disegno(base)
            Dim gioco As New Galaga()
            _finestraGala = New FormGalaga(gioco, _disegnoGala)
            AddHandler _finestraGala.Chiusa, AddressOf FinestraGalaChiusa

            If Not _agganciatoGala Then
                AddHandler CAD_App.DocumentManager.DocumentToBeDestroyed, AddressOf DocumentoGalaChiuso
                _agganciatoGala = True
            End If

            Try
                CAD_App.ShowModelessDialog(_finestraGala)
                ed.WriteMessage(vbLf & "GALAGA: pannello aperto. I nemici si disegnano nel disegno (linee temporanee).")
                ed.WriteMessage(vbLf & "Frecce o A/D muovono il cannone, SPAZIO spara, P pausa, R ricomincia, ESC chiude.")
            Catch ex As System.Exception
                CAD_App.ShowAlertDialog("GALAGA: " & ex.Message)
                ChiudiGalaga()
            End Try
        End Sub

        ''' <summary>Chiude il pannello del gioco e toglie le linee temporanee dal disegno.</summary>
        Friend Shared Sub ChiudiGalaga()
            Dim f = _finestraGala
            _finestraGala = Nothing
            If f IsNot Nothing Then
                Try
                    f.Close()
                Catch
                End Try
            End If
            LiberaDisegnoGala()
        End Sub

        Private Shared Sub LiberaDisegnoGala()
            Dim d = _disegnoGala
            _disegnoGala = Nothing
            If d IsNot Nothing Then
                Try
                    d.Dispose()
                Catch
                End Try
            End If
        End Sub

        ''' <summary>Il pannello del gioco si e' chiuso: via le linee temporanee.</summary>
        Private Shared Sub FinestraGalaChiusa(sender As Object, e As EventArgs)
            _finestraGala = Nothing
            LiberaDisegnoGala()
        End Sub

        ''' <summary>Si chiude il disegno del gioco: ferma tutto.</summary>
        Private Shared Sub DocumentoGalaChiuso(sender As Object, e As DocumentCollectionEventArgs)
            If _docGala Is Nothing OrElse e.Document IsNot _docGala Then Return
            _docGala = Nothing
            ChiudiGalaga()
        End Sub

        ''' <summary>GALAGA8: Galaga in wireframe con formazione classica e sprite compatti a colori.</summary>
        <CommandMethod(NomiComandi.Galaga8)>
        Public Sub ComandoGalaga8()
            Dim doc = Inizia()
            If doc Is Nothing Then Return

            ' se il pannello e' gia' aperto, lo riporta davanti
            If _finestraGala8 IsNot Nothing Then
                Try
                    _finestraGala8.Visible = True
                    _finestraGala8.Activate()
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
                v.ViewTwist = 0.0
                v.Height = 1000.0
                v.Width = 1600.0
                ed.SetCurrentView(v)
            Catch
            End Try

            _docGala8 = doc
            _disegnoGala8 = New Disegno(base)
            Dim gioco As New Galaga8()
            _finestraGala8 = New FormGalaga8(gioco, _disegnoGala8)
            AddHandler _finestraGala8.Chiusa, AddressOf FinestraGala8Chiusa

            If Not _agganciatoGala8 Then
                AddHandler CAD_App.DocumentManager.DocumentToBeDestroyed, AddressOf DocumentoGala8Chiuso
                _agganciatoGala8 = True
            End If

            Try
                CAD_App.ShowModelessDialog(_finestraGala8)
                ed.WriteMessage(vbLf & "GALAGA8: pannello HD aperto. Formazione classica, navicella e nemici ridisegnati.")
                ed.WriteMessage(vbLf & "Frecce o A/D muovono la navicella, SPAZIO spara, P pausa, R ricomincia, ESC chiude.")
            Catch ex As System.Exception
                CAD_App.ShowAlertDialog("GALAGA8: " & ex.Message)
                ChiudiGalaga8()
            End Try
        End Sub

        ''' <summary>Chiude il pannello GALAGA8 e toglie le linee temporanee dal disegno.</summary>
        Friend Shared Sub ChiudiGalaga8()
            Dim f = _finestraGala8
            _finestraGala8 = Nothing
            If f IsNot Nothing Then
                Try
                    f.Close()
                Catch
                End Try
            End If
            LiberaDisegnoGala8()
        End Sub

        Private Shared Sub LiberaDisegnoGala8()
            Dim d = _disegnoGala8
            _disegnoGala8 = Nothing
            If d IsNot Nothing Then
                Try
                    d.Dispose()
                Catch
                End Try
            End If
        End Sub

        ''' <summary>Il pannello GALAGA8 si e' chiuso: via le linee temporanee.</summary>
        Private Shared Sub FinestraGala8Chiusa(sender As Object, e As EventArgs)
            _finestraGala8 = Nothing
            LiberaDisegnoGala8()
        End Sub

        ''' <summary>Si chiude il disegno di GALAGA8: ferma tutto.</summary>
        Private Shared Sub DocumentoGala8Chiuso(sender As Object, e As DocumentCollectionEventArgs)
            If _docGala8 Is Nothing OrElse e.Document IsNot _docGala8 Then Return
            _docGala8 = Nothing
            ChiudiGalaga8()
        End Sub

    End Class

End Namespace
