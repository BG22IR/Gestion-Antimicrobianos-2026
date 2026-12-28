' Versión y autor del programa. Para una versión nueva, cambia solo estas líneas.
Public Module AcercaDe
    Public Const Version As String = "2.8.0"
    Public Const Autor As String = "Brandon Goldberg"
    Private Const Anio As String = "2026"

    Public Sub AgregarPie(menu As Control)
        Dim pie As New Label With {
            .Text = $"Versión {Version}" & vbCrLf & $"Software by {Autor}" & vbCrLf & $"© {Anio}",
            .Dock = DockStyle.Bottom, .Height = 66, .TextAlign = ContentAlignment.MiddleCenter,
            .Font = New Font("Segoe UI", 8.0F), .Cursor = Cursors.Hand,
            .ForeColor = Color.FromArgb(186, 207, 232), .BackColor = Color.FromArgb(11, 58, 107)}
        AddHandler pie.Click, Sub(s, e) Mostrar()
        menu.Controls.Add(pie)
    End Sub

    Private Sub Mostrar()
        Dim texto As String = String.Join(vbCrLf, {
            "GESTIÓN DE ANTIMICROBIANOS",
            $"Versión {Version}  ·  Desarrollado por {Autor}  ·  © {Anio}",
            "",
            "Herramienta para que la farmacia registre entradas y salidas de antimicrobianos, consulte existencias, médicos y proveedores, genere la bitácora y analice el consumo por clasificación AWaRe.",
            "",
            "MARCO NORMATIVO DE REFERENCIA (México)",
            "• Ley General de Salud, artículo 226, fracción IV: medicamentos que requieren receta médica.",
            "• Acuerdo por el que se determinan los lineamientos a los que estará sujeta la venta y dispensación de antibióticos (DOF 27/05/2010).",
            "• Suplemento para establecimientos de la Farmacopea de los Estados Unidos Mexicanos (FEUM) 7.0, capítulo Control de antimicrobianos (aviso en DOF 27/11/2025).",
            "• Estrategia Nacional de Acción contra la Resistencia a los Antimicrobianos.",
            "",
            "CLASIFICACIÓN AWaRe (Organización Mundial de la Salud)",
            "• Access (Acceso): opciones con menor potencial de generar resistencia.",
            "• Watch (Vigilancia): mayor potencial de resistencia; su uso debe vigilarse.",
            "• Reserve (Reserva): último recurso para infecciones multirresistentes.",
            "",
            "AVISO: este programa es un apoyo para el registro. No está certificado, validado ni avalado por COFEPRIS u otra autoridad, y no sustituye las obligaciones del establecimiento ni la revisión del Responsable Sanitario."})

        Using ventana As New Form With {.Text = "Acerca de", .Size = New Size(640, 520), .StartPosition = FormStartPosition.CenterParent,
                                        .MinimizeBox = False, .MaximizeBox = False, .ShowInTaskbar = False,
                                        .BackColor = Color.White, .Padding = New Padding(18)}
            Dim caja As New TextBox With {.Text = texto, .Multiline = True, .ReadOnly = True, .TabStop = False,
                                          .Dock = DockStyle.Fill, .BorderStyle = BorderStyle.None,
                                          .ScrollBars = ScrollBars.Vertical, .BackColor = Color.White,
                                          .Font = New Font("Segoe UI", 10.0F)}
            ventana.Controls.Add(caja)
            ventana.ShowDialog()
        End Using
    End Sub
End Module
