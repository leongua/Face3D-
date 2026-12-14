' FormArkanoid.vb: controlli WinForms per Arkanoid sul disegno CAD.
' Il pannello usa il motore e IDisegnatore senza dipendere dalle API AutoCAD.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace Face3D

    Public Class FormArkanoid
        Inherits Form

        Private Const Dt As Double = 0.04
        Private ReadOnly _gioco As Arkanoid
        Private ReadOnly _disegnatore As IDisegnatore
        Private ReadOnly _timer As System.Windows.Forms.Timer
        Private ReadOnly _hud As Label
        Private ReadOnly _info As Label
        Private ReadOnly _btnPausa As Button

        Public Event Chiusa As EventHandler

        Public Sub New(gioco As Arkanoid, disegnatore As IDisegnatore)
            _gioco = gioco
            _disegnatore = disegnatore

            Stile.Prepara(Me, "ARKANOID - wireframe", 410, 230)
            FormBorderStyle = FormBorderStyle.Sizable

            _hud = New Label() With {.Location = New Point(10, 8), .Size = New Size(390, 20),
                                     .Font = Stile.CarattereFisso(10.0F, FontStyle.Bold), .ForeColor = Stile.Ok}
            Controls.Add(_hud)

            _info = New Label() With {.Location = New Point(10, 30), .Size = New Size(390, 34),
                                      .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = Stile.Tenue}
            Controls.Add(_info)

            Dim grp As New GroupBox() With {.Text = "Comandi", .Location = New Point(8, 68), .Size = New Size(394, 70)}
            Dim bSx As New Button() With {.Text = "◀  SINISTRA", .Location = New Point(10, 24), .Size = New Size(112, 34), .UseVisualStyleBackColor = True}
            Dim bLancia As New Button() With {.Text = "LANCIA (SPAZIO)", .Location = New Point(128, 24), .Size = New Size(132, 34), .UseVisualStyleBackColor = True}
            Dim bDx As New Button() With {.Text = "DESTRA  ▶", .Location = New Point(266, 24), .Size = New Size(112, 34), .UseVisualStyleBackColor = True}
            grp.Controls.Add(bSx)
            grp.Controls.Add(bLancia)
            grp.Controls.Add(bDx)
            Controls.Add(grp)

            _btnPausa = New Button() With {.Text = "Pausa", .Location = New Point(8, 150), .Size = New Size(94, 28), .UseVisualStyleBackColor = True}
            Dim btnNuova As New Button() With {.Text = "Nuova partita", .Location = New Point(110, 150), .Size = New Size(116, 28), .UseVisualStyleBackColor = True}
            Dim btnChiudi As New Button() With {.Text = "Chiudi", .Location = New Point(324, 150), .Size = New Size(78, 28), .UseVisualStyleBackColor = True}
            Controls.Add(_btnPausa)
            Controls.Add(btnNuova)
            Controls.Add(btnChiudi)

            AddHandler bSx.MouseDown, Sub(s, e) _gioco.MuoviSinistra()
            AddHandler bSx.MouseUp, Sub(s, e) _gioco.Ferma()
            AddHandler bSx.MouseCaptureChanged, Sub(s, e)
                                                    If Not bSx.Capture Then _gioco.Ferma()
                                                End Sub
            AddHandler bDx.MouseDown, Sub(s, e) _gioco.MuoviDestra()
            AddHandler bDx.MouseUp, Sub(s, e) _gioco.Ferma()
            AddHandler bDx.MouseCaptureChanged, Sub(s, e)
                                                    If Not bDx.Capture Then _gioco.Ferma()
                                                End Sub
            AddHandler bLancia.Click, Sub(s, e) _gioco.Lancia()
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

        Private Sub Aggiorna()
            _hud.Text = String.Format("PUNTI {0}    VITE {1}    LIVELLO {2}/10    MATTONI {3}",
                                      _gioco.Punteggio, _gioco.Vite, _gioco.Livello, _gioco.MattoniRimasti)
            Select Case _gioco.Stato
                Case StatoGioco.Perso
                    Mostra("PARTITA TERMINATA - premi R o Nuova partita per ricominciare.", Tono.Errore)
                Case StatoGioco.Vinto
                    Mostra("COMPLETATO! Hai superato tutti i livelli. Premi R per ricominciare.", Tono.Riuscito)
                Case Else
                    Mostra(If(_gioco.PallaInAttesa,
                              "Muovi la racchetta con A/D o le frecce, poi premi SPAZIO per lanciare.",
                              "A/D o frecce muovono la racchetta; raccogli le capsule e non far cadere la palla."), Tono.Normale)
            End Select
        End Sub

        Private Sub Disegna()
            Try
                _disegnatore.Aggiorna(_gioco.Fotogramma())
            Catch ex As Exception
                Mostra("Errore: " & ex.Message, Tono.Errore)
            End Try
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

        Private Sub Mostra(testo As String, tono As Tono)
            _info.ForeColor = If(tono = Tono.Errore, Stile.Errore, If(tono = Tono.Riuscito, Stile.Ok, Stile.Tenue))
            _info.Text = testo
        End Sub

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            Select Case e.KeyCode
                Case Keys.Left, Keys.A
                    _gioco.MuoviSinistra()
                Case Keys.Right, Keys.D
                    _gioco.MuoviDestra()
                Case Keys.Space
                    _gioco.Lancia()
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
            If e.KeyCode = Keys.Left OrElse e.KeyCode = Keys.A OrElse
               e.KeyCode = Keys.Right OrElse e.KeyCode = Keys.D Then
                _gioco.Ferma()
                e.Handled = True
            End If
        End Sub

        Protected Overrides Sub OnDeactivate(e As EventArgs)
            MyBase.OnDeactivate(e)
            _gioco.Ferma()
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

    End Class

End Namespace
