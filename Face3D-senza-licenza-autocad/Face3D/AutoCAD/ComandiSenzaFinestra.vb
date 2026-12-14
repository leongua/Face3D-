' ComandiSenzaFinestra.vb: -FACE3D, il gemello di FACE3D con le sole domande sulla riga di comando, senza pannello.
' Del pannello resta quello che rimane nel disegno, cioe' il pulsante Congela: chiede posizione, rotazione, zoom e
' opzioni, poi scrive il fotogramma come linee vere sul layer FACE3D con lo stesso Disegno.Congela della finestra.
' Velocita' e Auto-rotazione non si chiedono: contano solo per l'animazione, e qui c'e' un fotogramma solo.
' Niente finestre in nessun percorso: gli errori vanno sulla riga di comando.
' Livello AutoCAD.
' Parte di Face3D: vedi LEGGIMI.md.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Globalization
Imports Autodesk.AutoCAD.ApplicationServices
Imports Autodesk.AutoCAD.EditorInput
Imports Autodesk.AutoCAD.Geometry
Imports Autodesk.AutoCAD.Runtime

Namespace Face3D

    Partial Public Class Comandi

        ' lo stesso campo del cursore Zoom di FormFace3d
        Private Const ZoomMinimo As Integer = 60
        Private Const ZoomMassimo As Integer = 500

        <CommandMethod(NomiComandi.Face3dSenzaFinestra)>
        Public Sub ComandoFace3DSenzaFinestra()
            Dim doc = Inizia()
            If doc Is Nothing Then Return
            Dim ed = doc.Editor

            ' i valori proposti sono quelli di un pannello appena aperto: una Scena nuova, niente di ricordato
            Dim scena As New Scena()

            Dim base As New Point3d(0.0, 0.0, 0.0)
            Dim r = ed.GetPoint(New PromptPointOptions(vbLf & "Punto d'inserimento del volto <0,0,0>: ") With {.AllowNone = True})
            If r.Status = PromptStatus.OK Then
                base = r.Value
            ElseIf r.Status <> PromptStatus.None Then
                Annullato(ed)
                Return
            End If

            ' i versi sono quelli dei pulsanti del pannello
            Dim giro = ChiediGradi(ed, "Rotazione sinistra/destra in gradi, positivo a destra")
            If Not giro.HasValue Then
                Annullato(ed)
                Return
            End If
            Dim suGiu = ChiediGradi(ed, "Rotazione su/giu' in gradi, positivo in giu'")
            If Not suGiu.HasValue Then
                Annullato(ed)
                Return
            End If
            Dim inclina = ChiediGradi(ed, "Inclinazione della testa in gradi, positivo in senso orario")
            If Not inclina.HasValue Then
                Annullato(ed)
                Return
            End If

            Dim zoomProposto = CInt(scena.Scala)
            Dim z = ed.GetInteger(New PromptIntegerOptions(vbLf & "Zoom, da " & ZoomMinimo & " a " & ZoomMassimo & " <" & zoomProposto & ">: ") With {
                                      .AllowNone = True, .AllowNegative = True, .AllowZero = True})
            Dim zoom = zoomProposto
            If z.Status = PromptStatus.OK Then
                zoom = z.Value
            ElseIf z.Status <> PromptStatus.None Then
                Annullato(ed)
                Return
            End If
            If zoom < ZoomMinimo OrElse zoom > ZoomMassimo Then
                ed.WriteMessage(vbLf & "-FACE3D: zoom " & zoom & " fuori campo (da " & ZoomMinimo & " a " & ZoomMassimo & "): annullato, disegno invariato.")
                Return
            End If

            Dim colori = ChiediSiNo(ed, "Colori per profondita'", scena.ColoriProfondita)
            If Not colori.HasValue Then
                Annullato(ed)
                Return
            End If
            Dim alone = ChiediSiNo(ed, "Alone e particelle", scena.Alone)
            If Not alone.HasValue Then
                Annullato(ed)
                Return
            End If

            scena.Ruota(Radianti(suGiu.Value), Radianti(giro.Value), Radianti(inclina.Value))
            scena.Scala = zoom
            scena.ColoriProfondita = colori.Value
            scena.Alone = alone.Value

            Try
                Using d As New Disegno(base)
                    d.Congela(scena)
                End Using
            Catch ex As System.Exception
                ed.WriteMessage(vbLf & "-FACE3D: " & ex.Message & ": disegno invariato.")
                Return
            End Try

            ed.WriteMessage(vbLf & "-FACE3D: " & scena.Fotogramma().Count & " linee scritte sul layer " & Disegno.LayerFace &
                            ", punto " & Testo(base.X) & "," & Testo(base.Y) & "," & Testo(base.Z) &
                            ", rotazione sx/dx " & Testo(giro.Value) & ", su/giu' " & Testo(suGiu.Value) & ", inclinazione " & Testo(inclina.Value) &
                            ", zoom " & zoom & ", colori " & SiNo(colori.Value) & ", alone " & SiNo(alone.Value) & ".")
        End Sub

        Private Shared Sub Annullato(ed As Editor)
            ed.WriteMessage(vbLf & "-FACE3D: annullato.")
        End Sub

        ''' <summary>Un angolo in gradi, proposto 0. Nothing se annullato.</summary>
        Private Shared Function ChiediGradi(ed As Editor, domanda As String) As Double?
            Dim r = ed.GetDouble(New PromptDoubleOptions(vbLf & domanda & " <0>: ") With {.AllowNone = True, .AllowNegative = True, .AllowZero = True})
            If r.Status = PromptStatus.None Then Return 0.0
            If r.Status <> PromptStatus.OK Then Return Nothing
            Return r.Value
        End Function

        ''' <summary>Si o No con il valore proposto. Nothing se annullato.</summary>
        Private Shared Function ChiediSiNo(ed As Editor, domanda As String, proposto As Boolean) As Boolean?
            Dim o As New PromptKeywordOptions(vbLf & domanda & " [Si/No] <" & SiNo(proposto) & ">: ") With {.AllowNone = True, .AppendKeywordsToMessage = False}
            o.Keywords.Add("Si")
            o.Keywords.Add("No")
            Dim r = ed.GetKeywords(o)
            If r.Status = PromptStatus.None Then Return proposto
            If r.Status <> PromptStatus.OK Then Return Nothing
            Return r.StringResult = "Si"
        End Function

        Private Shared Function Radianti(gradi As Double) As Double
            Return gradi * Math.PI / 180.0
        End Function

        Private Shared Function SiNo(valore As Boolean) As String
            Return If(valore, "Si", "No")
        End Function

        Private Shared Function Testo(valore As Double) As String
            Return valore.ToString("0.###", CultureInfo.InvariantCulture)
        End Function

    End Class

End Namespace
