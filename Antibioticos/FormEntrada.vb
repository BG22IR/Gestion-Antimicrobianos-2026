Imports System.Data.SQLite
Imports System.Globalization

Public Class FormEntrada

    ' =========================================================
    ' 1. INICIALIZACIÓN
    ' =========================================================
    Private Sub FormEntrada_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        UIHelpers.AplicarEstiloFluentAjustado(Me)
        Armar(Me, {
            Grupo("I. Datos del medicamento",
                Campo("Código *", txtCodigo), Campo("Denominación genérica", txtGenerico),
                Campo("Denominación distintiva", txtDistintivo), Campo("Presentación", txtPresentacion),
                Campo("Clasificación AWaRe", txtAware), Campo("Lote *", txtLote),
                Campo("Caducidad *", txtCaducidad), Campo("Existencia", txtExistencia)),
            Grupo("II. Datos del proveedor",
                Campo("Nombre del proveedor *", cmbProveedor), Campo("RFC *", txtRFC),
                Campo("Dirección *", txtDireccion), Campo("Factura *", txtFactura)),
            Grupo("III. Cantidad", Campo("Piezas surtidas *", txtSurtido))
        }, {btnGuardar, btnNuevoProv})
        AddHandler txtCodigo.KeyDown, Sub(s, a)
                                          If a.KeyCode = Keys.Enter Then
                                              a.SuppressKeyPress = True
                                              SelectNextControl(txtCodigo, True, True, True, True)
                                          End If
                                      End Sub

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
                            txtRFC.ReadOnly = txtRFC.Text.Trim() <> ""
                            txtDireccion.ReadOnly = txtDireccion.Text.Trim() <> ""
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
        If Not BuscadorProducto.Resolver(txtCodigo, True) Then Return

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
    ' El botón existía pero había quedado sin función
    Private Sub btnNuevoProv_Click(sender As Object, e As EventArgs) Handles btnNuevoProv.Click
        cmbProveedor.Text = ""
        txtRFC.Clear()
        txtDireccion.Clear()
        txtRFC.ReadOnly = False
        txtDireccion.ReadOnly = False
        cmbProveedor.Focus()
    End Sub

    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        Dim codigo As String = txtCodigo.Text.Trim()
        Dim proveedor As String = cmbProveedor.Text.Trim().ToUpper()
        If codigo = "" OrElse proveedor = "" Then
            MessageBox.Show("Código y Proveedor son obligatorios.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Return
        End If

        If Not Completos(Campo("Denominación genérica", txtGenerico), Campo("Lote", txtLote),
                         Campo("Caducidad", txtCaducidad), Campo("Factura", txtFactura),
                         Campo("RFC", txtRFC), Campo("Dirección", txtDireccion)) Then Return

        Dim cant As Double = 0
        If Not Double.TryParse(txtSurtido.Text.Trim(), NumberStyles.Any, CultureInfo.CurrentCulture, cant) OrElse cant <= 0 Then
            MessageBox.Show("Ingresa una cantidad válida mayor a 0.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtSurtido.Focus()
            Return
        End If

        Try
            Using conexion As New SQLiteConnection(ConfigDB.CadenaConexion)
                conexion.Open()
                ' Si algo falla antes del Commit, no se guarda nada
                Using transaccion As SQLiteTransaction = conexion.BeginTransaction()
                    Dim gen As String = txtGenerico.Text.Trim()
                    Dim dis As String = txtDistintivo.Text.Trim()
                    Dim pres As String = txtPresentacion.Text.Trim()
                    Dim aware As String = txtAware.Text.Trim()
                    Dim stockAnt As Double = 0
                    Dim existe As Boolean = False

                    ' Leer el producto y su existencia real dentro de la transacción
                    Using cmd As New SQLiteCommand("SELECT * FROM Inventario WHERE Codigo = @cod", conexion, transaccion)
                        cmd.Parameters.AddWithValue("@cod", codigo)
                        Using lector As SQLiteDataReader = cmd.ExecuteReader()
                            If lector.Read() Then
                                existe = True
                                gen = lector("Generico").ToString()
                                dis = lector("Distintivo").ToString()
                                pres = lector("Presentacion").ToString()
                                aware = lector("AWARE").ToString()
                                If Not IsDBNull(lector("ExistenciaActual")) Then stockAnt = Convert.ToDouble(lector("ExistenciaActual"))
                            End If
                        End Using
                    End Using

                    Dim saldo As Double = stockAnt + cant

                    Using cmdProv As New SQLiteCommand(
                        "INSERT INTO Proveedores (Proveedor, RFC, Direccion) VALUES (@prov, @rfc, @dir) ON CONFLICT(Proveedor) DO UPDATE SET RFC = @rfc, Direccion = @dir", conexion, transaccion)
                        cmdProv.Parameters.AddWithValue("@prov", proveedor)
                        cmdProv.Parameters.AddWithValue("@rfc", txtRFC.Text.Trim().ToUpper())
                        cmdProv.Parameters.AddWithValue("@dir", txtDireccion.Text.Trim().ToUpper())
                        cmdProv.ExecuteNonQuery()
                    End Using

                    Using cmdInv As New SQLiteCommand(
                        "INSERT INTO Inventario (Codigo, Generico, Distintivo, Presentacion, AWARE, ExistenciaActual) " &
                        "VALUES (@cod, @gen, @dis, @pres, @aw, @saldo) " &
                        "ON CONFLICT(Codigo) DO UPDATE SET ExistenciaActual = @saldo", conexion, transaccion)
                        cmdInv.Parameters.AddWithValue("@cod", codigo)
                        cmdInv.Parameters.AddWithValue("@gen", gen)
                        cmdInv.Parameters.AddWithValue("@dis", dis)
                        cmdInv.Parameters.AddWithValue("@pres", pres)
                        cmdInv.Parameters.AddWithValue("@aw", aware)
                        cmdInv.Parameters.AddWithValue("@saldo", saldo)
                        cmdInv.ExecuteNonQuery()
                    End Using

                    Using cmdMov As New SQLiteCommand(
                        "INSERT INTO Entradas (Fecha, Codigo, Generico, Distintivo, Presentacion, AWARE, Lote, Caducidad, Existencia, Surtido, Saldo, Factura, Proveedor, RFC, Direccion) " &
                        "VALUES (@fecha, @cod, @gen, @dis, @pres, @aw, @lote, @cad, @ext, @sur, @saldo, @fac, @prov, @rfc, @dir)", conexion, transaccion)
                        cmdMov.Parameters.AddWithValue("@fecha", DateTime.Now.ToString("dd/MM/yyyy HH:mm"))
                        cmdMov.Parameters.AddWithValue("@cod", codigo)
                        cmdMov.Parameters.AddWithValue("@gen", gen)
                        cmdMov.Parameters.AddWithValue("@dis", dis)
                        cmdMov.Parameters.AddWithValue("@pres", pres)
                        cmdMov.Parameters.AddWithValue("@aw", aware)
                        cmdMov.Parameters.AddWithValue("@lote", txtLote.Text.Trim())
                        cmdMov.Parameters.AddWithValue("@cad", txtCaducidad.Text.Trim())
                        cmdMov.Parameters.AddWithValue("@ext", stockAnt)
                        cmdMov.Parameters.AddWithValue("@sur", cant)
                        cmdMov.Parameters.AddWithValue("@saldo", saldo)
                        cmdMov.Parameters.AddWithValue("@fac", txtFactura.Text.Trim())
                        cmdMov.Parameters.AddWithValue("@prov", proveedor)
                        cmdMov.Parameters.AddWithValue("@rfc", txtRFC.Text.Trim().ToUpper())
                        cmdMov.Parameters.AddWithValue("@dir", txtDireccion.Text.Trim().ToUpper())
                        cmdMov.ExecuteNonQuery()
                    End Using

                    transaccion.Commit()
                    Aspecto.Aviso(Me, $"Entrada registrada. Nuevo saldo: {saldo}")
                    txtExistencia.Text = saldo.ToString()
                    txtSurtido.Clear()
                    txtCodigo.Focus()
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("No se guardó el movimiento:" & vbCrLf & ex.Message,
                            "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
End Class
