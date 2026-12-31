Imports System.Data.SQLite

' Cuenta por lote = piezas que entraron menos piezas que salieron de ese lote.
Partial Public Class FormSalida
    Private Class LoteDisponible
        Public Property Lote As String
        Public Property Caducidad As String
        Public Property Quedan As Double
        Public Overrides Function ToString() As String
            Return $"{Lote}  ·  Cad: {Caducidad}  ·  quedan {Quedan:0.##}"
        End Function
    End Class

    Private ReadOnly cmbLotes As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList}

    Private codigoLotes As String = ""

    Private Sub CargarLotes()
        codigoLotes = txtCodigo.Text.Trim()
        cmbLotes.Items.Clear()
        txtLote.Clear()
        txtCaducidad.Clear()
        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Using cmd As New SQLiteCommand(
                "SELECT L, MAX(Cad), SUM(Cant) FROM (" &
                " SELECT UPPER(TRIM(Lote)) AS L, TRIM(Caducidad) AS Cad, Surtido AS Cant FROM Entradas WHERE Codigo = @c" &
                " UNION ALL SELECT UPPER(TRIM(Lote)), '', -Surtido FROM Salidas WHERE Codigo = @c) " &
                "WHERE L <> '' GROUP BY L HAVING SUM(Cant) > 0 ORDER BY L", con)
                cmd.Parameters.AddWithValue("@c", txtCodigo.Text.Trim())
                Using r = cmd.ExecuteReader()
                    While r.Read()
                        cmbLotes.Items.Add(New LoteDisponible With {.Lote = r(0).ToString(), .Caducidad = ReglasCaducidad.Normal(r(1).ToString()), .Quedan = Convert.ToDouble(r(2))})
                    End While
                End Using
            End Using
        End Using
        If cmbLotes.Items.Count = 1 Then cmbLotes.SelectedIndex = 0
    End Sub

    ' Llena lote y caducidad; en devoluciones, también la factura y el proveedor de ese lote
    Private Sub UsarLote()
        Dim elegido = TryCast(cmbLotes.SelectedItem, LoteDisponible)
        If elegido Is Nothing Then Return
        txtLote.Text = elegido.Lote
        txtCaducidad.Text = elegido.Caducidad
        If Not EsDevolucion Then Return

        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Using cmd As New SQLiteCommand(
                "SELECT Factura, Proveedor, RFC, Direccion FROM Entradas WHERE Codigo = @c AND UPPER(TRIM(Lote)) = @l " &
                "ORDER BY substr(Fecha,7,4) || substr(Fecha,4,2) || substr(Fecha,1,2) || substr(Fecha,11) DESC LIMIT 1", con)
                cmd.Parameters.AddWithValue("@c", txtCodigo.Text.Trim())
                cmd.Parameters.AddWithValue("@l", elegido.Lote)
                Using r = cmd.ExecuteReader()
                    If r.Read() Then
                        txtFacturaDev.Text = r("Factura").ToString()
                        cmbProvDev.Text = r("Proveedor").ToString()
                        txtRfcDev.Text = r("RFC").ToString()
                        txtDirDev.Text = r("Direccion").ToString()
                    End If
                End Using
            End Using
        End Using
    End Sub

    ' Avisa (sin bloquear) si se saca más de lo que la cuenta muestra para el lote
    Private Function CantidadDeLoteCorrecta() As Boolean
        Dim cantidad As Double
        If Not Double.TryParse(txtSurtido.Text, cantidad) Then Return True
        For Each l As LoteDisponible In cmbLotes.Items
            If l.Lote = txtLote.Text.Trim().ToUpper() AndAlso cantidad > l.Quedan Then
                Return MessageBox.Show($"El lote {l.Lote} muestra {l.Quedan:0.##} pieza(s). ¿Guardar de todos modos?",
                                       "Revisar lote", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) = DialogResult.Yes
            End If
        Next
        Return True
    End Function
End Class
