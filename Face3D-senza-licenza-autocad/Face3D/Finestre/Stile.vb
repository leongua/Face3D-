' Stile.vb: l'aspetto del pannello, stile "Windows classico" (come le finestre di AutoCAD e le DCL): fondo grigio di
' sistema, carattere Tahoma, pulsanti di sistema. La finestra ricorda posizione e dimensione.
' Livello Finestre: Windows Forms e motore, non AutoCAD.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Text
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms

Namespace Face3D

    ''' <summary>Il tono di un messaggio.</summary>
    Public Enum Tono
        Normale
        Riuscito
        Attenzione
        Errore
    End Enum

    Public NotInheritable Class Stile

        Private Sub New()
        End Sub

        ' ---------------- colori (pochi: il resto e' quello di sistema) ----------------
        Public Shared ReadOnly Tenue As Color = Color.FromArgb(96, 96, 96)
        Public Shared ReadOnly Ok As Color = Color.FromArgb(0, 110, 0)
        Public Shared ReadOnly Avviso As Color = Color.FromArgb(120, 80, 0)
        Public Shared ReadOnly Errore As Color = Color.FromArgb(190, 0, 0)

        ' ---------------- caratteri ----------------

        Private Shared _installati As HashSet(Of String)

        Private Shared Function Installato(nome As String) As Boolean
            If _installati Is Nothing Then
                _installati = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                Try
                    Using fc As New InstalledFontCollection()
                        For Each f In fc.Families
                            _installati.Add(f.Name)
                        Next
                    End Using
                Catch
                End Try
            End If
            Return _installati.Contains(nome)
        End Function

        ''' <summary>Il carattere delle finestre: Tahoma, come le finestre classiche (se manca, quello di sistema).</summary>
        Public Shared Function Carattere(Optional dimensione As Single = 8.25F, Optional stile As FontStyle = FontStyle.Regular) As Font
            Return New Font(If(Installato("Tahoma"), "Tahoma", SystemFonts.MessageBoxFont.FontFamily.Name), dimensione, stile)
        End Function

        ''' <summary>Carattere a spaziatura fissa (per i valori mostrati accanto ai cursori).</summary>
        Public Shared Function CarattereFisso(Optional dimensione As Single = 9.0F, Optional stile As FontStyle = FontStyle.Regular) As Font
            Return New Font(If(Installato("Courier New"), "Courier New", FontFamily.GenericMonospace.Name), dimensione, stile)
        End Function

        ' ---------------- finestre ----------------

        ''' <summary>Impostazioni comuni delle finestre; posizione e dimensione si ricordano (per tipo di finestra).</summary>
        Public Shared Sub Prepara(f As Form, titolo As String, larghezza As Integer, altezza As Integer)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.Font = Carattere()
            f.Text = titolo
            f.ClientSize = New Size(larghezza, altezza)
            f.MinimumSize = New Size(larghezza * 4 \ 5, altezza * 4 \ 5)
            f.StartPosition = FormStartPosition.CenterScreen
            f.ShowInTaskbar = False
            f.ShowIcon = False
            f.MinimizeBox = False
            f.BackColor = SystemColors.Control
            f.KeyPreview = True
            Ricorda(f, f.GetType().Name)
        End Sub

        Private Shared ReadOnly Property FilePosizioni As String
            Get
                Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Leonardo", "Face3D", "finestre.txt")
            End Get
        End Property

        Private Shared Function LeggiPosizioni() As Dictionary(Of String, String)
            Dim d As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Try
                If File.Exists(FilePosizioni) Then
                    For Each r In File.ReadAllLines(FilePosizioni)
                        Dim i = r.IndexOf("|"c)
                        If i > 0 Then d(r.Substring(0, i)) = r.Substring(i + 1)
                    Next
                End If
            Catch
            End Try
            Return d
        End Function

        ''' <summary>Rimette la finestra dove l'utente l'aveva lasciata (se e' ancora su uno schermo) e la ricorda alla chiusura.</summary>
        Public Shared Sub Ricorda(f As Form, chiave As String)
            AddHandler f.Load, Sub(s, e)
                                   Try
                                       Dim v As String = Nothing
                                       If Not LeggiPosizioni().TryGetValue(chiave, v) Then Return
                                       Dim n = v.Split("|"c).Select(Function(x) Integer.Parse(x, CultureInfo.InvariantCulture)).ToArray()
                                       If n.Length < 5 Then Return
                                       Dim r As New Rectangle(n(0), n(1), Math.Max(f.MinimumSize.Width, n(2)), Math.Max(f.MinimumSize.Height, n(3)))
                                       If Not Screen.AllScreens.Any(Function(sc) sc.WorkingArea.IntersectsWith(New Rectangle(r.X + 40, r.Y + 10, 120, 40))) Then Return
                                       f.StartPosition = FormStartPosition.Manual
                                       If f.FormBorderStyle = FormBorderStyle.FixedDialog OrElse f.FormBorderStyle = FormBorderStyle.FixedSingle Then
                                           f.Location = r.Location
                                       Else
                                           f.Bounds = r
                                       End If
                                       If n(4) = 1 Then f.WindowState = FormWindowState.Maximized
                                   Catch
                                   End Try
                               End Sub
            AddHandler f.FormClosed, Sub(s, e)
                                         Try
                                             Dim r = If(f.WindowState = FormWindowState.Normal, f.Bounds, f.RestoreBounds)
                                             Dim d = LeggiPosizioni()
                                             d(chiave) = String.Join("|", {r.X, r.Y, r.Width, r.Height, If(f.WindowState = FormWindowState.Maximized, 1, 0)}.
                                                                          Select(Function(x) x.ToString(CultureInfo.InvariantCulture)))
                                             Directory.CreateDirectory(Path.GetDirectoryName(FilePosizioni))
                                             File.WriteAllLines(FilePosizioni, d.Select(Function(kv) kv.Key & "|" & kv.Value))
                                         Catch
                                         End Try
                                     End Sub
        End Sub

        ''' <summary>Un pulsante di sistema (75 x 23 come nelle finestre classiche, o piu' largo).</summary>
        Public Shared Function Bottone(scritta As String, Optional larghezza As Integer = 75) As Button
            Return New Button() With {.Text = scritta, .Size = New Size(Math.Max(75, larghezza), 23), .UseVisualStyleBackColor = True}
        End Function

    End Class

End Namespace
