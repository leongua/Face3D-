' FormGalaga8.vb: il pannello di GALAGA8 HD (modeless). Fa girare il gioco Galaga8 HD e dice al Disegnatore di aggiornare le
' linee nel disegno CAD. Mostra punteggio, vite, ondata e nemici rimasti; si comanda con la tastiera (frecce o A/D,
' SPAZIO per sparare, P pausa, R nuova partita, ESC chiude) o con i pulsanti.
' Il pannello NON conosce AutoCAD: parla solo con IDisegnatore (livello Motore), come FormFace3d e FormInvasori.
' Livello Finestre: Windows Forms e motore, non AutoCAD.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace Face3D

    Public Class FormGalaga8
        Inherits Form

        Private Const Dt As Double = 0.04

        Private ReadOnly _gioco As Galaga8
        Private ReadOnly _disegnatore As IDisegnatore
        Private ReadOnly _timer As System.Windows.Forms.Timer

        Private ReadOnly _hud As Label
        Private ReadOnly _info As Label
        Private ReadOnly _btnPausa As Button

        ''' <summary>Il pannello si e' chiuso (definitivamente).</summary>
        Public Event Chiusa As EventHandler

        Public Sub New(gioco As Galaga8, disegnatore As IDisegnatore)
            _gioco = gioco
            _disegnatore = disegnatore

            Stile.Prepara(Me, "GALAGA8 HD - wireframe", 386, 200)
            FormBorderStyle = FormBorderStyle.Sizable

            _hud = New Label() With {.Location = New Point(10, 8), .Size = New Size(366, 18),
                                     .Font = Stile.CarattereFisso(10.0F, FontStyle.Bold), .ForeColor = Stile.Ok}
            Controls.Add(_hud)

            _info = New Label() With {.Location = New Point(10, 28), .Size = New Size(366, 38),
                                      .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = Stile.Tenue}
            Controls.Add(_info)

            Dim grp As New GroupBox() With {.Text = "Comandi", .Location = New Point(8, 70), .Size = New Size(370, 68)}

            Dim bSx As New Button() With {.Text = "◀  Sx (A)", .Location = New Point(10, 24), .Size = New Size(95, 34), .UseVisualStyleBackColor = True}
            Dim bDx As New Button() With {.Text = "Dx (D)  ▶", .Location = New Point(110, 24), .Size = New Size(95, 34), .UseVisualStyleBackColor = True}
            Dim bFuoco As New Button() With {.Text = "FUOCO (Spazio)", .Location = New Point(210, 24), .Size = New Size(150, 34), .UseVisualStyleBackColor = True}
            grp.Controls.Add(bSx)
            grp.Controls.Add(bDx)
            grp.Controls.Add(bFuoco)
            Controls.Add(grp)

            _btnPausa = New Button() With {.Text = "Pausa", .Location = New Point(8, 148), .Size = New Size(90, 26), .UseVisualStyleBackColor = True}
            Dim btnNuova = New Button() With {.Text = "Nuova partita", .Location = New Point(104, 148), .Size = New Size(104, 26), .UseVisualStyleBackColor = True}
            Dim btnChiudi = New Button() With {.Text = "Chiudi", .Location = New Point(300, 148), .Size = New Size(78, 26), .UseVisualStyleBackColor = True}
            Controls.Add(_btnPausa)
            Controls.Add(btnNuova)
            Controls.Add(btnChiudi)

            ' movimento tenendo premuto il pulsante
            AddHandler bSx.MouseDown, Sub(s, e) _gioco.MuoviSinistra()
            AddHandler bSx.MouseUp, Sub(s, e) _gioco.Ferma()
            AddHandler bDx.MouseDown, Sub(s, e) _gioco.MuoviDestra()
            AddHandler bDx.MouseUp, Sub(s, e) _gioco.Ferma()
            AddHandler bFuoco.Click, Sub(s, e) _gioco.Spara()
            AddHandler _btnPausa.Click, Sub(s, e) CommutaPausa()
            AddHandler btnNuova.Click, Sub(s, e) NuovaPartita()
            AddHandler btnChiudi.Click, Sub(s, e) Close()

            _timer = New System.Windows.Forms.Timer() With {.Interval = CInt(Dt * 1000.0)}
            AddHandler _timer.Tick, Sub(s, e) Passo()
            AddHandler Me.Shown, Sub(s, e)
                                     _timer.Start()
                                     Aggiorna()
                                     Disegna()
                                 End Sub
        End Sub

        ' =====================================================================
        ' gioco
        ' =====================================================================

        Private Sub Passo()
            Try
                _gioco.Avanza(Dt)
            Catch ex As Exception
                Mostra("Errore: " & ex.Message, Tono.Errore)
                Return
            End Try
            Aggiorna()
            Disegna()
        End Sub

        Private Sub Disegna()
            Try
                _disegnatore.Aggiorna(_gioco.Fotogramma())
            Catch ex As Exception
                Mostra("Errore: " & ex.Message, Tono.Errore)
            End Try
        End Sub

        Private Sub Aggiorna()
            Dim bonus = If(_gioco.StageBonus, " BONUS", "")
            _hud.Text = String.Format("PUNTI {0}    VITE {1}    ONDATA {2}{3}    NEM {4}/{5}",
                                      _gioco.Punteggio, _gioco.Vite, _gioco.Onda, bonus, _gioco.NemiciVivi, _gioco.Totale)
            Select Case _gioco.Stato
                Case StatoGioco.Perso
                    Mostra("GAME OVER - premi R (o ""Nuova partita"") per ricominciare.", Tono.Errore)
                Case StatoGioco.Vinto
                    Mostra("HAI VINTO! - premi R per ricominciare.", Tono.Riuscito)
                Case Else
                    Mostra("Frecce o A/D per muoverti, SPAZIO per sparare, P pausa, R ricomincia, ESC chiude." & Environment.NewLine &
                           "Formazione da 40 nemici e 255 stage; gli stage 3, 7, 11... sono BONUS.", Tono.Normale)
            End Select
        End Sub

        Private Sub CommutaPausa()
            _gioco.Ferma()
            _timer.Enabled = Not _timer.Enabled
            _btnPausa.Text = If(_timer.Enabled, "Pausa", "Riprendi")
            Mostra(If(_timer.Enabled, "Gioco in corso.", "In pausa."), Tono.Normale)
        End Sub

        Private Sub NuovaPartita()
            _gioco.NuovaPartita()
            If Not _timer.Enabled Then
                _timer.Enabled = True
                _btnPausa.Text = "Pausa"
            End If
            Aggiorna()
            Disegna()
        End Sub

        Private Sub Mostra(testo As String, t As Tono)
            _info.ForeColor = If(t = Tono.Errore, Stile.Errore, If(t = Tono.Riuscito, Stile.Ok, Stile.Tenue))
            _info.Text = testo
        End Sub

        ' =====================================================================
        ' tastiera
        ' =====================================================================

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            Select Case e.KeyCode
                Case Keys.Left, Keys.A
                    _gioco.MuoviSinistra()
                Case Keys.Right, Keys.D
                    _gioco.MuoviDestra()
                Case Keys.Space
                    _gioco.Spara()
                Case Keys.P
                    CommutaPausa()
                Case Keys.R
                    NuovaPartita()
                Case Keys.Escape
                    Close()
                Case Else
                    Return
            End Select
            e.Handled = True
            e.SuppressKeyPress = True
        End Sub

        Protected Overrides Sub OnKeyUp(e As KeyEventArgs)
            MyBase.OnKeyUp(e)
            If e.KeyCode = Keys.Left OrElse e.KeyCode = Keys.A OrElse e.KeyCode = Keys.Right OrElse e.KeyCode = Keys.D Then
                _gioco.Ferma()
                e.Handled = True
            End If
        End Sub

        Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
            Try
                _timer.Stop()
                _timer.Dispose()
            Catch
            End Try
            Try
                _disegnatore.Pulisci()
            Catch
            End Try
            MyBase.OnFormClosed(e)
            RaiseEvent Chiusa(Me, EventArgs.Empty)
        End Sub

        Protected Overrides Sub OnDeactivate(e As EventArgs)
            MyBase.OnDeactivate(e)
            _gioco.Ferma()
        End Sub

    End Class

End Namespace
