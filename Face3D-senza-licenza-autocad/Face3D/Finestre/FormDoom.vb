' FormDoom.vb: il pannello di DOOM (modeless). Fa girare il gioco Doom e dice al Disegnatore di aggiornare le linee
' nel disegno CAD. Mostra vita, armatura, munizioni e nemici; si comanda con la tastiera (W/S avanti-indietro, A/D o
' frecce per girare, Q/E strafe, F usa porte e interruttori, 1-7 armi, SPAZIO spara, P pausa, R nuova partita, ESC
' chiude) o con i pulsanti. Con *Mouse* (M) il puntatore viene catturato: muoverlo gira e fa avanzare/indietreggiare,
' il click sinistro spara.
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

    Public Class FormDoom
        Inherits Form

        Private Const Dt As Double = 0.03
        Private Const SensGiro As Double = 0.0042
        Private Const SensPasso As Double = 0.006

        Private ReadOnly _gioco As Doom
        Private ReadOnly _disegnatore As IDisegnatore
        Private ReadOnly _timer As System.Windows.Forms.Timer

        Private ReadOnly _hud As Label
        Private ReadOnly _info As Label
        Private ReadOnly _btnPausa As Button
        Private ReadOnly _btnMouse As Button

        Private _mouseAttivo As Boolean
        Private _clipPrec As Rectangle

        ''' <summary>Il pannello si e' chiuso (definitivamente).</summary>
        Public Event Chiusa As EventHandler

        Public Sub New(gioco As Doom, disegnatore As IDisegnatore)
            _gioco = gioco
            _disegnatore = disegnatore

            Stile.Prepara(Me, "DOOM - wireframe", 404, 320)
            FormBorderStyle = FormBorderStyle.Sizable

            _hud = New Label() With {.Location = New Point(10, 6), .Size = New Size(384, 36),
                                     .Font = Stile.CarattereFisso(8.5F, FontStyle.Bold), .ForeColor = Stile.Ok}
            Controls.Add(_hud)

            _info = New Label() With {.Location = New Point(10, 46), .Size = New Size(384, 36),
                                      .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = Stile.Tenue}
            Controls.Add(_info)

            Dim grp As New GroupBox() With {.Text = "Comandi (SHIFT corre)", .Location = New Point(8, 86), .Size = New Size(388, 94)}

            Dim bAv As New Button() With {.Text = "Avanti (W)", .Location = New Point(8, 22), .Size = New Size(86, 30), .UseVisualStyleBackColor = True}
            Dim bInd As New Button() With {.Text = "Indietro (S)", .Location = New Point(98, 22), .Size = New Size(86, 30), .UseVisualStyleBackColor = True}
            Dim bUsa As New Button() With {.Text = "Usa (F)", .Location = New Point(188, 22), .Size = New Size(86, 30), .UseVisualStyleBackColor = True}
            Dim bFuoco As New Button() With {.Text = "FUOCO (Spazio)", .Location = New Point(278, 22), .Size = New Size(102, 30), .UseVisualStyleBackColor = True}
            Dim bSx As New Button() With {.Text = "Gira Sx (A)", .Location = New Point(8, 58), .Size = New Size(86, 30), .UseVisualStyleBackColor = True}
            Dim bDx As New Button() With {.Text = "Gira Dx (D)", .Location = New Point(98, 58), .Size = New Size(86, 30), .UseVisualStyleBackColor = True}
            Dim bStrafeSx As New Button() With {.Text = "Str< Q", .Location = New Point(188, 58), .Size = New Size(42, 30), .UseVisualStyleBackColor = True}
            Dim bStrafeDx As New Button() With {.Text = "Str> E", .Location = New Point(234, 58), .Size = New Size(42, 30), .UseVisualStyleBackColor = True}
            _btnMouse = New Button() With {.Text = "Mouse: spento (M)", .Location = New Point(278, 58), .Size = New Size(102, 30), .UseVisualStyleBackColor = True}
            grp.Controls.Add(bAv)
            grp.Controls.Add(bInd)
            grp.Controls.Add(bUsa)
            grp.Controls.Add(bFuoco)
            grp.Controls.Add(bSx)
            grp.Controls.Add(bDx)
            grp.Controls.Add(bStrafeSx)
            grp.Controls.Add(bStrafeDx)
            grp.Controls.Add(_btnMouse)
            Controls.Add(grp)

            Dim grpArmi As New GroupBox() With {.Text = "Armi (1-7)", .Location = New Point(8, 184), .Size = New Size(388, 54)}
            For i = 0 To 6
                Dim n = i
                Dim b As New Button() With {.Text = (i + 1).ToString(),
                                            .Location = New Point(8 + i * 54, 20), .Size = New Size(50, 26),
                                            .UseVisualStyleBackColor = True}
                AddHandler b.Click, Sub(s, e) _gioco.SelezionaArma(n)
                grpArmi.Controls.Add(b)
            Next
            Controls.Add(grpArmi)

            _btnPausa = New Button() With {.Text = "Pausa", .Location = New Point(8, 246), .Size = New Size(100, 26), .UseVisualStyleBackColor = True}
            Dim btnNuova = New Button() With {.Text = "Nuova partita", .Location = New Point(114, 246), .Size = New Size(110, 26), .UseVisualStyleBackColor = True}
            Dim btnChiudi = New Button() With {.Text = "Chiudi", .Location = New Point(230, 246), .Size = New Size(166, 26), .UseVisualStyleBackColor = True}
            Controls.Add(_btnPausa)
            Controls.Add(btnNuova)
            Controls.Add(btnChiudi)

            ' movimento tenendo premuto il pulsante
            AddHandler bAv.MouseDown, Sub(s, e) _gioco.Avanti()
            AddHandler bAv.MouseUp, Sub(s, e) _gioco.FermaAvanti()
            AddHandler bInd.MouseDown, Sub(s, e) _gioco.Indietro()
            AddHandler bInd.MouseUp, Sub(s, e) _gioco.FermaAvanti()
            AddHandler bSx.MouseDown, Sub(s, e) _gioco.GiraSx()
            AddHandler bSx.MouseUp, Sub(s, e) _gioco.FermaRotazione()
            AddHandler bDx.MouseDown, Sub(s, e) _gioco.GiraDx()
            AddHandler bDx.MouseUp, Sub(s, e) _gioco.FermaRotazione()
            AddHandler bStrafeSx.MouseDown, Sub(s, e) _gioco.StrafeSx()
            AddHandler bStrafeSx.MouseUp, Sub(s, e) _gioco.FermaStrafe()
            AddHandler bStrafeDx.MouseDown, Sub(s, e) _gioco.StrafeDx()
            AddHandler bStrafeDx.MouseUp, Sub(s, e) _gioco.FermaStrafe()
            AddHandler bUsa.Click, Sub(s, e) Usa()
            AddHandler bFuoco.Click, Sub(s, e) _gioco.Spara()
            AddHandler _btnPausa.Click, Sub(s, e) CommutaPausa()
            AddHandler btnNuova.Click, Sub(s, e) NuovaPartita()
            AddHandler btnChiudi.Click, Sub(s, e) Close()
            AddHandler _btnMouse.Click, Sub(s, e) CommutaMouse()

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
            Dim chiavi = If(_gioco.ChiaveBlu, "B", "-") & If(_gioco.ChiaveRossa, "R", "-") & If(_gioco.ChiaveGialla, "G", "-")
            _hud.Text = String.Format("VITA {0:0}  ARMATURA {1:0}  MUN {2}  LIV {3}/{4}  NEM {5}",
                                      _gioco.Salute, _gioco.Armatura, _gioco.Munizioni, _gioco.Livello,
                                      _gioco.TotaleLivelli, _gioco.NemiciVivi) &
                        Environment.NewLine &
                        String.Format("ARMA: {0}   CHIAVI {1}   SEGRETI {2}/{3}",
                                      _gioco.NomeArma, chiavi, _gioco.SegretiTrovati, _gioco.SegretiTotali)
            Select Case _gioco.Stato
                Case StatoDoom.Perso
                    Mostra("SEI MORTO - premi R (o ""Nuova partita"") per ricominciare.", Tono.Errore)
                Case StatoDoom.Vinto
                    Mostra("LIVELLI COMPLETATI! - premi R per ricominciare.", Tono.Riuscito)
                Case Else
                    Mostra("W/S muovi, A/D o frecce gira, Q/E strafe, F usa, 1-7 armi, SPAZIO spara." &
                           Environment.NewLine & "SHIFT corre, P pausa, R ricomincia, M mouse, ESC chiude.", Tono.Normale)
            End Select
        End Sub

        Private Sub Usa()
            _gioco.Usa()
            Aggiorna()
            Disegna()
        End Sub

        Private Sub CommutaPausa()
            If _mouseAttivo Then RilasciaMouse()
            _gioco.FermaComandi()
            _timer.Enabled = Not _timer.Enabled
            _btnPausa.Text = If(_timer.Enabled, "Pausa", "Riprendi")
            Mostra(If(_timer.Enabled, "Gioco in corso.", "In pausa."), Tono.Normale)
        End Sub

        ' =====================================================================
        ' mouse look
        ' =====================================================================

        Private Shared Function PuntoNeutro() As Point
            Return New Point(6, 6)
        End Function

        Private Sub CommutaMouse()
            If _mouseAttivo Then
                RilasciaMouse()
                Aggiorna()
            Else
                AttivaMouse()
            End If
        End Sub

        Private Sub AttivaMouse()
            _mouseAttivo = True
            _btnMouse.Text = "Mouse: attivo (M)"
            Try
                _clipPrec = Cursor.Clip
                Focus()
                Cursor.Clip = RectangleToScreen(ClientRectangle)
                Cursor.Position = PointToScreen(PuntoNeutro())
                Cursor.Hide()
            Catch
            End Try
            Mostra("Mouse attivo: orizzontale gira, verticale avanza/indietreggia." &
                   Environment.NewLine & "Click sinistro spara; tieni SHIFT per correre." &
                   Environment.NewLine & "M (o Pausa) per riprendere il puntatore.", Tono.Normale)
        End Sub

        Private Sub RilasciaMouse()
            If Not _mouseAttivo Then Return
            _mouseAttivo = False
            _btnMouse.Text = "Mouse: spento (M)"
            Try
                Cursor.Clip = _clipPrec
                Cursor.Show()
            Catch
            End Try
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
                Case Keys.W, Keys.Up
                    _gioco.Avanti()
                Case Keys.S, Keys.Down
                    _gioco.Indietro()
                Case Keys.A, Keys.Left
                    _gioco.GiraSx()
                Case Keys.D, Keys.Right
                    _gioco.GiraDx()
                Case Keys.Q
                    _gioco.StrafeSx()
                Case Keys.E
                    _gioco.StrafeDx()
                Case Keys.ShiftKey
                    _gioco.IniziaCorsa()
                Case Keys.F
                    Usa()
                Case Keys.D1, Keys.NumPad1
                    _gioco.SelezionaArma(0)
                Case Keys.D2, Keys.NumPad2
                    _gioco.SelezionaArma(1)
                Case Keys.D3, Keys.NumPad3
                    _gioco.SelezionaArma(2)
                Case Keys.D4, Keys.NumPad4
                    _gioco.SelezionaArma(3)
                Case Keys.D5, Keys.NumPad5
                    _gioco.SelezionaArma(4)
                Case Keys.D6, Keys.NumPad6
                    _gioco.SelezionaArma(5)
                Case Keys.D7, Keys.NumPad7
                    _gioco.SelezionaArma(6)
                Case Keys.Space
                    _gioco.Spara()
                Case Keys.P
                    CommutaPausa()
                Case Keys.M
                    CommutaMouse()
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
                Case Keys.W, Keys.Up, Keys.S, Keys.Down
                    _gioco.FermaAvanti()
                Case Keys.A, Keys.Left, Keys.D, Keys.Right
                    _gioco.FermaRotazione()
                Case Keys.Q, Keys.E
                    _gioco.FermaStrafe()
                Case Keys.ShiftKey
                    _gioco.FermaCorsa()
                Case Else
                    Return
            End Select
            e.Handled = True
        End Sub

        ' =====================================================================
        ' mouse look
        ' =====================================================================

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            If Not _mouseAttivo Then Return

            Dim c = PuntoNeutro()
            Dim dx = e.X - c.X
            Dim dy = e.Y - c.Y
            If dx = 0 AndAlso dy = 0 Then Return

            Cursor.Position = PointToScreen(c)
            If Not _timer.Enabled Then Return
            ' Orizzontale: rotazione. Verticale: avanti e indietro.
            _gioco.MuoviSguardo(dx * SensGiro, -dy * SensPasso)
            Disegna()
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            If Not _mouseAttivo OrElse e.Button <> MouseButtons.Left Then Return
            _gioco.Spara()
            Disegna()
        End Sub

        Protected Overrides Sub OnDeactivate(e As EventArgs)
            MyBase.OnDeactivate(e)
            _gioco.FermaComandi()
            If _mouseAttivo Then
                RilasciaMouse()
                Aggiorna()
            End If
        End Sub

        Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
            RilasciaMouse()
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
