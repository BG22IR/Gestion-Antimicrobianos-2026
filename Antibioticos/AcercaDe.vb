' Versión y autor del programa. Para una versión nueva, cambia solo estas líneas.
Public Module AcercaDe
    Public Const Version As String = "2.0.0"
    Public Const Autor As String = "BG22IR"
    Private Const Anio As String = "2026"

    Public Sub AgregarPie(menu As Control)
        Dim pie As New Label With {
            .Text = $"Versión {Version}" & vbCrLf & $"Software by {Autor}" & vbCrLf & $"© {Anio}",
            .Dock = DockStyle.Bottom, .Height = 66, .TextAlign = ContentAlignment.MiddleCenter,
            .Font = New Font("Segoe UI", 8.0F), .Cursor = Cursors.Hand,
            .ForeColor = Color.FromArgb(186, 207, 232), .BackColor = Color.FromArgb(11, 58, 107)}
        AddHandler pie.Click, Sub(s, e)
                                  MessageBox.Show("Gestión de Antimicrobianos" & vbCrLf &
                                                  "Registro de entradas y salidas de antimicrobianos" & vbCrLf & vbCrLf &
                                                  $"Versión {Version}" & vbCrLf &
                                                  $"Desarrollado por {Autor}" & vbCrLf & $"© {Anio}",
                                                  "Acerca de", MessageBoxButtons.OK, MessageBoxIcon.Information)
                              End Sub
        menu.Controls.Add(pie)
    End Sub
End Module
