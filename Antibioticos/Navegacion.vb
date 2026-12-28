' Abre ventanas dentro de la principal, con deslizamiento horizontal y botón Regresar.
Public Module Navegacion
    Private ReadOnly Azul As Color = Color.FromArgb(11, 92, 171)
    Private pagina As Panel
    Private alCerrar As Action
    Private conDeslizamiento As Boolean

    Public Sub Abrir(destino As Control, ventana As Form, titulo As String, volver As Action,
                     Optional deslizante As Boolean = True)
        Cerrar()
        alCerrar = volver
        conDeslizamiento = deslizante

        pagina = New Panel With {.BackColor = Color.FromArgb(244, 246, 249),
                                 .Bounds = New Rectangle(destino.ClientSize.Width, 0, destino.ClientSize.Width, destino.ClientSize.Height)}
        Dim barra As New Panel With {.Dock = DockStyle.Top, .Height = 60, .BackColor = Color.White}
        Dim btnVolver As New Button With {.Text = "← Regresar", .Location = New Point(12, 12), .Size = New Size(120, 36)}
        ' BeginInvoke: primero termina el clic y después se cierra la página
        AddHandler btnVolver.Click, Sub() destino.BeginInvoke(New Action(AddressOf Salir))
        Dim etiqueta As New Label With {.Text = titulo, .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft,
                                        .Font = New Font("Segoe UI", 15.0F, FontStyle.Bold), .Padding = New Padding(150, 0, 0, 0)}
        barra.Controls.Add(btnVolver)
        barra.Controls.Add(etiqueta)

        Dim cuerpo As New Panel With {.Dock = DockStyle.Fill}
        pagina.Controls.Add(cuerpo)
        pagina.Controls.Add(barra)
        destino.Controls.Add(pagina)
        pagina.BringToFront()

        ventana.TopLevel = False
        cuerpo.Controls.Add(ventana)
        ventana.Show()
        ventana.FormBorderStyle = FormBorderStyle.None
        ventana.AutoScroll = True
        ventana.Dock = DockStyle.Fill
        Estilizar(pagina)
        Aspecto.Preparar(pagina)
        If conDeslizamiento Then Deslizar(0) Else pagina.Left = 0
        pagina.Dock = DockStyle.Fill
    End Sub

    ' Se mueve una sola imagen de la página, no cada control: menos cortes
    Private Sub Deslizar(meta As Integer)
        Dim hoja As Panel = pagina
        Dim destino As Control = hoja.Parent
        Dim inicio As Integer = hoja.Left
        hoja.PerformLayout()
        Using foto As New Bitmap(hoja.Width, hoja.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)
            hoja.DrawToBitmap(foto, New Rectangle(Point.Empty, hoja.Size))
            Using cuadro As New PictureBox With {.Image = foto, .Bounds = New Rectangle(inicio, 0, hoja.Width, hoja.Height)}
                destino.Controls.Add(cuadro)
                cuadro.BringToFront()
                hoja.Left = destino.ClientSize.Width
                Animar(180, Sub(t)
                                cuadro.Left = inicio + CInt((meta - inicio) * t)
                                destino.Update()
                                cuadro.Update()
                            End Sub)
                hoja.Left = meta
                hoja.Update()
            End Using
        End Using
    End Sub

    Private Sub Salir()
        If pagina Is Nothing Then Return
        pagina.Dock = DockStyle.None
        If conDeslizamiento Then Deslizar(pagina.Parent.ClientSize.Width)
        Dim accion As Action = alCerrar
        Cerrar()
        accion?.Invoke()
    End Sub

    ' Cierra de inmediato (al cambiar de sección en el menú)
    Public Sub Cerrar()
        If pagina Is Nothing Then Return
        pagina.Dispose()
        pagina = Nothing
    End Sub

    ' Mismos colores y botones en todas las ventanas
    Private Sub Estilizar(raiz As Control)
        For Each c As Control In raiz.Controls
            If TypeOf c Is Form Then c.BackColor = Color.FromArgb(244, 246, 249)
            If TypeOf c Is GroupBox Then
                c.BackColor = Color.White
                c.ForeColor = Color.FromArgb(20, 35, 58)
            End If
            If TypeOf c Is Button Then
                Dim b As Button = DirectCast(c, Button)
                b.FlatStyle = FlatStyle.Flat
                b.FlatAppearance.BorderSize = 0
                b.BackColor = If(b.Text.Contains("Eliminar"), Color.FromArgb(180, 35, 24), Azul)
                b.ForeColor = Color.White
                b.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)
                b.Cursor = Cursors.Hand
            End If
            If TypeOf c Is DataGridView Then
                Dim tabla As DataGridView = DirectCast(c, DataGridView)
                tabla.EnableHeadersVisualStyles = False
                tabla.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(229, 236, 246)
                tabla.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(17, 24, 39)
                tabla.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(17, 24, 39)
                tabla.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)
                tabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(229, 236, 246)
                tabla.DefaultCellStyle.SelectionBackColor = Color.FromArgb(191, 219, 254)
                tabla.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42)
            End If
            Estilizar(c)
        Next
    End Sub
End Module
