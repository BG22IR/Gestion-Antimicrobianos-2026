Imports System.Data.SQLite

Partial Public Class FormEntrada
    Private ReadOnly lista As New ListaLineas()
    Private ReadOnly btnAviso As New Button With {.Text = "Adjuntar Aviso (opcional)"}
    Private avisoElegido As String = ""

    Private Sub PrepararLista()
        AddHandler lista.BotonAgregar.Click, Sub(s, e) AgregarProducto()
        AddHandler txtSurtido.KeyDown, Sub(s, e)
                                           If e.KeyCode <> Keys.Enter Then Return
                                           e.SuppressKeyPress = True
                                           AgregarProducto()
                                       End Sub
    End Sub

    Private Sub Avisar(mensaje As String)
        MessageBox.Show(mensaje, "Revisar", MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

    ' Para otro lote del mismo producto solo se cambian lote, caducidad y piezas
    Private Function AgregarProducto() As Boolean
        If Not Completos(Campo("Código", txtCodigo), Campo("Denominación genérica", txtGenerico),
                         Campo("Lote", txtLote), Campo("Caducidad", txtCaducidad)) Then Return False
        Dim cant As Double
        If Not Double.TryParse(txtSurtido.Text, cant) OrElse cant <= 0 Then
            Avisar("Ingresa una cantidad mayor a 0.")
            Return False
        End If
        Dim vence = ReglasCaducidad.Fecha(txtCaducidad.Text)
        If Not vence.HasValue Then
            Avisar("Elige el mes y el año de caducidad.")
            Return False
        End If
        If vence.Value < Date.Today Then
            Avisar("Ese lote ya está caducado. Revisa la fecha.")
            Return False
        End If

        lista.Agregar(New Linea With {.Codigo = txtCodigo.Text.Trim(), .Generico = txtGenerico.Text.Trim(), .Distintivo = txtDistintivo.Text.Trim(),
                                      .Presentacion = txtPresentacion.Text.Trim(), .Aware = txtAware.Text.Trim(),
                                      .Lote = txtLote.Text.Trim().ToUpper(), .Cad = ReglasCaducidad.Texto(vence.Value), .Cant = cant})
        ' Se conserva el producto para capturar su siguiente lote
        txtLote.Clear()
        txtCaducidad.Clear()
        txtSurtido.Clear()
        txtLote.Focus()
        Return True
    End Function

    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        If txtSurtido.Text.Trim() <> "" AndAlso Not AgregarProducto() Then Return
        If lista.Lineas.Count = 0 Then
            Avisar("La lista está vacía.")
            Return
        End If
        If Not Completos(Campo("Proveedor", cmbProveedor), Campo("RFC", txtRFC), Campo("Dirección", txtDireccion), Campo("Factura", txtFactura)) Then Return

        Dim proveedor = cmbProveedor.Text.Trim().ToUpper()
        Dim rfc = txtRFC.Text.Trim().ToUpper()
        Dim direccion = txtDireccion.Text.Trim().ToUpper()
        Try
            Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
                con.Open()
                Using tr As SQLiteTransaction = con.BeginTransaction()
                    Dim fecha = Date.Now.ToString("dd/MM/yyyy HH:mm")
                    ' Si ya existe con otras mayúsculas, se usa ese nombre y no se duplica
                    Dim existente = Convert.ToString(Ejecutar(con, tr, "SELECT Proveedor FROM Proveedores WHERE TRIM(Proveedor) = @0 COLLATE NOCASE", proveedor))
                    If existente <> "" Then proveedor = existente
                    Ejecutar(con, tr, "INSERT INTO Proveedores (Proveedor, RFC, Direccion) VALUES (@0,@1,@2) ON CONFLICT(Proveedor) DO UPDATE SET RFC = @1, Direccion = @2", proveedor, rfc, direccion)

                    For Each l In lista.Lineas
                        Dim valor = Ejecutar(con, tr, "SELECT ExistenciaActual FROM Inventario WHERE Codigo = @0", l.Codigo)
                        Dim antes As Double = If(valor Is Nothing OrElse IsDBNull(valor), 0, Convert.ToDouble(valor))
                        Ejecutar(con, tr, "INSERT INTO Inventario (Codigo, Generico, Distintivo, Presentacion, AWARE, ExistenciaActual) VALUES (@0,@1,@2,@3,@4,@5) ON CONFLICT(Codigo) DO UPDATE SET ExistenciaActual = @5",
                                 l.Codigo, l.Generico, l.Distintivo, l.Presentacion, l.Aware, antes + l.Cant)
                        Ejecutar(con, tr, "INSERT INTO Entradas (Fecha, Codigo, Generico, Distintivo, Presentacion, AWARE, Lote, Caducidad, Existencia, Surtido, Saldo, Factura, Proveedor, RFC, Direccion) VALUES (@0,@1,@2,@3,@4,@5,@6,@7,@8,@9,@10,@11,@12,@13,@14)",
                                 fecha, l.Codigo, l.Generico, l.Distintivo, l.Presentacion, l.Aware, l.Lote, l.Cad, antes, l.Cant, antes + l.Cant,
                                 txtFactura.Text.Trim(), proveedor, rfc, direccion)
                    Next
                    tr.Commit()
                End Using
            End Using
        Catch ex As Exception
            Avisar("No se guardó nada:" & vbCrLf & ex.Message)
            Return
        End Try

        If avisoElegido <> "" Then
            Try
                AvisoProveedor.Guardar(proveedor, avisoElegido)
                avisoElegido = ""
                btnAviso.Text = "Adjuntar Aviso (opcional)"
            Catch ex As Exception
                Avisar("La entrada sí se guardó, pero no el PDF: " & ex.Message)
            End Try
        End If
        Aspecto.Aviso(Me, $"Entrada registrada ({lista.Lineas.Count} fila(s))")
        lista.Vaciar()
        For Each caja In {txtCodigo, txtGenerico, txtDistintivo, txtPresentacion, txtAware, txtExistencia, txtFactura}
            caja.Clear()
        Next
        txtCodigo.Focus()
    End Sub

    Private Function Ejecutar(con As SQLiteConnection, tr As SQLiteTransaction, sql As String, ParamArray valores() As Object) As Object
        Using cmd As New SQLiteCommand(sql, con, tr)
            For i As Integer = 0 To valores.Length - 1
                cmd.Parameters.AddWithValue("@" & i, valores(i))
            Next
            Return cmd.ExecuteScalar()
        End Using
    End Function
End Class
