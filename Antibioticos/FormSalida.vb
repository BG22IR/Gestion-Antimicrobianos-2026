Imports System.Data.SQLite
Imports System.Globalization

Public Class FormSalida
    Private bloqueandoEventos As Boolean = False

    ' ==========================================
    ' 1. INICIALIZACIÓN
    ' ==========================================
    Private Sub FormSalida_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        UIHelpers.AplicarEstiloFluentAjustado(Me)
        Dim medico As GroupBox = Grupo("III. Receta y datos del médico",
                Campo("Folio de receta (automático si es retenida)", txtFolio), Campo("Cédula *", cmbCedula),
                Campo("Nombre *", cmbNombreMed), Campo("Teléfono", txtTel),
                Campo("Calle *", txtCalle), Campo("No. exterior", txtNoExt),
                Campo("No. interior", txtNoInt), Campo("Colonia", txtColonia),
                Campo("Ciudad", txtCiudad), Campo("Estado", txtEstado),
                Campo("Código postal", txtCP), Campo("País", txtPais))
        medico.Name = "grpMedico"
        Armar(Me, {
            Grupo("I. Tipo de movimiento", Campo("Movimiento *", cmbMovimiento)),
            Grupo("II. Datos del medicamento",
                Campo("Código *", txtCodigo), Campo("Denominación genérica", txtGenerico),
                Campo("Denominación distintiva", txtDistintivo), Campo("Presentación", txtPresentacion),
                Campo("Clasificación AWaRe", txtAware), Campo("Lotes disponibles (elegir)", cmbLotes), Campo("Lote *", txtLote),
                Campo("Caducidad *", txtCaducidad), Campo("Existencia", txtExistencia), Campo("Piezas surtidas * (Enter = agregar)", txtSurtido)),
            lista,
            medico, GrupoDestruccion(), GrupoDevolucion()
        }, {btnGuardarSalida})
        PrepararLista()
        cmbMovimiento.DropDownStyle = ComboBoxStyle.DropDownList
        PrepararExtras()
        FolioReceta.Preparar()
        AddHandler cmbMovimiento.SelectedIndexChanged, Sub(s, a) MostrarFolio()
        MostrarFolio()
        AddHandler txtCodigo.KeyDown, Sub(s, a)
                                          If a.KeyCode = Keys.Enter Then
                                              a.SuppressKeyPress = True
                                              SelectNextControl(txtCodigo, True, True, True, True)
                                          End If
                                      End Sub
        AddHandler cmbLotes.SelectedIndexChanged, Sub(s, a) UsarLote()
        AddHandler cmbMovimiento.SelectedIndexChanged, Sub(s, a) UsarLote()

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
        For Each caja As Control In Me.Controls.Find("grpMedico", True)
            caja.Visible = estado
        Next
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
        If Not BuscadorProducto.Resolver(txtCodigo, False) Then Return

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
                            If txtCodigo.Text.Trim() <> codigoLotes Then CargarLotes()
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
End Class
