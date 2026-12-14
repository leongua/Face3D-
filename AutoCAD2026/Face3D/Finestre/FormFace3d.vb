' FormFace3d.vb: il pannello di FACE3D (modeless). Comanda l'animazione della Scena e dice al Disegnatore di
' aggiornare le linee nel disegno. Dal pannello si ruota (pulsanti), si zooma, si cambia velocita', si accendono e
' spengono i colori per profondita' e l'alone, si mette in pausa, si azzera e si congela il volto sul disegno.
' Il pannello NON conosce AutoCAD: parla solo con IDisegnatore (livello Motore).
' Livello Finestre: Windows Forms e motore, non AutoCAD.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace Face3D

    Public Class FormFace3d
        Inherits Form

        Private ReadOnly _scena As Scena
        Private ReadOnly _disegnatore As IDisegnatore
        Private ReadOnly _timer As System.Windows.Forms.Timer

        Private ReadOnly _stato As Label
        Private ReadOnly _chkAuto As CheckBox
        Private ReadOnly _chkProfondita As CheckBox
        Private ReadOnly _chkAlone As CheckBox
        Private ReadOnly _trkZoom As TrackBar
        Private ReadOnly _trkVelocita As TrackBar
        Private ReadOnly _valZoom As Label
        Private ReadOnly _valVelocita As Label
        Private ReadOnly _btnPausa As Button

        ''' <summary>Il pannello si e' chiuso (definitivamente).</summary>
        Public Event Chiusa As EventHandler

        Public Sub New(scena As Scena, disegnatore As IDisegnatore)
            _scena = scena
            _disegnatore = disegnatore

            Stile.Prepara(Me, "FACE3D - Volto wireframe 3D", 330, 366)
            FormBorderStyle = FormBorderStyle.Sizable

            ' --- stato / suggerimenti ---
            _stato = New Label() With {.Location = New Point(8, 6), .Size = New Size(314, 34), .TextAlign = ContentAlignment.MiddleLeft,
                                       .ForeColor = Stile.Tenue, .BackColor = SystemColors.Control}
            _stato.Text = "A/D e W/S ruotano, Q/E inclinano, +/- zoom, SPAZIO azzera, P pausa, ESC chiude." & Environment.NewLine &
                          "Il volto si disegna nel disegno come linee temporanee."
            Controls.Add(_stato)

            ' --- rotazione ---
            Dim grpRot As New GroupBox() With {.Text = "Rotazione", .Location = New Point(8, 44), .Size = New Size(314, 90)}
            grpRot.Controls.Add(RuotaPuls("↺ Inclina", 14, 22, 0.0, 0.0, -0.1))
            grpRot.Controls.Add(RuotaPuls("▲ Su", 112, 22, -0.1, 0.0, 0.0))
            grpRot.Controls.Add(RuotaPuls("↻ Inclina", 210, 22, 0.0, 0.0, 0.1))
            grpRot.Controls.Add(RuotaPuls("◀ Sx", 14, 54, 0.0, -0.1, 0.0))
            grpRot.Controls.Add(RuotaPuls("▼ Giu'", 112, 54, 0.1, 0.0, 0.0))
            grpRot.Controls.Add(RuotaPuls("▶ Dx", 210, 54, 0.0, 0.1, 0.0))
            Controls.Add(grpRot)

            ' --- vista (zoom) ---
            Dim grpVista As New GroupBox() With {.Text = "Vista", .Location = New Point(8, 140), .Size = New Size(314, 56)}
            grpVista.Controls.Add(New Label() With {.Text = "Zoom", .Location = New Point(12, 24), .AutoSize = True})
            _trkZoom = New TrackBar() With {.Location = New Point(62, 18), .Width = 194, .Minimum = 60, .Maximum = 500, .Value = 200,
                                            .TickFrequency = 40, .SmallChange = 10, .LargeChange = 40}
            _valZoom = New Label() With {.Location = New Point(258, 24), .Size = New Size(48, 18), .TextAlign = ContentAlignment.MiddleRight}
            grpVista.Controls.Add(_trkZoom)
            grpVista.Controls.Add(_valZoom)
            Controls.Add(grpVista)

            ' --- animazione ---
            Dim grpAnim As New GroupBox() With {.Text = "Animazione", .Location = New Point(8, 202), .Size = New Size(314, 118)}
            grpAnim.Controls.Add(New Label() With {.Text = "Velocita'", .Location = New Point(12, 24), .AutoSize = True})
            _trkVelocita = New TrackBar() With {.Location = New Point(76, 18), .Width = 178, .Minimum = 1, .Maximum = 40, .Value = 10,
                                                .TickFrequency = 5, .SmallChange = 1, .LargeChange = 5}
            _valVelocita = New Label() With {.Location = New Point(258, 24), .Size = New Size(48, 18), .TextAlign = ContentAlignment.MiddleRight}
            _chkAuto = New CheckBox() With {.Text = "Auto-rotazione", .Location = New Point(12, 58), .Size = New Size(240, 20), .Checked = _scena.AutoRotazione}
            _chkProfondita = New CheckBox() With {.Text = "Colori per profondita'", .Location = New Point(12, 78), .Size = New Size(260, 20), .Checked = _scena.ColoriProfondita}
            _chkAlone = New CheckBox() With {.Text = "Alone e particelle", .Location = New Point(12, 98), .Size = New Size(260, 20), .Checked = _scena.Alone}
            grpAnim.Controls.Add(_trkVelocita)
            grpAnim.Controls.Add(_valVelocita)
            grpAnim.Controls.Add(_chkAuto)
            grpAnim.Controls.Add(_chkProfondita)
            grpAnim.Controls.Add(_chkAlone)
            Controls.Add(grpAnim)

            ' --- pulsanti in fondo ---
            _btnPausa = New Button() With {.Text = "Pausa", .Location = New Point(8, 330), .Size = New Size(72, 26), .UseVisualStyleBackColor = True}
            Dim btnReset = New Button() With {.Text = "Reset", .Location = New Point(88, 330), .Size = New Size(72, 26), .UseVisualStyleBackColor = True}
            Dim btnCongela = New Button() With {.Text = "Congela", .Location = New Point(168, 330), .Size = New Size(72, 26), .UseVisualStyleBackColor = True}
            Dim btnChiudi = New Button() With {.Text = "Chiudi", .Location = New Point(248, 330), .Size = New Size(74, 26), .UseVisualStyleBackColor = True}
            Controls.Add(_btnPausa)
            Controls.Add(btnReset)
            Controls.Add(btnCongela)
            Controls.Add(btnChiudi)

            ' --- eventi ---
            AddHandler _trkZoom.ValueChanged, Sub(s, e)
                                                  _scena.Scala = _trkZoom.Value
                                                  _valZoom.Text = _trkZoom.Value.ToString()
                                                  Disegna()
                                              End Sub
            AddHandler _trkVelocita.ValueChanged, Sub(s, e)
                                                      _scena.Velocita = _trkVelocita.Value / 10.0
                                                      _valVelocita.Text = (_trkVelocita.Value / 10.0).ToString("0.0")
                                                  End Sub
            AddHandler _chkAuto.CheckedChanged, Sub(s, e) _scena.AutoRotazione = _chkAuto.Checked
            AddHandler _chkProfondita.CheckedChanged, Sub(s, e)
                                                          _scena.ColoriProfondita = _chkProfondita.Checked
                                                          Disegna()
                                                      End Sub
            AddHandler _chkAlone.CheckedChanged, Sub(s, e)
                                                     _scena.Alone = _chkAlone.Checked
                                                     Disegna()
                                                 End Sub
            AddHandler _btnPausa.Click, Sub(s, e) CommutaPausa()
            AddHandler btnReset.Click, Sub(s, e) Azzera()
            AddHandler btnCongela.Click, Sub(s, e) Congela()
            AddHandler btnChiudi.Click, Sub(s, e) Close()

            ' --- timer dell'animazione ---
            _timer = New System.Windows.Forms.Timer() With {.Interval = 50}
            AddHandler _timer.Tick, Sub(s, e) Passo()
            AddHandler Me.Shown, Sub(s, e)
                                     _valZoom.Text = _trkZoom.Value.ToString()
                                     _valVelocita.Text = (_trkVelocita.Value / 10.0).ToString("0.0")
                                     _timer.Start()
                                     Disegna()
                                 End Sub
        End Sub

        Private Function RuotaPuls(scritta As String, x As Integer, y As Integer, dx As Double, dy As Double, dz As Double) As Button
            Dim b As New Button() With {.Text = scritta, .Location = New Point(x, y), .Size = New Size(90, 28), .UseVisualStyleBackColor = True}
            AddHandler b.Click, Sub(s, e)
                                    _scena.Ruota(dx, dy, dz)
                                    Disegna()
                                End Sub
            Return b
        End Function

        ' =====================================================================
        ' animazione
        ' =====================================================================

        Private Sub Passo()
            _scena.Avanza()
            Disegna()
        End Sub

        Private Sub Disegna()
            If _timer Is Nothing Then Return
            Try
                _disegnatore.Aggiorna(_scena.Fotogramma())
            Catch ex As Exception
                Mostra("Errore: " & ex.Message, Tono.Errore)
            End Try
        End Sub

        Private Sub CommutaPausa()
            _timer.Enabled = Not _timer.Enabled
            _btnPausa.Text = If(_timer.Enabled, "Pausa", "Riprendi")
            Mostra(If(_timer.Enabled, "Animazione in corso.", "In pausa (i pulsanti funzionano ancora)."), Tono.Normale)
        End Sub

        Private Sub Azzera()
            _scena.Azzera()
            _scena.Scala = 200.0
            _trkZoom.Value = 200
            Mostra("Posizione azzerata.", Tono.Normale)
            Disegna()
        End Sub

        Private Sub Congela()
            Try
                _disegnatore.Congela(_scena)
                Mostra("Volto scritto nel disegno sul layer " & Disegno.LayerFace & ".", Tono.Riuscito)
            Catch ex As Exception
                Mostra("Congela: " & ex.Message, Tono.Errore)
            End Try
        End Sub

        Private Sub Mostra(testo As String, t As Tono)
            _stato.ForeColor = If(t = Tono.Errore, Stile.Errore, If(t = Tono.Riuscito, Stile.Ok, Stile.Tenue))
            _stato.Text = testo
        End Sub

        ' =====================================================================
        ' tastiera
        ' =====================================================================

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            Select Case e.KeyCode
                Case Keys.A, Keys.Left
                    _scena.Ruota(0.0, -0.1, 0.0)
                    Disegna()
                Case Keys.D, Keys.Right
                    _scena.Ruota(0.0, 0.1, 0.0)
                    Disegna()
                Case Keys.W, Keys.Up
                    _scena.Ruota(-0.1, 0.0, 0.0)
                    Disegna()
                Case Keys.S, Keys.Down
                    _scena.Ruota(0.1, 0.0, 0.0)
                    Disegna()
                Case Keys.Q
                    _scena.Ruota(0.0, 0.0, -0.1)
                    Disegna()
                Case Keys.E
                    _scena.Ruota(0.0, 0.0, 0.1)
                    Disegna()
                Case Keys.Oemplus, Keys.Add
                    _trkZoom.Value = Math.Min(_trkZoom.Maximum, _trkZoom.Value + 20)
                Case Keys.OemMinus, Keys.Subtract
                    _trkZoom.Value = Math.Max(_trkZoom.Minimum, _trkZoom.Value - 20)
                Case Keys.Space
                    Azzera()
                Case Keys.P
                    CommutaPausa()
                Case Keys.Escape
                    Close()
                Case Else
                    Return
            End Select
            e.Handled = True
            e.SuppressKeyPress = True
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
