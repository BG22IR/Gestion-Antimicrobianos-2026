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
                                             Revisar(f)
                                         Next
                                     End Sub
    End Sub

    Private Sub Revisar(raiz As Control)
        For Each c As Control In raiz.Controls
            Dim marca As Object = Nothing
            If Not listos.TryGetValue(c, marca) Then
                listos.Add(c, True)
                ' Los botones transparentes ya tienen su propio dibujo redondeado
                If TypeOf c Is Button AndAlso c.BackColor <> Color.Transparent Then
                    AddHandler c.Paint, AddressOf PintarBoton
                    c.Invalidate()
                ElseIf TypeOf c Is GroupBox Then
                    AddHandler c.Paint, AddressOf PintarCaja
                    c.Invalidate()
                End If
            End If
            Revisar(c)
        Next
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
                Using borde As New Pen(Color.FromArgb(96, 165, 250), 2)
                    e.Graphics.DrawPath(borde, forma)
                End Using
            End If
        End Using

        Dim formato As TextFormatFlags = TextFormatFlags.VerticalCenter Or TextFormatFlags.WordBreak
        Dim texto As Rectangle = b.ClientRectangle
        If b.TextAlign = ContentAlignment.MiddleLeft Then
            texto.X += b.Padding.Left
            texto.Width -= b.Padding.Left
        Else
            formato = formato Or TextFormatFlags.HorizontalCenter
        End If
        TextRenderer.DrawText(e.Graphics, b.Text, b.Font, texto, b.ForeColor, formato)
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
