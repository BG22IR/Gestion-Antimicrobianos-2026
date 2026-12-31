' Mes y año en listas: todos capturan la caducidad igual (ENE 27)
Public Class SelectorCaducidad
    Inherits TableLayoutPanel

    Private ReadOnly mes As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Dock = DockStyle.Fill}
    Private ReadOnly anio As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Dock = DockStyle.Fill}

    Public Sub New(destino As TextBox)
        ColumnCount = 2
        Height = 34
        Margin = Padding.Empty
        ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        mes.Items.AddRange(ReglasCaducidad.Meses)
        For a As Integer = Date.Today.Year To Date.Today.Year + 12
            anio.Items.Add(a)
        Next
        Controls.Add(mes, 0, 0)
        Controls.Add(anio, 1, 0)

        Dim escribir As EventHandler =
            Sub(s, e)
                If mes.SelectedIndex < 0 OrElse anio.SelectedIndex < 0 Then Return
                destino.Text = ReglasCaducidad.Texto(New Date(CInt(anio.SelectedItem), mes.SelectedIndex + 1, 1))
            End Sub
        AddHandler mes.SelectedIndexChanged, escribir
        AddHandler anio.SelectedIndexChanged, escribir
        ' Al limpiar el formulario también se limpian las listas
        AddHandler destino.TextChanged,
            Sub(s, e)
                If destino.Text <> "" Then Return
                mes.SelectedIndex = -1
                anio.SelectedIndex = -1
            End Sub
    End Sub
End Class
