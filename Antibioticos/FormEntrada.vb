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
                Campo("Caducidad (mes y año) *", New SelectorCaducidad(txtCaducidad)), Campo("Existencia", txtExistencia)),
            Grupo("II. Datos del proveedor",
                Campo("Nombre del proveedor *", cmbProveedor), Campo("RFC *", txtRFC),
                Campo("Dirección *", txtDireccion), Campo("Factura *", txtFactura)),
            Grupo("III. Cantidad", Campo("Piezas de este lote * (Enter = agregar)", txtSurtido)),
            lista
        }, {btnGuardar, btnNuevoProv, btnAviso})
        AddHandler btnAviso.Click, Sub(s, a)
                                       avisoElegido = AvisoProveedor.Elegir()
                                       btnAviso.Text = If(avisoElegido = "", "Adjuntar Aviso (opcional)", "Aviso listo para guardar")
                                   End Sub
        PrepararLista()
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
                Dim consulta As String = "SELECT RFC, Direccion FROM Proveedores WHERE TRIM(Proveedor) = @prov COLLATE NOCASE"
                Using comando As New SQLiteCommand(consulta, conexion)
                    comando.Parameters.AddWithValue("@prov", cmbProveedor.Text.Trim())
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

End Class
