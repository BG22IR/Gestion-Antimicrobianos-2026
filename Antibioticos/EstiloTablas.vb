Imports System.Drawing.Drawing2D

' Aspecto común de todas las tablas, igual al diseño de la versión de prueba.
Public Module EstiloTablas
    Private ReadOnly Fondo As Color = Color.FromArgb(244, 246, 249)

    Public Sub Aplicar(t As DataGridView)
        Dim encabezado As Color = Color.FromArgb(248, 250, 252)
        Dim gris As Color = Color.FromArgb(71, 85, 105)
        Dim texto As Color = Color.FromArgb(15, 23, 42)

        t.BorderStyle = BorderStyle.None
        t.BackgroundColor = Color.White
        t.RowHeadersVisible = False
        t.AllowUserToResizeRows = False
        t.EnableHeadersVisualStyles = False
        t.CellBorderStyle = DataGridViewCellBorderStyle.None
        t.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        t.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        t.ColumnHeadersHeight = t.LogicalToDeviceUnits(42)

        With t.ColumnHeadersDefaultCellStyle
            .BackColor = encabezado
            .SelectionBackColor = encabezado
            .ForeColor = gris
            .SelectionForeColor = gris
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold)
            .Padding = New Padding(8, 0, 8, 0)
            .WrapMode = DataGridViewTriState.False
        End With
        With t.DefaultCellStyle
            .BackColor = Color.White
            .ForeColor = texto
            .Font = New Font("Segoe UI", 9.75F)
            .SelectionBackColor = Color.FromArgb(219, 234, 254)
            .SelectionForeColor = texto
            .Padding = New Padding(8, 0, 8, 0)
        End With
        t.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253)
        t.RowTemplate.Height = t.LogicalToDeviceUnits(42)
        For Each fila As DataGridViewRow In t.Rows
            fila.Height = t.RowTemplate.Height
        Next
    End Sub

    ' Totales del inventario completo, por clasificación AWaRe
    Public Sub Resumen(t As DataGridView)
        Dim marco As Control = t.Parent?.Parent
        If marco Is Nothing Then Return
        For Each previo As Control In marco.Controls.Find("resumen", False)
            previo.Dispose()
        Next
        If Not t.Columns.Contains("ExistenciaActual") OrElse Not t.Columns.Contains("AWARE") Then Return

        Dim nombres = {"Total en existencia", "Acceso", "Vigilancia", "Reserva", "Sin clasificar"}
        Dim colores = {Color.FromArgb(11, 92, 171), Color.FromArgb(21, 128, 61), Color.FromArgb(180, 83, 9), Color.FromArgb(185, 28, 28), Color.FromArgb(71, 85, 105)}
        Dim piezas(4) As Double
        Dim productos(4) As Integer
        For Each fila As DataGridViewRow In t.Rows
            If fila.IsNewRow Then Continue For
            Dim grupo As String = Convert.ToString(fila.Cells("AWARE").Value).Trim().ToUpper()
            Dim i As Integer = If(grupo.StartsWith("ACCE"), 1, If(grupo.StartsWith("VIGI"), 2, If(grupo.StartsWith("RESE"), 3, 4)))
            Dim cantidad As Double = 0
            Double.TryParse(Convert.ToString(fila.Cells("ExistenciaActual").Value), cantidad)
            For Each j In {0, i}
                piezas(j) += cantidad
                productos(j) += 1
            Next
        Next

        Dim barra As New TableLayoutPanel With {.Name = "resumen", .Dock = DockStyle.Top, .Height = t.LogicalToDeviceUnits(78),
                                                .ColumnCount = 5, .BackColor = Fondo}
        For i As Integer = 0 To 4
            barra.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 20))
            Dim caja As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0, 0, 8, 8), .Padding = New Padding(10, 4, 4, 4)}
            caja.Controls.Add(New Label With {.Dock = DockStyle.Bottom, .Height = t.LogicalToDeviceUnits(18), .ForeColor = Color.DimGray,
                                              .Font = New Font("Segoe UI", 8.5F), .Text = $"{productos(i)} producto(s)"})
            caja.Controls.Add(New Label With {.Dock = DockStyle.Fill, .ForeColor = colores(i), .TextAlign = ContentAlignment.MiddleLeft,
                                              .Font = New Font("Segoe UI", 13.0F, FontStyle.Bold), .Text = $"{piezas(i):N0} pzas"})
            caja.Controls.Add(New Label With {.Dock = DockStyle.Top, .Height = t.LogicalToDeviceUnits(18), .ForeColor = Color.DimGray,
                                              .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .Text = nombres(i)})
            barra.Controls.Add(caja, i, 0)
        Next
        marco.Controls.Add(barra)
    End Sub

    ' Tarjeta blanca redondeada que rodea la tabla
    Public Function Tarjeta(t As DataGridView) As Panel
        Dim marco As New Panel With {.Dock = DockStyle.Fill, .BackColor = Fondo, .Padding = New Padding(16, 10, 16, 16)}
        Dim hoja As New Panel With {.Dock = DockStyle.Fill, .BackColor = Fondo, .Padding = New Padding(8)}
        AddHandler hoja.Paint,
            Sub(s, e)
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                Dim d As Integer = hoja.LogicalToDeviceUnits(26)
                Dim r As New Rectangle(0, 0, hoja.Width - 1, hoja.Height - 1)
                Using ruta As New GraphicsPath(), blanco As New SolidBrush(Color.White), borde As New Pen(Color.FromArgb(226, 232, 240))
                    ruta.AddArc(r.Left, r.Top, d, d, 180, 90)
                    ruta.AddArc(r.Right - d, r.Top, d, d, 270, 90)
                    ruta.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
                    ruta.AddArc(r.Left, r.Bottom - d, d, d, 90, 90)
                    ruta.CloseFigure()
                    e.Graphics.FillPath(blanco, ruta)
                    e.Graphics.DrawPath(borde, ruta)
                End Using
            End Sub
        AddHandler hoja.Resize, Sub(s, e) hoja.Invalidate()
        t.Dock = DockStyle.Fill
        hoja.Controls.Add(t)
        marco.Controls.Add(hoja)
        Return marco
    End Function
End Module
