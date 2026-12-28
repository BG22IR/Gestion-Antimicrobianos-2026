' Acomoda las ventanas de captura para que se ajusten a cualquier resolución.
' Reutiliza los mismos controles del diseñador, así que sus eventos siguen funcionando.
Public Module DisenoCaptura

    Public Function Campo(texto As String, ctl As Control) As Tuple(Of String, Control)
        Return Tuple.Create(texto, ctl)
    End Function

    Public Function Grupo(titulo As String, ParamArray campos() As Tuple(Of String, Control)) As GroupBox
        Dim tabla As New TableLayoutPanel With {.ColumnCount = 4, .Dock = DockStyle.Fill, .AutoSize = True}
        For i As Integer = 1 To 4
            tabla.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25))
        Next

        For Each c In campos
            Dim celda As New TableLayoutPanel With {.ColumnCount = 1, .Dock = DockStyle.Fill, .AutoSize = True, .Margin = New Padding(4)}
            celda.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            celda.Controls.Add(New Label With {.Text = c.Item1, .AutoSize = True})
            Dim ctl As Control = c.Item2
            ctl.Dock = DockStyle.None
            ctl.MinimumSize = Size.Empty
            ctl.MaximumSize = Size.Empty
            ctl.Font = New Font("Segoe UI", 10.0F)
            ctl.Anchor = AnchorStyles.Left Or AnchorStyles.Right
            If TypeOf ctl Is TextBox Then
                celda.Controls.Add(AspectoSuave.CampoRedondeado(DirectCast(ctl, TextBox)))
            Else
                celda.Controls.Add(ctl)
            End If
            tabla.Controls.Add(celda)
        Next

        Dim caja As New GroupBox With {.Text = titulo, .Dock = DockStyle.Fill, .AutoSize = True,
                                       .Padding = New Padding(8), .Margin = New Padding(0, 0, 0, 8)}
        caja.Controls.Add(tabla)
        Return caja
    End Function

    Public Sub Armar(frm As Form, grupos As GroupBox(), botones As Button())
        frm.SuspendLayout()
        frm.Controls.Clear()
        frm.AutoSize = False
        frm.MinimumSize = Size.Empty
        frm.MaximumSize = Size.Empty
        frm.Font = New Font("Segoe UI", 10.5F)
        frm.ForeColor = Color.FromArgb(55, 65, 81)
        frm.FormBorderStyle = FormBorderStyle.Sizable
        frm.MaximizeBox = True

        Dim contenido As New TableLayoutPanel With {.ColumnCount = 1, .Dock = DockStyle.Top, .AutoSize = True}
        contenido.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        contenido.Controls.AddRange(grupos)

        ' Los botones quedan siempre visibles en la parte de abajo
        Dim barra As New FlowLayoutPanel With {.Dock = DockStyle.Bottom, .AutoSize = True,
                                               .FlowDirection = FlowDirection.RightToLeft, .Padding = New Padding(10), .BackColor = Color.White}
        For Each b In botones
            b.Dock = DockStyle.None
            b.Anchor = AnchorStyles.None
            b.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)
            b.AutoSize = True
            b.MinimumSize = New Size(150, 38)
            b.MaximumSize = Size.Empty
            b.MinimumSize = New Size(Math.Max(150, TextRenderer.MeasureText(b.Text, b.Font).Width + 60), 38)
            barra.Controls.Add(b)
        Next

        Dim cuerpo As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .Padding = New Padding(12)}
        cuerpo.Controls.Add(contenido)
        frm.Controls.Add(cuerpo)
        frm.Controls.Add(barra)

        ' Nunca más grande que la pantalla; si no cabe, aparece la barra de desplazamiento
        Dim area As Rectangle = Screen.FromControl(frm).WorkingArea
        frm.Size = New Size(Math.Min(1000, area.Width - 40), Math.Min(760, area.Height - 40))
        frm.Location = New Point(area.Left + (area.Width - frm.Width) \ 2, area.Top + (area.Height - frm.Height) \ 2)
        frm.ResumeLayout(True)
    End Sub

    ' Avisa qué datos obligatorios faltan y lleva el cursor al primero
    Public Function Completos(ParamArray campos() As Tuple(Of String, Control)) As Boolean
        Dim faltan = campos.Where(Function(c) String.IsNullOrWhiteSpace(c.Item2.Text)).ToList()
        If faltan.Count = 0 Then Return True
        MessageBox.Show("Faltan datos obligatorios:" & vbCrLf & String.Join(vbCrLf, faltan.Select(Function(c) "• " & c.Item1)),
                        "Datos incompletos", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        faltan(0).Item2.Focus()
        Return False
    End Function
End Module
