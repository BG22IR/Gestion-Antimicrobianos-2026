Imports System.IO

' Color de acento del programa. Todos los tonos salen de un solo color base.
Public Module Tema
    Public ReadOnly Opciones As (Nombre As String, Base As Color)() = {
        ("Azul", Color.FromArgb(11, 92, 171)), ("Índigo", Color.FromArgb(67, 73, 170)),
        ("Morado", Color.FromArgb(109, 66, 160)), ("Turquesa", Color.FromArgb(13, 116, 128)),
        ("Verde", Color.FromArgb(34, 113, 74)), ("Vino", Color.FromArgb(143, 43, 77)),
        ("Terracota", Color.FromArgb(166, 75, 42)), ("Grafito", Color.FromArgb(71, 85, 105))}

    Private ReadOnly Property Archivo As String
        Get
            Return Path.Combine(ConfigDB.RutaCarpetaApp, "tema.txt")
        End Get
    End Property

    Public ReadOnly Principal As Color = Legible(Leer())
    Public ReadOnly Oscuro As Color = Mezclar(Principal, Color.Black, 0.36)
    Public ReadOnly Presionado As Color = Mezclar(Principal, Color.Black, 0.18)
    Public ReadOnly Claro As Color = Mezclar(Principal, Color.White, 0.35)
    Public ReadOnly Seleccion As Color = Mezclar(Principal, Color.White, 0.74)

    Private Function Leer() As Color
        Try
            If File.Exists(Archivo) Then Return Color.FromArgb(Integer.Parse(File.ReadAllText(Archivo)))
        Catch
        End Try
        Return Color.FromArgb(11, 92, 171)
    End Function

    Public Sub Guardar(base As Color)
        File.WriteAllText(Archivo, base.ToArgb().ToString())
    End Sub

    Private Function Mezclar(a As Color, b As Color, parte As Double) As Color
        Return Color.FromArgb(CInt(a.R + (CInt(b.R) - a.R) * parte), CInt(a.G + (CInt(b.G) - a.G) * parte), CInt(a.B + (CInt(b.B) - a.B) * parte))
    End Function

    ' Oscurece el color hasta que el texto blanco se lea bien encima
    Public Function Legible(c As Color) As Color
        Dim canal = Function(v As Byte) If(v / 255.0 <= 0.04045, v / 255.0 / 12.92, Math.Pow((v / 255.0 + 0.055) / 1.055, 2.4))
        While 1.05 / (0.2126 * canal(c.R) + 0.7152 * canal(c.G) + 0.0722 * canal(c.B) + 0.05) < 4.8
            c = Mezclar(c, Color.Black, 0.06)
        End While
        Return c
    End Function

    ' Tono de color más presente en el logo (ignora blanco, negro y grises)
    Public Function DelLogo(ruta As String) As Color?
        Using flujo As New MemoryStream(File.ReadAllBytes(ruta)), imagen = Image.FromStream(flujo), muestra As New Bitmap(imagen, New Size(80, 80))
            Dim peso(17) As Double
            Dim r(17), g(17), b(17) As Double
            For x As Integer = 0 To 79
                For y As Integer = 0 To 79
                    Dim p = muestra.GetPixel(x, y)
                    If p.A < 200 OrElse p.GetSaturation() < 0.25F OrElse p.GetBrightness() < 0.12F OrElse p.GetBrightness() > 0.85F Then Continue For
                    Dim i = CInt(Math.Floor(p.GetHue() / 20)) Mod 18
                    Dim s As Double = p.GetSaturation()
                    peso(i) += s
                    r(i) += p.R * s
                    g(i) += p.G * s
                    b(i) += p.B * s
                Next
            Next
            Dim mayor = Array.IndexOf(peso, peso.Max())
            If peso(mayor) = 0 Then Return Nothing
            Return Color.FromArgb(CInt(r(mayor) / peso(mayor)), CInt(g(mayor) / peso(mayor)), CInt(b(mayor) / peso(mayor)))
        End Using
    End Function

    Private Sub Aplicar(base As Color)
        Guardar(base)
        If MessageBox.Show("El color se aplica al reiniciar el programa. ¿Reiniciar ahora?", "Color del programa",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then Application.Restart()
    End Sub

    ' Selector rápido para la pantalla de Configuración
    Public Function Selector(rutaLogo As Func(Of String)) As Control
        Dim panel As New FlowLayoutPanel With {.Size = New Size(400, 130), .BackColor = Color.White}
        Dim titulo As New Label With {.Text = "Color del programa:", .AutoSize = True, .Margin = New Padding(0, 4, 0, 4)}
        panel.Controls.Add(titulo)
        panel.SetFlowBreak(titulo, True)
        Dim ayuda As New ToolTip()
        For Each opcion In Opciones
            Dim muestra As New Panel With {.Size = New Size(34, 34), .Margin = New Padding(4), .BackColor = opcion.Base, .Cursor = Cursors.Hand}
            Using circulo As New Drawing2D.GraphicsPath()
                circulo.AddEllipse(0, 0, 34, 34)
                muestra.Region = New Region(circulo)
            End Using
            ayuda.SetToolTip(muestra, opcion.Nombre)
            Dim elegido = opcion.Base
            AddHandler muestra.Click, Sub(s, e) Aplicar(elegido)
            panel.Controls.Add(muestra)
            If opcion.Nombre = "Grafito" Then panel.SetFlowBreak(muestra, True)
        Next
        Dim deLogo As New Button With {.Text = "Usar el color de mi logo", .Size = New Size(250, 36), .FlatStyle = FlatStyle.Flat,
                                       .BackColor = Principal, .ForeColor = Color.White, .Margin = New Padding(4, 8, 0, 0)}
        AddHandler deLogo.Click, Sub(s, e)
                                     Try
                                         Dim color1 As Color? = If(File.Exists(rutaLogo()), DelLogo(rutaLogo()), Nothing)
                                         If color1.HasValue Then
                                             Aplicar(color1.Value)
                                         Else
                                             MessageBox.Show("Carga y guarda primero un logo que tenga color.", "Color del programa")
                                         End If
                                     Catch ex As Exception
                                         MessageBox.Show("No se pudo leer el logo: " & ex.Message, "Color del programa")
                                     End Try
                                 End Sub
        panel.Controls.Add(deLogo)
        Return panel
    End Function
End Module
