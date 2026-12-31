Imports System.Drawing.Drawing2D
Imports System.Drawing.Text

' Detalles visuales: tipografía, campos redondeados y barra de título del color del menú.
Public Module AspectoSuave
    Private Declare Function DwmSetWindowAttribute Lib "dwmapi.dll" (ventana As IntPtr, atributo As Integer, ByRef valor As Integer, tamano As Integer) As Integer

    ' Segoe UI Variable (Windows 11) se lee mejor; en Windows 10 se queda Segoe UI
    Private ReadOnly Familia As String =
        If(New InstalledFontCollection().Families.Any(Function(f) f.Name = "Segoe UI Variable Text"), "Segoe UI Variable Text", "Segoe UI")

    Public Sub Tipografia(c As Control)
        If c.Font.Name = "Segoe UI" AndAlso Familia <> "Segoe UI" Then c.Font = New Font(Familia, c.Font.Size, c.Font.Style)
    End Sub

    ' Windows 11 redondea suave; en Windows 10 se recorta la ventana
    Public Sub EsquinasRedondas(f As Form)
        Dim redondo As Integer = 2
        If DwmSetWindowAttribute(f.Handle, 33, redondo, 4) = 0 Then Return
        Using ruta As New GraphicsPath()
            Dim d As Integer = f.LogicalToDeviceUnits(24)
            ruta.AddArc(0, 0, d, d, 180, 90)
            ruta.AddArc(f.Width - d, 0, d, d, 270, 90)
            ruta.AddArc(f.Width - d, f.Height - d, d, d, 0, 90)
            ruta.AddArc(0, f.Height - d, d, d, 90, 90)
            ruta.CloseFigure()
            f.Region = New Region(ruta)
        End Using
    End Sub

    Public Sub BarraDeTitulo(f As Form)
        ' El mismo icono del programa en todas las ventanas
        Try
            f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
        Catch
        End Try
        ' Colores en formato &HBBGGRR. En Windows 10 la llamada no tiene efecto
        Dim fondo As Integer = Tema.Oscuro.R Or (CInt(Tema.Oscuro.G) << 8) Or (CInt(Tema.Oscuro.B) << 16)
        Dim letra As Integer = &HFFFFFF
        DwmSetWindowAttribute(f.Handle, 35, fondo, 4)
        DwmSetWindowAttribute(f.Handle, 36, letra, 4)
    End Sub

    ' Envuelve un campo de texto en un marco redondeado que se ilumina al usarlo
    Public Function CampoRedondeado(caja As TextBox) As Panel
        caja.BorderStyle = BorderStyle.None
        Dim marco As New Panel With {.Height = caja.PreferredHeight + 16, .Dock = DockStyle.Fill, .Margin = New Padding(3)}
        caja.Anchor = AnchorStyles.Left Or AnchorStyles.Right
        caja.Location = New Point(10, 8)
        caja.Width = marco.Width - 20
        marco.Controls.Add(caja)
        Aspecto.SinParpadeo(marco)

        AddHandler marco.Paint,
            Sub(s, e)
                Dim fondo As Color = If(caja.ReadOnly, Color.FromArgb(241, 245, 249), Color.White)
                If caja.BackColor <> fondo Then caja.BackColor = fondo
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                Dim r As New Rectangle(1, 1, marco.Width - 3, marco.Height - 3)
                Using ruta As New GraphicsPath(), relleno As New SolidBrush(fondo),
                      borde As New Pen(If(caja.Focused, Tema.Claro, Color.FromArgb(209, 213, 219)), If(caja.Focused, 2.0F, 1.0F))
                    ruta.AddArc(r.Left, r.Top, 16, 16, 180, 90)
                    ruta.AddArc(r.Right - 16, r.Top, 16, 16, 270, 90)
                    ruta.AddArc(r.Right - 16, r.Bottom - 16, 16, 16, 0, 90)
                    ruta.AddArc(r.Left, r.Bottom - 16, 16, 16, 90, 90)
                    ruta.CloseFigure()
                    e.Graphics.FillPath(relleno, ruta)
                    e.Graphics.DrawPath(borde, ruta)
                End Using
            End Sub
        AddHandler caja.Enter, Sub(s, e) marco.Invalidate()
        AddHandler caja.Leave, Sub(s, e) marco.Invalidate()
        AddHandler caja.ReadOnlyChanged, Sub(s, e) marco.Invalidate()
        AddHandler marco.Resize, Sub(s, e) marco.Invalidate()
        AddHandler marco.Click, Sub(s, e) caja.Focus()
        Return marco
    End Function
End Module
