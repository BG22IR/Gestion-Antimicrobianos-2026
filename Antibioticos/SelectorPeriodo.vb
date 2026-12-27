' Un solo botón para elegir el año y uno o varios meses.
Public Class SelectorPeriodo
    Inherits Button

    Private Shared ReadOnly Nombres() As String = {"Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"}
    Private ReadOnly casillas(11) As CheckBox
    Private ReadOnly cmbAnio As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 100}
    Private ReadOnly menu As New ToolStripDropDown()
    Private valorAlAbrir As String = ""

    Public Event Cambiado As EventHandler

    Public Sub New()
        For a As Integer = 2024 To Date.Today.Year + 1
            cmbAnio.Items.Add(a)
        Next

        Dim panel As New TableLayoutPanel With {.ColumnCount = 3, .AutoSize = True, .Padding = New Padding(10),
                                                .BackColor = Color.White, .Font = New Font("Segoe UI", 10.0F)}
        panel.Controls.Add(Atajo("Este mes", Sub() Elegir(Date.Today.Year, Date.Today.Month)))
        panel.Controls.Add(Atajo("Mes anterior", Sub() Elegir(Date.Today.AddMonths(-1).Year, Date.Today.AddMonths(-1).Month)))
        panel.Controls.Add(Atajo("Todo el año", Sub() Marcar(Function(m) True)))
        panel.Controls.Add(New Label With {.Text = "Año:", .AutoSize = True, .Anchor = AnchorStyles.Right})
        panel.Controls.Add(cmbAnio)
        panel.SetColumnSpan(cmbAnio, 2)

        For i As Integer = 0 To 11
            Dim c As New CheckBox With {.Text = Nombres(i), .Appearance = Appearance.Button, .FlatStyle = FlatStyle.Flat,
                                        .TextAlign = ContentAlignment.MiddleCenter, .Size = New Size(110, 36)}
            c.FlatAppearance.CheckedBackColor = Color.FromArgb(11, 92, 171)
            AddHandler c.CheckedChanged, Sub(s, e) c.ForeColor = If(c.Checked, Color.White, Color.Black)
            casillas(i) = c
            panel.Controls.Add(c)
        Next

        Dim listo = Atajo("Listo", Sub() menu.Close())
        listo.Dock = DockStyle.Fill
        panel.Controls.Add(listo)
        panel.SetColumnSpan(listo, 3)

        menu.Padding = Padding.Empty
        menu.Items.Add(New ToolStripControlHost(panel) With {.Margin = Padding.Empty, .Padding = Padding.Empty})
        AddHandler menu.Closed, Sub(s, e) Actualizar()

        Elegir(Date.Today.Year, Date.Today.Month)
    End Sub

    Private Function Atajo(texto As String, accion As Action) As Button
        Dim b As New Button With {.Text = texto, .Size = New Size(110, 34), .FlatStyle = FlatStyle.Flat}
        AddHandler b.Click, Sub(s, e) accion()
        Return b
    End Function

    Private Sub Marcar(elegido As Func(Of Integer, Boolean))
        For i As Integer = 0 To 11
            casillas(i).Checked = elegido(i + 1)
        Next
    End Sub

    Private Sub Elegir(anio As Integer, mes As Integer)
        cmbAnio.SelectedItem = anio
        Marcar(Function(m) m = mes)
        Actualizar()
    End Sub

    Protected Overrides Sub OnClick(e As EventArgs)
        MyBase.OnClick(e)
        valorAlAbrir = Condicion("Fecha")
        menu.Show(Me, New Point(0, Height))
    End Sub

    Private Function Meses() As List(Of Integer)
        Return Enumerable.Range(1, 12).Where(Function(m) casillas(m - 1).Checked).ToList()
    End Function

    Private Sub Actualizar()
        If Meses().Count = 0 Then casillas(Date.Today.Month - 1).Checked = True
        Text = Descripcion & "  ▾"
        Invalidate()
        If menu.Visible = False AndAlso valorAlAbrir <> "" AndAlso valorAlAbrir <> Condicion("Fecha") Then
            valorAlAbrir = ""
            RaiseEvent Cambiado(Me, EventArgs.Empty)
        End If
    End Sub

    Public ReadOnly Property Descripcion As String
        Get
            Dim m = Meses()
            If m.Count = 12 Then Return "Todo el año " & cmbAnio.Text
            If m.Count = 1 Then Return Nombres(m(0) - 1) & " " & cmbAnio.Text
            Return String.Join(", ", m.Select(Function(x) Nombres(x - 1).Substring(0, 3))) & " " & cmbAnio.Text
        End Get
    End Property

    ' Condición SQL para los meses elegidos (solo contiene números)
    Public Function Condicion(campo As String) As String
        Dim anio As Integer = CInt(cmbAnio.SelectedItem)
        Return "(" & String.Join(" OR ", Meses().Select(Function(m) $"{campo} LIKE '%/{m:00}/{anio}%'")) & ")"
    End Function
End Class
