Imports System.Diagnostics
Imports System.Drawing.Drawing2D
Imports System.Runtime.CompilerServices

' Animaciones al ritmo del monitor y esquinas redondeadas en todo el programa.
Public Module Aspecto
    Private Declare Function DwmFlush Lib "dwmapi.dll" () As Integer
    Private ReadOnly listos As New ConditionalWeakTable(Of Control, Object)
    Private activo As Boolean

    ' Llama a "paso" una vez por cada cuadro del monitor (60 Hz, 144 Hz...), de 0 a 1.
    ' La duración es la misma en cualquier equipo.
    Public Sub Animar(milisegundos As Integer, paso As Action(Of Double))
        Dim reloj As Stopwatch = Stopwatch.StartNew()
        Dim t As Double = 0
        While t < 1
            t = Math.Min(1.0, reloj.Elapsed.TotalMilliseconds / milisegundos)
            paso(1 - Math.Pow(1 - t, 3))   ' arranca rápido y frena suave
            If DwmFlush() <> 0 Then Threading.Thread.Sleep(8)
        End While
    End Sub

    Public Sub Activar()
        If activo Then Return
        activo = True
        AddHandler Application.Idle, Sub(s, e)
                                         For Each f As Form In Application.OpenForms
                                             Dim marca As Object = Nothing
                                             If Not listos.TryGetValue(f, marca) Then
                                                 listos.Add(f, True)
                                                 AspectoSuave.BarraDeTitulo(f)
                                             End If
                                             Revisar(f)
                                         Next
                                     End Sub
    End Sub

    ' Redondea antes de que la pantalla se dibuje por primera vez
    Public Sub Preparar(raiz As Control)
        Revisar(raiz)
    End Sub

    Private Sub Revisar(raiz As Control)
        For Each c As Control In raiz.Controls
            Dim marca As Object = Nothing
            If Not listos.TryGetValue(c, marca) Then
                listos.Add(c, True)
                SinParpadeo(c)
                AspectoSuave.Tipografia(c)
                ' Los botones transparentes ya tienen su propio dibujo redondeado
                If TypeOf c Is Button AndAlso c.BackColor <> Color.Transparent Then
                    AddHandler c.Paint, AddressOf PintarBoton
                    c.Invalidate()
                ElseIf TypeOf c Is DataGridView Then
                    Dim tabla = DirectCast(c, DataGridView)
                    tabla.CellBorderStyle = DataGridViewCellBorderStyle.None
                    tabla.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
                    tabla.BorderStyle = BorderStyle.None
                    EstiloTablas.Aplicar(tabla)
                    AddHandler tabla.RowPostPaint, AddressOf PintarSeparador
                    tabla.Invalidate()
                ElseIf TypeOf c Is GroupBox Then
                    AddHandler c.Paint, AddressOf PintarCaja
                    c.Invalidate()
                End If
            End If
            Revisar(c)
        Next
    End Sub

    Public Sub SinParpadeo(c As Control)
        If TypeOf c Is Panel OrElse TypeOf c Is GroupBox OrElse TypeOf c Is DataGridView OrElse
           TypeOf c Is Label OrElse TypeOf c Is PictureBox Then
            GetType(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic).SetValue(c, True)
        End If
    End Sub

    Private Function Fondo(c As Control) As Color
        Dim p As Control = c.Parent
        While p IsNot Nothing
            If p.BackColor.A = 255 Then Return p.BackColor
            p = p.Parent
        End While
        Return Color.White
    End Function

    Private Function Redondo(r As Rectangle, radio As Integer) As GraphicsPath
        Dim d As Integer = Math.Max(2, Math.Min(radio * 2, Math.Min(r.Width, r.Height)))
        Dim g As New GraphicsPath()
        g.AddArc(r.Left, r.Top, d, d, 180, 90)
        g.AddArc(r.Right - d, r.Top, d, d, 270, 90)
        g.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
        g.AddArc(r.Left, r.Bottom - d, d, d, 90, 90)
        g.CloseFigure()
        Return g
    End Function

    Private Sub PintarBoton(sender As Object, e As PaintEventArgs)
        Dim b As Button = DirectCast(sender, Button)
        If b.BackColor = Color.Transparent Then Return

        Dim color1 As Color = b.BackColor
        If Not b.Enabled Then
            color1 = Color.FromArgb(203, 213, 225)
        ElseIf b.ClientRectangle.Contains(b.PointToClient(Cursor.Position)) Then
            color1 = If(color1.GetBrightness() > 0.5F, ControlPaint.Dark(color1, 0.02F), ControlPaint.Light(color1, 0.3F))
        End If

        e.Graphics.Clear(Fondo(b))
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
        Dim area As New Rectangle(1, 1, b.Width - 3, b.Height - 3)
        Using forma = Redondo(area, b.LogicalToDeviceUnits(10)), relleno As New SolidBrush(color1)
            e.Graphics.FillPath(relleno, forma)
            If b.Focused Then
                Using borde As New Pen(Tema.Claro, 2)
                    e.Graphics.DrawPath(borde, forma)
                End Using
            End If
        End Using

        DibujarContenido(e.Graphics, b, b.ForeColor)
    End Sub

    Private ReadOnly fuenteIconos As New Font("Segoe MDL2 Assets", 11.0F)

    Private Function Icono(texto As String) As String
        Dim reglas = {("Regresar", &HE72B), ("Cerrar sesión", &HE7E8), ("Aviso", &HE723), ("Inicio", &HE80F), ("Importa", &HE896), ("Exportar", &HE898), ("Registrar", &HE710),
                      ("Entradas", &HE896), ("Salidas", &HE898), ("Médicos", &HE95E), ("Proveedores", &HE804),
                      ("Inventario", &HE7B8), ("Configuración", &HE713), ("Reportes", &HE749), ("Imprimir", &HE749),
                      ("AWaRe", &HE9D2), ("Usuarios", &HE716), ("Guardar", &HE74E), ("Restaurar", &HE72C),
                      ("Respaldo", &HE8B7), ("Actualizar", &HE72C), ("Eliminar", &HE74D), ("Nuevo", &HE710),
                      ("Activar", &HE73E), ("Copiar", &HE8C8), ("Pegar", &HE77F)}
        If texto = "Informe AWaRe" Then Return ChrW(&HE749)
        For Each regla In reglas
            ' La primera regla que coincide gana
            If texto.IndexOf(regla.Item1, StringComparison.OrdinalIgnoreCase) >= 0 Then Return ChrW(regla.Item2)
        Next
        Return ""
    End Function

    ' Quita los emojis (Windows los mostraba como cuadros) y dibuja icono + texto
    Public Sub DibujarContenido(g As Graphics, b As Button, colorTexto As Color)
        Dim inicio As Integer = 0
        While inicio < b.Text.Length AndAlso Not Char.IsLetterOrDigit(b.Text(inicio))
            inicio += 1
        End While
        Dim texto As String = b.Text.Substring(inicio)
        Dim glifo As String = If(texto.StartsWith("Imprimir"), ChrW(&HE749).ToString(), Icono(texto))

        Dim sinMargen As TextFormatFlags = TextFormatFlags.NoPadding Or TextFormatFlags.SingleLine
        Dim anchoIcono As Integer = If(glifo = "", 0, b.LogicalToDeviceUnits(28))
        Dim anchoTexto As Integer = TextRenderer.MeasureText(g, texto, b.Font, Size.Empty, sinMargen).Width
        Dim x As Integer = If(b.TextAlign = ContentAlignment.MiddleLeft,
                              b.Padding.Left,
                              Math.Max(4, (b.Width - anchoIcono - anchoTexto) \ 2))

        Dim formato As TextFormatFlags = sinMargen Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis
        If glifo <> "" Then
            TextRenderer.DrawText(g, glifo, fuenteIconos, New Rectangle(x, 0, anchoIcono, b.Height), colorTexto, formato)
        End If
        TextRenderer.DrawText(g, texto, b.Font, New Rectangle(x + anchoIcono, 0, Math.Max(1, b.Width - x - anchoIcono - 2), b.Height), colorTexto, formato)
    End Sub

    ' Aviso breve que desaparece solo (los errores siguen usando ventanas)
    Public Sub Aviso(origen As Control, mensaje As String)
        Dim ventana As Control = If(origen.TopLevelControl, origen)
        Dim nota As New Label With {.Text = "✓  " & mensaje, .AutoSize = True, .Padding = New Padding(18, 12, 18, 12),
                                    .BackColor = Color.FromArgb(6, 95, 70), .ForeColor = Color.White,
                                    .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold)}
        ventana.Controls.Add(nota)
        nota.Location = New Point((ventana.ClientSize.Width - nota.PreferredWidth) \ 2,
                                  ventana.ClientSize.Height - nota.PreferredHeight - 90)
        nota.BringToFront()
        Dim espera As New Timer With {.Interval = 3000}
        AddHandler espera.Tick, Sub(s, e)
                                    espera.Stop()
                                    espera.Dispose()
                                    nota.Dispose()
                                End Sub
        espera.Start()
    End Sub

    ' Una sola línea tenue entre filas, igual a cualquier tamaño de ventana
    Private Sub PintarSeparador(sender As Object, e As DataGridViewRowPostPaintEventArgs)
        Dim tabla = DirectCast(sender, DataGridView)
        Using linea As New SolidBrush(Color.FromArgb(236, 239, 244))
            e.Graphics.FillRectangle(linea, tabla.LogicalToDeviceUnits(10), e.RowBounds.Bottom - 1,
                                     tabla.ClientSize.Width - tabla.LogicalToDeviceUnits(20), 1)
        End Using
    End Sub

    Private Sub PintarCaja(sender As Object, e As PaintEventArgs)
        Dim caja As GroupBox = DirectCast(sender, GroupBox)
        e.Graphics.Clear(Fondo(caja))
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
        Dim area As New Rectangle(0, 0, caja.Width - 1, caja.Height - 1)
        Using forma = Redondo(area, caja.LogicalToDeviceUnits(12)), relleno As New SolidBrush(caja.BackColor),
              borde As New Pen(Color.FromArgb(213, 221, 230))
            e.Graphics.FillPath(relleno, forma)
            e.Graphics.DrawPath(borde, forma)
        End Using
        TextRenderer.DrawText(e.Graphics, caja.Text, caja.Font, New Point(10, 2), caja.ForeColor)
    End Sub
End Module
