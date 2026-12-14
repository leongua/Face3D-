' Comandi.vb: il comando FACE3D (porting del LISP FACE3D.lsp).
' Apre un pannello (FormFace3d) e disegna nel disegno il volto wireframe 3D come linee temporanee, che ruotano,
' pulsano e si colorano per profondita'; dal pannello (o con la tastiera) si ruota, si zooma, si mette in pausa,
' si azzera e si "congela" il volto come linee vere sul layer FACE3D.
' Versione senza licenza: i comandi partono senza nessun controllo.
' Livello AutoCAD.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports Autodesk.AutoCAD.ApplicationServices
Imports Autodesk.AutoCAD.EditorInput
Imports Autodesk.AutoCAD.Geometry
Imports Autodesk.AutoCAD.Runtime
Imports CAD_App = Autodesk.AutoCAD.ApplicationServices.Application

<Assembly: CommandClass(GetType(Face3D.Comandi))>

Namespace Face3D

    ''' <summary>I nomi dei comandi dei giochi e di FACE3D.</summary>
    Friend NotInheritable Class NomiComandi
        Public Const Face3d As String = "FACE3D"
        Public Const Face3dSenzaFinestra As String = "-FACE3D"
        Public Const SpaceInvaders As String = "SPACEINVADERS"
        Public Const Doom As String = "DOOM"
        Public Const Centipede As String = "CENTIPEDE"
        Public Const Galaga As String = "GALAGA"
        Public Const Galaga8 As String = "GALAGA8"
        Public Const Arkanoid As String = "ARKANOID"
        Public Const DonkeyKong As String = "DONKEYKONG"
    End Class

    Partial Public Class Comandi

        Private Shared _doc As Document
        Private Shared _finestra As FormFace3d
        Private Shared _disegno As Disegno
        Private Shared _agganciato As Boolean

        ''' <summary>Il documento attivo, se c'e'.</summary>
        Private Shared Function Inizia() As Document
            Dim doc = CAD_App.DocumentManager.MdiActiveDocument
            If doc Is Nothing Then Return Nothing
            Return doc
        End Function

        <CommandMethod(NomiComandi.Face3d)>
        Public Sub ComandoFace3D()
            Dim doc = Inizia()
            If doc Is Nothing Then Return

            ' se il pannello e' gia' aperto, lo riporta davanti
            If _finestra IsNot Nothing Then
                Try
                    _finestra.Visible = True
                    _finestra.Activate()
                Catch
                End Try
                Return
            End If

            Dim ed = doc.Editor
            Dim base As New Point3d(0.0, 0.0, 0.0)
            Dim r = ed.GetPoint(New PromptPointOptions(vbLf & "Punto d'inserimento del volto <0,0,0>: ") With {.AllowNone = True})
            If r.Status = PromptStatus.Cancel Then Return
            If r.Status = PromptStatus.OK Then base = r.Value

            ' inquadra il volto (vista Front: il viso guarda verso di noi)
            Try
                Dim v = ed.GetCurrentView()
                v.CenterPoint = New Point2d(base.X, base.Y)
                v.Height = 2200.0
                v.Width = v.Height * 1.5
                ed.SetCurrentView(v)
            Catch
            End Try

            _doc = doc
            _disegno = New Disegno(base)
            Dim scena As New Scena()
            _finestra = New FormFace3d(scena, _disegno)
            AddHandler _finestra.Chiusa, AddressOf FinestraChiusa

            If Not _agganciato Then
                AddHandler CAD_App.DocumentManager.DocumentToBeDestroyed, AddressOf DocumentoChiuso
                _agganciato = True
            End If

            Try
                CAD_App.ShowModelessDialog(_finestra)
                ed.WriteMessage(vbLf & "FACE3D: pannello aperto. Il volto si disegna nel disegno (linee temporanee).")
                ed.WriteMessage(vbLf & "Tasti: A/D ruota a sinistra/destra, W/S su/giu', Q/E inclina, +/- zoom, SPAZIO azzera, P pausa, ESC chiude.")
            Catch ex As System.Exception
                CAD_App.ShowAlertDialog("FACE3D: " & ex.Message)
                Chiudi()
            End Try
        End Sub

        ''' <summary>Chiude il pannello e toglie le linee temporanee dal disegno.</summary>
        Friend Shared Sub Chiudi()
            Dim f = _finestra
            _finestra = Nothing
            If f IsNot Nothing Then
                Try
                    f.Close()
                Catch
                End Try
            End If
            LiberaDisegno()
        End Sub

        Private Shared Sub LiberaDisegno()
            Dim d = _disegno
            _disegno = Nothing
            If d IsNot Nothing Then
                Try
                    d.Dispose()
                Catch
                End Try
            End If
        End Sub

        ''' <summary>Il pannello si e' chiuso: via le linee temporanee.</summary>
        Private Shared Sub FinestraChiusa(sender As Object, e As EventArgs)
            _finestra = Nothing
            LiberaDisegno()
        End Sub

        ''' <summary>Si chiude il disegno dell'animazione: ferma tutto.</summary>
        Private Shared Sub DocumentoChiuso(sender As Object, e As DocumentCollectionEventArgs)
            If _doc Is Nothing OrElse e.Document IsNot _doc Then Return
            _doc = Nothing
            Chiudi()
        End Sub

    End Class

End Namespace
