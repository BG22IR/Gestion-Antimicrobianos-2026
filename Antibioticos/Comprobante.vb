Imports System.Data.SQLite
Imports System.Drawing.Drawing2D
Imports System.Drawing.Printing
Imports System.IO

' Comprobantes de destrucción y devolución: uno o varios productos en el mismo documento.
Public Module Comprobante
    Private ReadOnly Azul As Color = Color.FromArgb(11, 58, 107)
    Private ReadOnly Gris As Color = Color.FromArgb(241, 245, 249)
    Private Fila As Integer

    Public Sub Abrir(ParamArray ids() As Integer)
        Dim datos = Leer(ids)
        If datos.Count = 0 Then Return
        If datos.Select(Function(d) Grupo(d)).Distinct().Count() > 1 Then
            MessageBox.Show("Cada comprobante lleva un solo tipo de movimiento y, en devoluciones, un solo proveedor. Ajusta la selección.",
                            "Comprobante", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Using v As New Form With {.Text = $"Comprobante ({datos.Count} producto(s))", .ClientSize = New Size(320, 236),
                                  .StartPosition = FormStartPosition.CenterScreen, .FormBorderStyle = FormBorderStyle.FixedDialog,
                                  .MaximizeBox = False, .MinimizeBox = False, .BackColor = Color.White}
            Dim panel As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .Padding = New Padding(20, 12, 20, 12)}
            Boton(panel, "Ticket 58 mm", Sub() Ticket(datos, 228))
            Boton(panel, "Ticket 80 mm", Sub() Ticket(datos, 315))
            Boton(panel, "Guardar PDF", Sub() GuardarPdf(datos))
            Dim cerrar = Boton(panel, "Cerrar", Sub() v.Close())
            v.Controls.Add(panel)
            v.CancelButton = cerrar
            v.AcceptButton = cerrar
            v.ActiveControl = cerrar
            v.ShowDialog()
        End Using
    End Sub

    Private Function Boton(panel As Control, texto As String, accion As Action) As Button
        Dim b As New Button With {.Text = texto, .Size = New Size(270, 44), .FlatStyle = FlatStyle.Flat,
                                  .BackColor = Color.FromArgb(11, 92, 171), .ForeColor = Color.White,
                                  .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)}
        AddHandler b.Click, Sub(s, e)
                                Try
                                    accion()
                                Catch ex As Exception
                                    MessageBox.Show("No se pudo imprimir: " & ex.Message, "Comprobante", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                End Try
                            End Sub
        panel.Controls.Add(b)
        Return b
    End Function

    Private Function Leer(ids() As Integer) As List(Of Dictionary(Of String, String))
        Dim lista As New List(Of Dictionary(Of String, String))
        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            For Each id In ids
                Using cmd As New SQLiteCommand("SELECT S.*, C.NombreFarmacia, C.Direccion AS DirFarmacia, C.Responsable, C.RutaLogo FROM Salidas S LEFT JOIN Configuracion C ON C.Id = 1 WHERE S.Id = @id", con)
                    cmd.Parameters.AddWithValue("@id", id)
                    Using r = cmd.ExecuteReader()
                        If r.Read() Then
                            Dim d As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                            For i As Integer = 0 To r.FieldCount - 1
                                d(r.GetName(i)) = r(i).ToString()
                            Next
                            lista.Add(d)
                        End If
                    End Using
                End Using
            Next
        End Using
        Return lista
    End Function

    Private Function Tipo(d As Dictionary(Of String, String)) As String
        Return If(d("Movimiento").StartsWith("Devol", StringComparison.OrdinalIgnoreCase), "DEVOLUCIÓN", "DESTRUCCIÓN")
    End Function

    Private Function Proveedor(d As Dictionary(Of String, String)) As String
        Return d("Nombre").Split({" - MOTIVO:"}, StringSplitOptions.None)(0)
    End Function

    Private Function Grupo(d As Dictionary(Of String, String)) As String
        Return If(Tipo(d) = "DEVOLUCIÓN", "D|" & Proveedor(d), "X")
    End Function

    Private Function Detalle(d As Dictionary(Of String, String)) As String
        If Tipo(d) = "DEVOLUCIÓN" Then
            Dim partes = d("Nombre").Split({" - MOTIVO:"}, StringSplitOptions.None)
            Return "Factura: " & d("Cedula") & vbLf & "Motivo: " & If(partes.Length > 1, partes(1).Trim(), "")
        End If
        Return d("Nombre") & vbLf & "Destinatario: " & d("Direccion") & vbLf & "Manifiesto: " & d("Cedula")
    End Function

    Private Function Piezas(datos As List(Of Dictionary(Of String, String))) As Double
        Return datos.Sum(Function(d) Val(d("Surtido")))
    End Function

    ' ---------------- Ticket ----------------
    Private Function TextoTicket(datos As List(Of Dictionary(Of String, String))) As String
        Dim p = datos(0)
        Dim l As New List(Of String) From {p("NombreFarmacia").ToUpper(), p("DirFarmacia"), "",
                                           "COMPROBANTE DE " & Tipo(p), "Impreso: " & Date.Now.ToString("dd/MM/yyyy HH:mm")}
        If Tipo(p) = "DEVOLUCIÓN" Then l.AddRange({"Proveedor: " & Proveedor(p), "Domicilio: " & p("Direccion")})
        For Each d In datos
            l.AddRange({"--------------------------------", "Folio: " & d("Folio") & "  " & d("Fecha"),
                        d("Generico") & " (" & d("Distintivo") & ")", d("Presentacion"),
                        "Código: " & d("Codigo") & "  AWaRe: " & d("AWARE"),
                        "Lote: " & d("Lote") & "  Cad: " & d("Caducidad"), "Cantidad: " & d("Surtido"), Detalle(d)})
        Next
        l.AddRange({"--------------------------------", $"Productos: {datos.Count}   Piezas: {Piezas(datos):0.##}", "", "",
                    "Entrega: ______________", "", "", "Recibe: _______________", "", "",
                    "Responsable Sanitario:", p("Responsable"), "Firma: ________________"})
        Return String.Join(vbLf, l)
    End Function

    Private Sub Ticket(datos As List(Of Dictionary(Of String, String)), ancho As Integer)
        Dim texto = TextoTicket(datos)
        Using letra As New Font("Segoe UI", If(ancho < 300, 7.5F, 8.5F)), bmp As New Bitmap(1, 1), doc As New PrintDocument()
            bmp.SetResolution(100, 100)
            Dim alto As Integer
            Using g = Graphics.FromImage(bmp)
                alto = CInt(g.MeasureString(texto, letra, ancho - 20).Height) + 60
            End Using
            AddHandler doc.PrintPage, Sub(s, e) e.Graphics.DrawString(texto, letra, Brushes.Black, New RectangleF(10, 10, ancho - 20, alto))
            Using elegir As New PrintDialog With {.Document = doc, .UseEXDialog = True}
                If elegir.ShowDialog() <> DialogResult.OK Then Return
                doc.DefaultPageSettings.PaperSize = New PaperSize("Ticket", ancho, alto)
                doc.Print()
            End Using
        End Using
    End Sub

    ' ---------------- PDF tamaño carta ----------------
    Private Sub GuardarPdf(datos As List(Of Dictionary(Of String, String)))
        Dim tipoDoc = Tipo(datos(0))
        Dim carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Comprobantes Antimicrobianos", tipoDoc)
        Directory.CreateDirectory(carpeta)
        Dim archivo = Path.Combine(carpeta, $"{tipoDoc}_{Date.Now:yyyyMMdd_HHmmss}.pdf")

        Dim logo As Image = Nothing
        If File.Exists(datos(0)("RutaLogo")) Then
            Using flujo As New MemoryStream(File.ReadAllBytes(datos(0)("RutaLogo"))), original = Image.FromStream(flujo)
                logo = New Bitmap(original)
            End Using
        End If

        Using doc As New PrintDocument()
            doc.PrinterSettings.PrinterName = "Microsoft Print to PDF"
            If Not doc.PrinterSettings.IsValid Then Throw New InvalidOperationException("Falta la impresora 'Microsoft Print to PDF' de Windows.")
            doc.PrinterSettings.PrintToFile = True
            doc.PrinterSettings.PrintFileName = archivo
            doc.DefaultPageSettings.PaperSize = New PaperSize("Carta", 850, 1100)
            Fila = 0
            Dim pagina As Integer = 0
            AddHandler doc.PrintPage, Sub(s, e)
                                          pagina += 1
                                          DibujarPagina(e, datos, logo, pagina)
                                      End Sub
            doc.Print()
        End Using
        logo?.Dispose()
        MessageBox.Show("PDF guardado en:" & vbCrLf & archivo, "Comprobante", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub Caja(g As Graphics, r As Rectangle, fondo As Color)
        Using ruta As New GraphicsPath(), brocha As New SolidBrush(fondo)
            ruta.AddArc(r.Left, r.Top, 12, 12, 180, 90)
            ruta.AddArc(r.Right - 12, r.Top, 12, 12, 270, 90)
            ruta.AddArc(r.Right - 12, r.Bottom - 12, 12, 12, 0, 90)
            ruta.AddArc(r.Left, r.Bottom - 12, 12, 12, 90, 90)
            ruta.CloseFigure()
            g.FillPath(brocha, ruta)
        End Using
    End Sub

    Private Sub DibujarPagina(e As PrintPageEventArgs, datos As List(Of Dictionary(Of String, String)), logo As Image, pagina As Integer)
        Dim g = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim p = datos(0)
        Dim acento As Color = If(Tipo(p) = "DEVOLUCIÓN", Color.FromArgb(217, 119, 6), Color.FromArgb(185, 28, 28))
        Const X As Integer = 40
        Const W As Integer = 770
        Dim anchos() As Integer = {110, 230, 110, 50, 270}
        Dim titulos() As String = {"FOLIO / FECHA", "PRODUCTO", "LOTE / CADUCIDAD", "CANT.", "DETALLE"}

        Using titulo As New Font("Segoe UI", 15.0F, FontStyle.Bold), banda As New Font("Segoe UI", 12.0F, FontStyle.Bold),
              negrita As New Font("Segoe UI", 8.0F, FontStyle.Bold), normal As New Font("Segoe UI", 8.0F),
              azulBrocha As New SolidBrush(Azul), linea As New Pen(Color.FromArgb(203, 213, 225))

            Dim xTexto As Integer = X
            If logo IsNot Nothing Then
                Dim escala = Math.Min(120.0 / logo.Width, 70.0 / logo.Height)
                g.DrawImage(logo, X, 40, CInt(logo.Width * escala), CInt(logo.Height * escala))
                xTexto = X + CInt(logo.Width * escala) + 16
            End If
            g.DrawString(p("NombreFarmacia").ToUpper(), titulo, azulBrocha, xTexto, 40)
            g.DrawString(p("DirFarmacia"), normal, Brushes.Black, New RectangleF(xTexto, 70, X + W - xTexto, 18))
            g.DrawString("Responsable Sanitario: " & p("Responsable"), negrita, Brushes.Black, xTexto, 90)

            Caja(g, New Rectangle(X, 122, W, 34), acento)
            g.DrawString("COMPROBANTE DE " & Tipo(p) & " DE ANTIMICROBIANOS", banda, Brushes.White, X + 12, 128)

            ' Tarjetas de resumen
            Dim resumen = {("Emisión", Date.Now.ToString("dd/MM/yyyy HH:mm")), ("Productos", datos.Count.ToString()), ("Piezas", Piezas(datos).ToString("0.##"))}
            For i As Integer = 0 To 2
                Dim r As New Rectangle(X + i * 260, 164, 250, 42)
                Caja(g, r, Gris)
                g.DrawString(resumen(i).Item1, normal, Brushes.DimGray, r.X + 10, r.Y + 4)
                g.DrawString(resumen(i).Item2, negrita, azulBrocha, r.X + 10, r.Y + 22)
            Next

            Dim y As Integer = 216
            If Tipo(p) = "DEVOLUCIÓN" Then
                g.DrawString("Proveedor: " & Proveedor(p) & vbLf & "Domicilio: " & p("Direccion"), negrita, Brushes.Black, New RectangleF(X, y, W, 36))
                y += 40
            End If

            g.FillRectangle(azulBrocha, X, y, W, 24)
            Dim cx As Integer = X
            For i As Integer = 0 To 4
                g.DrawString(titulos(i), negrita, Brushes.White, cx + 4, y + 5)
                cx += anchos(i)
            Next
            y += 24

            Dim primera As Boolean = True
            While Fila < datos.Count
                Dim d = datos(Fila)
                Dim celdas() As String = {d("Folio") & vbLf & d("Fecha"),
                                          d("Generico") & vbLf & d("Distintivo") & " · " & d("Presentacion") & vbLf & "Cód. " & d("Codigo") & " · " & d("AWARE"),
                                          "Lote: " & d("Lote") & vbLf & "Cad: " & d("Caducidad"),
                                          d("Surtido"), Detalle(d)}
                Dim alto As Integer = 20
                For i As Integer = 0 To 4
                    alto = Math.Max(alto, CInt(g.MeasureString(celdas(i), normal, anchos(i) - 8).Height) + 10)
                Next
                If y + alto > 900 AndAlso Not primera Then Exit While

                If Fila Mod 2 = 1 Then
                    Using suave As New SolidBrush(Gris)
                        g.FillRectangle(suave, X, y, W, alto)
                    End Using
                End If
                cx = X
                For i As Integer = 0 To 4
                    g.DrawString(celdas(i), normal, Brushes.Black, New RectangleF(cx + 4, y + 5, anchos(i) - 8, alto - 5))
                    cx += anchos(i)
                Next
                y += alto
                g.DrawLine(linea, X, y, X + W, y)
                Fila += 1
                primera = False
            End While

            Dim firmas = {"Entrega", "Recibe", "Responsable Sanitario"}
            For i As Integer = 0 To 2
                Dim x0 As Integer = X + i * 260
                g.DrawLine(Pens.Black, x0 + 10, 990, x0 + 240, 990)
                g.DrawString(firmas(i) & " (nombre y firma)", normal, Brushes.Black, x0 + 40, 996)
            Next
            g.DrawString($"Página {pagina}", normal, Brushes.DimGray, X + W - 60, 1030)
        End Using
        e.HasMorePages = Fila < datos.Count
    End Sub
End Module
