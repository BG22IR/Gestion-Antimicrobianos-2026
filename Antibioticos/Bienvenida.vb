Imports System.Data.SQLite
Imports System.Drawing.Drawing2D
Imports System.IO

' Imagen de marca para el inicio de sesión y la pantalla de arranque.
Public Module Bienvenida
    Public Sub LeerMarca(ByRef nombre As String, ByRef logo As Image)
        nombre = "Gestión de Antimicrobianos"
        logo = Nothing
        Try
            Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
                con.Open()
                Using cmd As New SQLiteCommand("SELECT NombreFarmacia, RutaLogo FROM Configuracion WHERE Id = 1", con)
                    Using r = cmd.ExecuteReader()
                        If Not r.Read() Then Return
                        If r(0).ToString() <> "" Then nombre = r(0).ToString()
                        If File.Exists(r(1).ToString()) Then
                            Using flujo As New MemoryStream(File.ReadAllBytes(r(1).ToString())), original = Image.FromStream(flujo)
                                logo = New Bitmap(original)
                            End Using
                        End If
                    End Using
                End Using
            End Using
        Catch
            ' Sin datos o sin logo se muestra el nombre del programa
        End Try
    End Sub

    ' Icono del programa en alta resolución, para cuando no hay logo
    Public Function IconoGrande() As Image
        Using icono As Icon = Icon.ExtractIcon(Application.ExecutablePath, 0, 256)
            Return icono.ToBitmap()
        End Using
    End Function

    ' Panel de color con el logo sobre una tarjeta blanca
    Public Function PanelMarca(ancho As Integer, alto As Integer) As Panel
        Dim nombre As String = ""
        Dim logo As Image = Nothing
        LeerMarca(nombre, logo)
        If logo Is Nothing Then logo = IconoGrande()

        Dim panel As New Panel With {.Size = New Size(ancho, alto)}
        AddHandler panel.Paint,
            Sub(s, e)
                Dim g = e.Graphics
                Using fondo As New LinearGradientBrush(panel.ClientRectangle, Tema.Principal, Tema.Oscuro, 60.0F)
                    fondo.WrapMode = WrapMode.TileFlipXY
                    g.FillRectangle(fondo, panel.ClientRectangle)
                End Using
                g.SmoothingMode = SmoothingMode.AntiAlias
                g.InterpolationMode = InterpolationMode.HighQualityBicubic
                Using brillo As New SolidBrush(Color.FromArgb(22, 255, 255, 255))
                    g.FillEllipse(brillo, -ancho \ 3, -alto \ 4, ancho, ancho)
                    g.FillEllipse(brillo, ancho \ 2, alto * 2 \ 3, ancho, ancho)
                End Using

                Dim u = panel.Width / CSng(ancho)
                Dim tarjeta As New Rectangle(CInt(40 * u), CInt(panel.Height * 0.16), panel.Width - CInt(80 * u), CInt(panel.Height * 0.4))
                Using ruta As New GraphicsPath(), blanco As New SolidBrush(Color.White)
                    Dim d = CInt(28 * u)
                    ruta.AddArc(tarjeta.Left, tarjeta.Top, d, d, 180, 90)
                    ruta.AddArc(tarjeta.Right - d, tarjeta.Top, d, d, 270, 90)
                    ruta.AddArc(tarjeta.Right - d, tarjeta.Bottom - d, d, d, 0, 90)
                    ruta.AddArc(tarjeta.Left, tarjeta.Bottom - d, d, d, 90, 90)
                    ruta.CloseFigure()
                    g.FillPath(blanco, ruta)
                End Using
                Dim escala = Math.Min((tarjeta.Width - 30) / CSng(logo.Width), (tarjeta.Height - 30) / CSng(logo.Height))
                Dim w = logo.Width * escala, h = logo.Height * escala
                g.DrawImage(logo, tarjeta.X + (tarjeta.Width - w) / 2, tarjeta.Y + (tarjeta.Height - h) / 2, w, h)

                Using titulo As New Font("Segoe UI", 15.0F, FontStyle.Bold), chico As New Font("Segoe UI", 9.0F),
                      centro As New StringFormat With {.Alignment = StringAlignment.Center}
                    g.DrawString(nombre, titulo, Brushes.White, New RectangleF(15, panel.Height * 0.62F, panel.Width - 30, panel.Height * 0.2F), centro)
                    g.DrawString($"Gestión de Antimicrobianos · {AcercaDe.Version}", chico, Brushes.WhiteSmoke,
                                 New RectangleF(10, panel.Height * 0.9F, panel.Width - 20, panel.Height * 0.1F), centro)
                End Using
            End Sub
        Return panel
    End Function

    ' Aparece alrededor de un segundo antes del inicio de sesión
    Public Sub Splash()
        Using v As New Form With {.FormBorderStyle = FormBorderStyle.None, .StartPosition = FormStartPosition.CenterScreen,
                                  .ClientSize = New Size(420, 360), .ShowInTaskbar = False, .Opacity = 0, .TopMost = True}
            Dim marca = PanelMarca(420, 360)
            marca.Dock = DockStyle.Fill
            v.Controls.Add(marca)
            AspectoSuave.EsquinasRedondas(v)
            v.Show()
            v.Refresh()
            Aspecto.Animar(220, Sub(t) v.Opacity = t)
            Threading.Thread.Sleep(650)
            Aspecto.Animar(160, Sub(t) v.Opacity = 1 - t)
        End Using
    End Sub
End Module
