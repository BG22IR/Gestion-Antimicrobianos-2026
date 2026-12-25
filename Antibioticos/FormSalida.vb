Imports System.Data.SQLite
Imports System.Globalization

Public Class FormSalida
    Private bloqueandoEventos As Boolean = False

    ' ==========================================
    ' 1. INICIALIZACIÓN
    ' ==========================================
    Private Sub FormSalida_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        UIHelpers.AplicarEstiloFluentAjustado(Me)

        cmbMovimiento.Items.Clear()
        cmbMovimiento.Items.AddRange(New String() {
            "Salida con Receta Retenida",
            "Salida con Receta NO retenida",
            "Destruccion",
            "Devolucion a Proveedor"
        })
        cmbMovimiento.SelectedIndex = 0

        CargarCatalogosMedicos()
        AlternarCamposMedico(cmbMovimiento.Text.Contains("Receta"))
        txtCodigo.Focus()
    End Sub

    Private Sub CargarCatalogosMedicos()
        cmbCedula.Items.Clear()
        cmbNombreMed.Items.Clear()
        Try
            Using conexion As New SQLiteConnection(ConfigDB.CadenaConexion)
                conexion.Open()
                Using cmd As New SQLiteCommand("SELECT Cedula, NombreMed FROM Medicos", conexion)
                    Using lector As SQLiteDataReader = cmd.ExecuteReader()
                        While lector.Read()
                            If Not IsDBNull(lector("Cedula")) Then cmbCedula.Items.Add(lector("Cedula").ToString())
                            If Not IsDBNull(lector("NombreMed")) Then cmbNombreMed.Items.Add(lector("NombreMed").ToString())
                        End While
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error al cargar catálogo de médicos:" & vbCrLf & ex.Message,
                            "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' ==========================================
    ' 2. LÓGICA DE INTERFAZ
    ' ==========================================
    Private Sub cmbMovimiento_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbMovimiento.SelectedIndexChanged
        AlternarCamposMedico(cmbMovimiento.Text.Contains("Receta"))
    End Sub

    Sub AlternarCamposMedico(estado As Boolean)
        cmbCedula.Visible = estado
        cmbNombreMed.Visible = estado
        txtCalle.Visible = estado
        txtNoInt.Visible = estado
        txtNoExt.Visible = estado
        txtColonia.Visible = estado
        txtCiudad.Visible = estado
        txtEstado.Visible = estado
        txtCP.Visible = estado
        txtPais.Visible = estado
        txtTel.Visible = estado
    End Sub

    ' ==========================================
    ' 3. BÚSQUEDA DE PRODUCTO (CON VALIDACIÓN)
    ' ==========================================
    Private Sub txtCodigo_Leave(sender As Object, e As EventArgs) Handles txtCodigo.Leave
        If String.IsNullOrWhiteSpace(txtCodigo.Text) Then Return

        Try
            Using conexion As New SQLiteConnection(ConfigDB.CadenaConexion)
                conexion.Open()
                Using cmd As New SQLiteCommand("SELECT * FROM Inventario WHERE Codigo = @cod", conexion)
                    cmd.Parameters.AddWithValue("@cod", txtCodigo.Text.Trim())
                    Using lector As SQLiteDataReader = cmd.ExecuteReader()
                        If lector.Read() Then
                            txtGenerico.Text = If(IsDBNull(lector("Generico")), "", lector("Generico").ToString())
                            txtDistintivo.Text = If(IsDBNull(lector("Distintivo")), "", lector("Distintivo").ToString())
                            txtPresentacion.Text = If(IsDBNull(lector("Presentacion")), "", lector("Presentacion").ToString())
                            txtAware.Text = If(IsDBNull(lector("AWARE")), "", lector("AWARE").ToString())
                            txtExistencia.Text = If(IsDBNull(lector("ExistenciaActual")), "0", lector("ExistenciaActual").ToString())
                        Else
                            MessageBox.Show("Producto no encontrado.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information)
                            txtCodigo.Focus()
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error al buscar producto:" & vbCrLf & ex.Message,
                            "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' ==========================================
    ' 4. AUTORELLENADO DE MÉDICO
    ' ==========================================
    Private Sub cmbCedula_TextChanged(sender As Object, e As EventArgs) Handles cmbCedula.TextChanged
        If bloqueandoEventos Then Return
        If String.IsNullOrWhiteSpace(cmbCedula.Text) Then Return

        Try
            Using conexion As New SQLiteConnection(ConfigDB.CadenaConexion)
                conexion.Open()
                Using cmd As New SQLiteCommand("SELECT * FROM Medicos WHERE Cedula = @ced", conexion)
                    cmd.Parameters.AddWithValue("@ced", cmbCedula.Text.Trim())
                    Using lector As SQLiteDataReader = cmd.ExecuteReader()
                        If lector.Read() Then
                            bloqueandoEventos = True
                            cmbNombreMed.Text = If(IsDBNull(lector("NombreMed")), "", lector("NombreMed").ToString())
                            RellenarDatosMedico(lector)
                            bloqueandoEventos = False
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            bloqueandoEventos = False
            MessageBox.Show("Error al consultar médico:" & vbCrLf & ex.Message,
                            "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Sub RellenarDatosMedico(l As SQLiteDataReader)
        txtCalle.Text = If(IsDBNull(l("Calle")), "", l("Calle").ToString())
        txtNoInt.Text = If(IsDBNull(l("NoInt")), "", l("NoInt").ToString())
        txtNoExt.Text = If(IsDBNull(l("NoExt")), "", l("NoExt").ToString())
        txtColonia.Text = If(IsDBNull(l("Colonia")), "", l("Colonia").ToString())
        txtCiudad.Text = If(IsDBNull(l("Ciudad")), "", l("Ciudad").ToString())
        txtEstado.Text = If(IsDBNull(l("Estado")), "", l("Estado").ToString())
        txtCP.Text = If(IsDBNull(l("CP")), "", l("CP").ToString())
        txtPais.Text = If(IsDBNull(l("Pais")), "", l("Pais").ToString())
        txtTel.Text = If(IsDBNull(l("Tel")), "", l("Tel").ToString())
    End Sub

    ' ==========================================
    ' 5. GUARDAR SALIDA (TRANSACCIÓN)
    ' ==========================================
    Private Sub btnGuardarSalida_Click(sender As Object, e As EventArgs) Handles btnGuardarSalida.Click
        Dim codigo As String = txtCodigo.Text.Trim()
        If codigo = "" Then
            MessageBox.Show("Ingresa el código del producto.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtCodigo.Focus()
            Return
        End If

        Dim cant As Double = 0
        If Not Double.TryParse(txtSurtido.Text.Trim(), NumberStyles.Any, CultureInfo.CurrentCulture, cant) OrElse cant <= 0 Then
            MessageBox.Show("Ingresa una cantidad válida mayor a 0.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtSurtido.Focus()
            Return
        End If

        Dim exist As Double = 0
        If Not Double.TryParse(txtExistencia.Text.Trim(), NumberStyles.Any, CultureInfo.CurrentCulture, exist) Then
            MessageBox.Show("No hay una existencia válida cargada para este producto.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If cant > exist Then
            MessageBox.Show("Stock insuficiente.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim nuevoSaldo As Double = exist - cant

        Using conn As New SQLiteConnection(ConfigDB.CadenaConexion)
            conn.Open()
            Using trans As SQLiteTransaction = conn.BeginTransaction()
                Try
                    Using cmdUpd As New SQLiteCommand(
                        "UPDATE Inventario SET ExistenciaActual = @saldo WHERE Codigo = @cod", conn, trans)
                        cmdUpd.Parameters.AddWithValue("@saldo", nuevoSaldo)
                        cmdUpd.Parameters.AddWithValue("@cod", codigo)
                        cmdUpd.ExecuteNonQuery()
                    End Using

                    trans.Commit()
                    MessageBox.Show($"Salida registrada correctamente. Saldo restante: {nuevoSaldo}",
                                    "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    txtExistencia.Text = nuevoSaldo.ToString()
                    txtSurtido.Clear()
                    txtCodigo.Focus()
                Catch ex As Exception
                    trans.Rollback()
                    MessageBox.Show("Error al guardar la salida:" & vbCrLf & ex.Message,
                                    "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End Using
        End Using
    End Sub
End Class