' FormDonkeyKong.vb: pannello di controllo per Donkey Kong nel disegno CAD.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace Face3D

    Public Class FormDonkeyKong
        Inherits Form

        Private Const Dt As Double = 0.033
        Private ReadOnly _gioco As DonkeyKong
        Private ReadOnly _disegnatore As IDisegnatore
        Private ReadOnly _timer As System.Windows.Forms.Timer
        Private ReadOnly _hud As Label
        Private ReadOnly _info As Label
        Private ReadOnly _btnPausa As Button

        Public Event Chiusa As EventHandler

        Public Sub New(gioco As DonkeyKong, disegnatore As IDisegnatore)
            _gioco = gioco
            _disegnatore = disegnatore

            Stile.Prepara(Me, "DONKEY KONG - wireframe", 410, 282)
            FormBorderStyle = FormBorderStyle.Sizable

            _hud = New Label() With {.Location = New Point(10, 8), .Size = New Size(390, 20),
                                     .Font = Stile.CarattereFisso(10.0F, FontStyle.Bold), .ForeColor = Stile.Ok}
            Controls.Add(_hud)
            _info = New Label() With {.Location = New Point(10, 30), .Size = New Size(390, 38),
                                      .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = Stile.Tenue}
            Controls.Add(_info)

            Dim grp As New GroupBox() With {.Text = "Movimento (tieni premuto)", .Location = New Point(8, 72), .Size = New Size(394, 108)}
            Dim bSx As New Button() With {.Text = "◀  SINISTRA", .Location = New Point(10, 23), .Size = New Size(112, 32), .UseVisualStyleBackColor = True}
            Dim bSalta As New Button() With {.Text = "SALTA (SPAZIO)", .Location = New Point(128, 23), .Size = New Size(132, 32), .UseVisualStyleBackColor = True}
            Dim bDx As New Button() With {.Text = "DESTRA  ▶", .Location = New Point(266, 23), .Size = New Size(112, 32), .UseVisualStyleBackColor = True}
            Dim bSu As New Button() With {.Text = "▲  SALI (W)", .Location = New Point(80, 62), .Size = New Size(112, 32), .UseVisualStyleBackColor = True}
            Dim bGiu As New Button() With {.Text = "SCENDI (S)  ▼", .Location = New Point(202, 62), .Size = New Size(124, 32), .UseVisualStyleBackColor = True}
            grp.Controls.Add(bSx)
            grp.Controls.Add(bSalta)
            grp.Controls.Add(bDx)
            grp.Controls.Add(bSu)
            grp.Controls.Add(bGiu)
            Controls.Add(grp)

            _btnPausa = New Button() With {.Text = "Pausa", .Location = New Point(8, 190), .Size = New Size(94, 28), .UseVisualStyleBackColor = True}
            Dim btnNuova As New Button() With {.Text = "Nuova partita", .Location = New Point(110, 190), .Size = New Size(116, 28), .UseVisualStyleBackColor = True}
            Dim btnChiudi As New Button() With {.Text = "Chiudi", .Location = New Point(324, 190), .Size = New Size(78, 28), .UseVisualStyleBackColor = True}
            Controls.Add(_btnPausa)
            Controls.Add(btnNuova)
            Controls.Add(btnChiudi)

            CollegaMovimento(bSx, Sub() _gioco.Sinistra(), Sub() _gioco.FermaOrizzontale())
            CollegaMovimento(bDx, Sub() _gioco.Destra(), Sub() _gioco.FermaOrizzontale())
            CollegaMovimento(bSu, Sub() _gioco.Sali(), Sub() _gioco.FermaVerticale())
            CollegaMovimento(bGiu, Sub() _gioco.Scendi(), Sub() _gioco.FermaVerticale())
            AddHandler bSalta.Click, Sub(s, e) _gioco.Salta()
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

        Private Sub CollegaMovimento(b As Button, inizia As Action, ferma As Action)
            AddHandler b.MouseDown, Sub(s, e) inizia()
            AddHandler b.MouseUp, Sub(s, e) ferma()
            AddHandler b.MouseCaptureChanged, Sub(s, e)
                                                  If Not b.Capture Then ferma()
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
            _hud.Text = String.Format("PUNTI {0}    VITE {1}    STAGE {2}/4    PERICOLI {3}",
                                      _gioco.Punteggio, _gioco.Vite, _gioco.Livello, _gioco.PericoliPresenti)
            Select Case _gioco.Stato
                Case StatoGioco.Perso
                    Mostra("GAME OVER - premi R o Nuova partita per ricominciare.", Tono.Errore)
                Case StatoGioco.Vinto
                    Mostra("HAI COMPLETATO TUTTE LE 4 FASI! Premi R per ricominciare.", Tono.Riuscito)
                Case Else
                    Dim obiettivo = _gioco.FaseDescrizione & ": "
                    Select Case _gioco.Livello
                        Case 2 : obiettivo &= "i nastri spingono; schiva le vasche."
                        Case 3 : obiettivo &= "sali sugli ascensori per raggiungere Pauline."
                        Case 4 : obiettivo &= "raccogli gli 8 rivetti."
                        Case Else : obiettivo &= "raggiungi Pauline; usa il martello."
                    End Select
                    Mostra(obiettivo & Environment.NewLine &
                           "A/D o frecce: cammina; W/S: scale o ascensori; SPAZIO: salta.", Tono.Normale)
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
            FermaComandi()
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

        Private Sub FermaComandi()
            _gioco.FermaOrizzontale()
            _gioco.FermaVerticale()
        End Sub

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            Select Case e.KeyCode
                Case Keys.Left, Keys.A
                    _gioco.Sinistra()
                Case Keys.Right, Keys.D
                    _gioco.Destra()
                Case Keys.Up, Keys.W
                    _gioco.Sali()
                Case Keys.Down, Keys.S
                    _gioco.Scendi()
                Case Keys.Space
                    _gioco.Salta()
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
            Select Case e.KeyCode
                Case Keys.Left, Keys.A, Keys.Right, Keys.D
                    _gioco.FermaOrizzontale()
                Case Keys.Up, Keys.W, Keys.Down, Keys.S
                    _gioco.FermaVerticale()
                Case Else
                    Return
            End Select
            e.Handled = True
        End Sub

        Protected Overrides Sub OnDeactivate(e As EventArgs)
            MyBase.OnDeactivate(e)
            FermaComandi()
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
