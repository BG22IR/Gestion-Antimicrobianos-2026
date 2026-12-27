Imports System.Data.SQLite

' Permite escribir parte del código (p. ej. los últimos 4 dígitos) o del nombre.
Public Module BuscadorProducto
    Private ocupado As Boolean

    ' Devuelve False si se canceló la elección
    Public Function Resolver(caja As TextBox, permitirNuevo As Boolean) As Boolean
        Dim buscado As String = caja.Text.Trim()
        If ocupado OrElse buscado = "" Then Return True
        ' En entradas, un código completo que no existe es un producto nuevo
        If permitirNuevo AndAlso buscado.Length >= 8 AndAlso buscado.All(AddressOf Char.IsDigit) Then Return True

        Dim filas As New List(Of String())
        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Using cmd As New SQLiteCommand(con)
                cmd.Parameters.AddWithValue("@exacto", buscado)
                cmd.CommandText = "SELECT COUNT(*) FROM Inventario WHERE Codigo = @exacto"
                If Convert.ToInt32(cmd.ExecuteScalar()) > 0 Then Return True

                Dim condiciones As New List(Of String)
                Dim palabras = buscado.Split(" "c, StringSplitOptions.RemoveEmptyEntries)
                For i As Integer = 0 To palabras.Length - 1
                    condiciones.Add($"(IFNULL(Codigo,'') || ' ' || IFNULL(Generico,'') || ' ' || IFNULL(Distintivo,'') || ' ' || IFNULL(Presentacion,'')) LIKE @p{i}")
                    cmd.Parameters.AddWithValue("@p" & i, "%" & palabras(i) & "%")
                Next
                cmd.CommandText = "SELECT Codigo, Generico, Distintivo, Presentacion, ExistenciaActual FROM Inventario WHERE " &
                                  String.Join(" AND ", condiciones) & " ORDER BY (Codigo LIKE '%' || @exacto) DESC, Generico LIMIT 100"
                Using r = cmd.ExecuteReader()
                    While r.Read()
                        filas.Add({r(0).ToString(), r(1).ToString(), r(2).ToString(), r(3).ToString(), r(4).ToString()})
                    End While
                End Using
            End Using
        End Using

        If filas.Count = 0 Then Return True
        If filas.Count = 1 Then
            caja.Text = filas(0)(0)
            Return True
        End If

        ocupado = True
        Try
            Using v As New Form With {.Text = "Elige el producto (doble clic o Enter)", .Size = New Size(900, 420),
                                      .StartPosition = FormStartPosition.CenterScreen, .MinimizeBox = False}
                Dim lista As New ListView With {.Dock = DockStyle.Fill, .View = View.Details, .FullRowSelect = True,
                                                .MultiSelect = False, .Font = New Font("Segoe UI", 10.0F)}
                For Each columna In {("Código", 140), ("Genérico", 260), ("Distintivo", 160), ("Presentación", 200), ("Existencia", 90)}
                    lista.Columns.Add(columna.Item1, columna.Item2)
                Next
                For Each f In filas
                    lista.Items.Add(New ListViewItem(f))
                Next
                AddHandler lista.ItemActivate, Sub(s, e) v.DialogResult = DialogResult.OK
                v.Controls.Add(lista)
                AddHandler v.Shown, Sub(s, e)
                                        lista.Focus()
                                        lista.Items(0).Selected = True
                                        lista.Items(0).Focused = True
                                    End Sub
                v.KeyPreview = True
                AddHandler v.KeyDown, Sub(s, e) If e.KeyCode = Keys.Escape Then v.Close()
                If v.ShowDialog() <> DialogResult.OK OrElse lista.SelectedItems.Count = 0 Then Return False
                caja.Text = lista.SelectedItems(0).Text
                Return True
            End Using
        Finally
            ocupado = False
        End Try
    End Function
End Module
