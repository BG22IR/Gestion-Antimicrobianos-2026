Imports System.Data.SQLite
Imports System.Globalization

Public Class FormEntrada

    ' =========================================================
    ' 1. INICIALIZACIÓN
    ' =========================================================
    Private Sub FormEntrada_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        UIHelpers.AplicarEstiloFluentAjustado(Me)

        txtRFC.ReadOnly = True
        txtDireccion.ReadOnly = True

        ActualizarProveedores()
        txtCodigo.Focus()
    End Sub

    Private Sub ActualizarProveedores()
        cmbProveedor.Items.Clear()
        Try
            Using conexion As New SQLiteConnection(ConfigDB.CadenaConexion)
                conexion.Open()
                Dim consulta As String = "SELECT Proveedor FROM Proveedores ORDER BY Proveedor"
                Using comando As New SQLiteCommand(consulta, conexion)
                    Using lector As SQLiteDataReader = comando.ExecuteReader()
                        While lector.Read()
                            If Not IsDBNull(lector("Proveedor")) Then
                                cmbProveedor.Items.Add(lector("Proveedor").ToString())
                            End If
                        End While
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error al cargar proveedores:" & vbCrLf & ex.Message,
                            "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' =========================================================
    ' 2. LÓGICA DE BÚSQUEDA Y AUTORELLENO
    ' =========================================================
    Private Sub cmbProveedor_TextChanged(sender As Object, e As EventArgs) Handles cmbProveedor.TextChanged
        If String.IsNullOrWhiteSpace(cmbProveedor.Text) Then Return

        Try
            Using conexion As New SQLiteConnection(ConfigDB.CadenaConexion)
                conexion.Open()
                Dim consulta As String = "SELECT RFC, Direccion FROM Proveedores WHERE Proveedor = @prov"
                Using comando As New SQLiteCommand(consulta, conexion)
                    comando.Parameters.AddWithValue("@prov", cmbProveedor.Text.Trim().ToUpper())
                    Using lector As SQLiteDataReader = comando.ExecuteReader()
                        If lector.Read() Then
                            txtRFC.Text = If(IsDBNull(lector("RFC")), "", lector("RFC").ToString())
                            txtDireccion.Text = If(IsDBNull(lector("Direccion")), "", lector("Direccion").ToString())
                            txtRFC.ReadOnly = True
                            txtDireccion.ReadOnly = True
                        Else
                            txtRFC.ReadOnly = False
                            txtDireccion.ReadOnly = False
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error al consultar el proveedor:" & vbCrLf & ex.Message,
                            "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub txtCodigo_Leave(sender As Object, e As EventArgs) Handles txtCodigo.Leave
        If String.IsNullOrWhiteSpace(txtCodigo.Text) Then Return

        Try
            Using conexion As New SQLiteConnection(ConfigDB.CadenaConexion)
                conexion.Open()
                Dim consulta As String = "SELECT * FROM Inventario WHERE Codigo = @codigo"
                Using comando As New SQLiteCommand(consulta, conexion)
                    comando.Parameters.AddWithValue("@codigo", txtCodigo.Text.Trim())
                    Using lector As SQLiteDataReader = comando.ExecuteReader()
                        If lector.Read() Then
                            txtGenerico.Text = If(IsDBNull(lector("Generico")), "", lector("Generico").ToString())
                            txtDistintivo.Text = If(IsDBNull(lector("Distintivo")), "", lector("Distintivo").ToString())
                            txtPresentacion.Text = If(IsDBNull(lector("Presentacion")), "", lector("Presentacion").ToString())
                            txtAware.Text = If(IsDBNull(lector("AWARE")), "", lector("AWARE").ToString())
                            txtExistencia.Text = If(IsDBNull(lector("ExistenciaActual")), "0", lector("ExistenciaActual").ToString())
                        Else
                            txtExistencia.Text = "0"
                            txtGenerico.Focus()
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error al buscar medicamento:" & vbCrLf & ex.Message,
                            "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' =========================================================
    ' 3. GUARDADO (Transacción SQL segura)
    ' =========================================================
    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        Dim codigo As String = txtCodigo.Text.Trim()
        Dim proveedor As String = cmbProveedor.Text.Trim().ToUpper()

        If codigo = "" OrElse proveedor = "" Then
            MessageBox.Show("Código y Proveedor son obligatorios.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Return
        End If

        Dim stockAnt As Double = 0
        If Not String.IsNullOrWhiteSpace(txtExistencia.Text) AndAlso
           Not Double.TryParse(txtExistencia.Text.Trim(), NumberStyles.Any, CultureInfo.CurrentCulture, stockAnt) Then
            MessageBox.Show("La existencia actual no tiene un formato numérico válido.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim cantSur As Double = 0
        If Not Double.TryParse(txtSurtido.Text.Trim(), NumberStyles.Any, CultureInfo.CurrentCulture, cantSur) OrElse cantSur <= 0 Then
            MessageBox.Show("Ingresa una cantidad surtida válida mayor a 0.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtSurtido.Focus()
            Return
        End If

        Dim saldoFinal As Double = stockAnt + cantSur

        Using conexion As New SQLiteConnection(ConfigDB.CadenaConexion)
            conexion.Open()
            Using transaccion As SQLiteTransaction = conexion.BeginTransaction()
                Try
                    ' 1. Guardar/Actualizar Proveedor
                    Using cmdProv As New SQLiteCommand(
                        "INSERT OR IGNORE INTO Proveedores (Proveedor, RFC, Direccion) VALUES (@prov, @rfc, @dir)",
                        conexion, transaccion)
                        cmdProv.Parameters.AddWithValue("@prov", proveedor)
                        cmdProv.Parameters.AddWithValue("@rfc", txtRFC.Text.Trim().ToUpper())
                        cmdProv.Parameters.AddWithValue("@dir", txtDireccion.Text.Trim().ToUpper())
                        cmdProv.ExecuteNonQuery()
                    End Using

                    ' 2. Actualizar Inventario (Upsert)
                    Using cmdInv As New SQLiteCommand(
                        "INSERT INTO Inventario (Codigo, Generico, Distintivo, Presentacion, AWARE, ExistenciaActual) " &
                        "VALUES (@codigo, @gen, @dis, @pres, @aware, @saldo) " &
                        "ON CONFLICT(Codigo) DO UPDATE SET ExistenciaActual = @saldo",
                        conexion, transaccion)
                        cmdInv.Parameters.AddWithValue("@codigo", codigo)
                        cmdInv.Parameters.AddWithValue("@gen", txtGenerico.Text.Trim())
                        cmdInv.Parameters.AddWithValue("@dis", txtDistintivo.Text.Trim())
                        cmdInv.Parameters.AddWithValue("@pres", txtPresentacion.Text.Trim())
                        cmdInv.Parameters.AddWithValue("@aware", txtAware.Text.Trim())
                        cmdInv.Parameters.AddWithValue("@saldo", saldoFinal)
                        cmdInv.ExecuteNonQuery()
                    End Using

                    transaccion.Commit()
                    MessageBox.Show($"Entrada registrada correctamente. Nuevo saldo: {saldoFinal}",
                                    "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    txtExistencia.Text = saldoFinal.ToString()
                    txtSurtido.Clear()
                    txtCodigo.Focus()
                Catch ex As Exception
                    transaccion.Rollback()
                    MessageBox.Show("Error al guardar la entrada:" & vbCrLf & ex.Message,
                                    "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End Using
        End Using
    End Sub
End Class