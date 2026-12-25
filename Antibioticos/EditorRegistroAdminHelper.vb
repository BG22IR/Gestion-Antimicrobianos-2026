Imports System.Data.SQLite
Imports System.Drawing
Imports System.Globalization

Public Module EditorRegistroAdminHelper

    Public Structure ConfigEditorTabla
        Public NombreTabla As String
        Public ColumnaClave As String
        Public ColumnasEditables As String()
        Public ColumnasBloqueadas As String()
    End Structure

    Public Function ObtenerConfiguracionTabla(moduloActual As String) As ConfigEditorTabla
        Select Case moduloActual.Trim().ToUpper()
            Case "ENTRADAS"
                Return New ConfigEditorTabla With {
                    .NombreTabla = "Entradas",
                    .ColumnaClave = "Id",
                    .ColumnasEditables = {"Fecha", "Lote", "Caducidad", "Factura", "Proveedor", "RFC", "Direccion", "Surtido", "Saldo"},
                    .ColumnasBloqueadas = {"Id", "Codigo"}
                }
            Case "SALIDAS"
                Return New ConfigEditorTabla With {
                    .NombreTabla = "Salidas",
                    .ColumnaClave = "Id",
                    .ColumnasEditables = {"Fecha", "Lote", "Caducidad", "Movimiento", "Folio", "Cedula", "Nombre", "Direccion", "Telefono", "Surtido", "Saldo"},
                    .ColumnasBloqueadas = {"Id", "Codigo"}
                }
            Case "INVENTARIO"
                Return New ConfigEditorTabla With {
                    .NombreTabla = "Inventario",
                    .ColumnaClave = "Codigo",
                    .ColumnasEditables = {"Generico", "Distintivo", "Presentacion", "AWARE", "ExistenciaActual"},
                    .ColumnasBloqueadas = {"Codigo"}
                }
            Case "PROVEEDORES"
                Return New ConfigEditorTabla With {
                    .NombreTabla = "Proveedores",
                    .ColumnaClave = "Proveedor",
                    .ColumnasEditables = {"RFC", "Direccion"},
                    .ColumnasBloqueadas = {"Proveedor"}
                }
            Case "MEDICOS"
                Return New ConfigEditorTabla With {
                    .NombreTabla = "Medicos",
                    .ColumnaClave = "Cedula",
                    .ColumnasEditables = {"NombreMed", "Calle", "NoInt", "NoExt", "Colonia", "Ciudad", "Estado", "CP", "Pais", "Tel"},
                    .ColumnasBloqueadas = {"Cedula"}
                }
            Case Else
                Return Nothing
        End Select
    End Function

    Public Sub AplicarLecturaComodaGrid(dgv As DataGridView)
        If dgv Is Nothing Then Return
        dgv.RowTemplate.Height = 32
        dgv.DefaultCellStyle.Padding = New Padding(6, 4, 6, 4)
        dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254)
        dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42)
        dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252)
        dgv.GridColor = Color.FromArgb(226, 232, 240)
        dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
    End Sub

    Public Sub PintarCeldaAwareYNumeros(e As DataGridViewCellPaintingEventArgs, dgv As DataGridView)
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return

        Dim colName As String = dgv.Columns(e.ColumnIndex).Name
        Dim valStr As String = If(e.Value Is Nothing, "", e.Value.ToString().Trim())

        If String.Equals(colName, "AWARE", StringComparison.OrdinalIgnoreCase) Then
            e.PaintBackground(e.CellBounds, True)
            Dim bg As Color = Color.FromArgb(241, 245, 249)
            Dim fg As Color = Color.FromArgb(51, 65, 85)

            Select Case valStr.ToUpper()
                Case "ACCESO", "ACCESS"
                    bg = Color.FromArgb(220, 252, 231)
                    fg = Color.FromArgb(22, 101, 52)
                Case "VIGILANCIA", "WATCH"
                    bg = Color.FromArgb(254, 243, 199)
                    fg = Color.FromArgb(146, 64, 14)
                Case "RESERVA", "RESERVE"
                    bg = Color.FromArgb(254, 226, 226)
                    fg = Color.FromArgb(153, 27, 27)
            End Select

            Dim pill As New Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + 5,
                                      Math.Max(20, e.CellBounds.Width - 12), Math.Max(16, e.CellBounds.Height - 10))
            Using br As New SolidBrush(bg)
                e.Graphics.FillRectangle(br, pill)
            End Using
            TextRenderer.DrawText(e.Graphics, valStr, New Font("Segoe UI", 8.5F, FontStyle.Bold),
                                    pill, fg, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
            e.Handled = True
        End If
    End Sub

    Public Function GuardarCorreccionFila(cfg As ConfigEditorTabla,
                                          valorClave As Object,
                                          filaOriginal As DataGridViewRow,
                                          valoresEditados As Dictionary(Of String, Object),
                                          motivoCorreccion As String,
                                          sincronizarInventario As Boolean,
                                          ByRef mensajeError As String) As Boolean
        If String.IsNullOrWhiteSpace(cfg.NombreTabla) OrElse valorClave Is Nothing Then
            mensajeError = "No hay un registro válido seleccionado para editar."
            Return False
        End If

        If Not SesionActual.EsAdmin() Then
            mensajeError = "Solo los usuarios con rol ADMIN pueden corregir registros."
            Return False
        End If

        If String.IsNullOrWhiteSpace(motivoCorreccion) Then
            mensajeError = "Captura un motivo breve de corrección para mantener el control sanitario."
            Return False
        End If

        If valoresEditados Is Nothing OrElse valoresEditados.Count = 0 Then
            mensajeError = "No hay cambios para guardar."
            Return False
        End If

        Try
            Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
                con.Open()
                Using tx As SQLiteTransaction = con.BeginTransaction()
                    Dim sets As New List(Of String)()
                    For Each kvp In valoresEditados
                        sets.Add($"{kvp.Key} = @{kvp.Key}")
                    Next

                    Dim sql As String = $"UPDATE {cfg.NombreTabla} SET {String.Join(", ", sets)} WHERE {cfg.ColumnaClave} = @clave"
                    Using cmd As New SQLiteCommand(sql, con, tx)
                        For Each kvp In valoresEditados
                            cmd.Parameters.AddWithValue("@" & kvp.Key, If(kvp.Value, DBNull.Value))
                        Next
                        cmd.Parameters.AddWithValue("@clave", valorClave)
                        cmd.ExecuteNonQuery()
                    End Using

                    ' Sincronizar existencia en Inventario si cambió Surtido en Entradas o Salidas
                    If sincronizarInventario AndAlso filaOriginal IsNot Nothing AndAlso
                       (String.Equals(cfg.NombreTabla, "Entradas", StringComparison.OrdinalIgnoreCase) OrElse
                        String.Equals(cfg.NombreTabla, "Salidas", StringComparison.OrdinalIgnoreCase)) Then

                        If valoresEditados.ContainsKey("Surtido") AndAlso filaOriginal.DataGridView.Columns.Contains("Codigo") Then
                            Dim codigoProd As String = Convert.ToString(filaOriginal.Cells("Codigo").Value).Trim()
                            Dim surtidoAnterior As Double = 0
                            Double.TryParse(Convert.ToString(filaOriginal.Cells("Surtido").Value), NumberStyles.Any, CultureInfo.CurrentCulture, surtidoAnterior)

                            Dim surtidoNuevo As Double = 0
                            Double.TryParse(Convert.ToString(valoresEditados("Surtido")), NumberStyles.Any, CultureInfo.CurrentCulture, surtidoNuevo)

                            Dim delta As Double = surtidoNuevo - surtidoAnterior
                            If Math.Abs(delta) > 0.0001 AndAlso Not String.IsNullOrEmpty(codigoProd) Then
                                Dim factor As Double = If(String.Equals(cfg.NombreTabla, "Entradas", StringComparison.OrdinalIgnoreCase), 1.0, -1.0)
                                Using cmdInv As New SQLiteCommand(
                                    "UPDATE Inventario SET ExistenciaActual = MAX(0, COALESCE(ExistenciaActual, 0) + @delta) WHERE Codigo = @cod",
                                    con, tx)
                                    cmdInv.Parameters.AddWithValue("@delta", delta * factor)
                                    cmdInv.Parameters.AddWithValue("@cod", codigoProd)
                                    cmdInv.ExecuteNonQuery()
                                End Using
                            End If
                        End If
                    End If

                    ' Bitácora de correcciones
                    Using cmdLog As New SQLiteCommand(
                        "CREATE TABLE IF NOT EXISTS AuditoriaCorrecciones (" &
                        "Id INTEGER PRIMARY KEY AUTOINCREMENT, Fecha TEXT, Usuario TEXT, Tabla TEXT, Clave TEXT, Motivo TEXT)", con, tx)
                        cmdLog.ExecuteNonQuery()
                    End Using

                    Using cmdAud As New SQLiteCommand(
                        "INSERT INTO AuditoriaCorrecciones (Fecha, Usuario, Tabla, Clave, Motivo) VALUES (@f, @u, @t, @c, @m)", con, tx)
                        cmdAud.Parameters.AddWithValue("@f", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                        cmdAud.Parameters.AddWithValue("@u", SesionActual.Usuario)
                        cmdAud.Parameters.AddWithValue("@t", cfg.NombreTabla)
                        cmdAud.Parameters.AddWithValue("@c", valorClave.ToString())
                        cmdAud.Parameters.AddWithValue("@m", motivoCorreccion.Trim())
                        cmdAud.ExecuteNonQuery()
                    End Using

                    tx.Commit()
                End Using
            End Using

            mensajeError = ""
            Return True
        Catch ex As Exception
            mensajeError = ex.Message
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Crea un panel lateral listo para acoplar a la derecha del contenedor de tablas.
    ''' </summary>
    Public Function CrearPanelEditorLateral(ancho As Integer,
                                           ByRef txtMotivoOut As TextBox,
                                           ByRef chkSyncInvOut As CheckBox,
                                           ByRef flpCamposOut As FlowLayoutPanel,
                                           ByRef btnGuardarOut As Button,
                                           ByRef btnCerrarOut As Button,
                                           ByRef lblInfoOut As Label) As Panel
        Dim pnl As New Panel With {
            .Dock = DockStyle.Right,
            .Width = ancho,
            .BackColor = Color.FromArgb(248, 250, 252),
            .Padding = New Padding(14),
            .Visible = False
        }

        Dim lblTitulo As New Label With {
            .Text = "✏️ Corrección de Registro",
            .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(15, 23, 42),
            .Dock = DockStyle.Top,
            .Height = 28
        }

        lblInfoOut = New Label With {
            .Text = "Selecciona una fila para corregir.",
            .Font = New Font("Segoe UI", 8.5F),
            .ForeColor = Color.FromArgb(100, 116, 139),
            .Dock = DockStyle.Top,
            .Height = 32
        }

        flpCamposOut = New FlowLayoutPanel With {
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .AutoScroll = True
        }

        Dim pnlPie As New Panel With {
            .Dock = DockStyle.Bottom,
            .Height = 148
        }

        Dim lblMotivo As New Label With {
            .Text = "Motivo de corrección (obligatorio):",
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(51, 65, 85),
            .Location = New Point(0, 0),
            .AutoSize = True
        }

        txtMotivoOut = New TextBox With {
            .Location = New Point(0, 20),
            .Size = New Size(ancho - 28, 46),
            .Multiline = True,
            .Font = New Font("Segoe UI", 9.0F)
        }

        chkSyncInvOut = New CheckBox With {
            .Text = "Ajustar existencia en Inventario",
            .Checked = True,
            .Font = New Font("Segoe UI", 8.5F),
            .Location = New Point(0, 72),
            .AutoSize = True
        }

        btnGuardarOut = New Button With {
            .Text = "💾 Guardar",
            .Location = New Point(0, 102),
            .Size = New Size((ancho - 36) \ 2, 36),
            .BackColor = Color.FromArgb(37, 99, 235),
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        }
        btnGuardarOut.FlatAppearance.BorderSize = 0

        btnCerrarOut = New Button With {
            .Text = "Cerrar",
            .Location = New Point(((ancho - 36) \ 2) + 8, 102),
            .Size = New Size((ancho - 36) \ 2, 36),
            .BackColor = Color.FromArgb(226, 232, 240),
            .ForeColor = Color.FromArgb(15, 23, 42),
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        }
        btnCerrarOut.FlatAppearance.BorderSize = 0

        pnlPie.Controls.AddRange({lblMotivo, txtMotivoOut, chkSyncInvOut, btnGuardarOut, btnCerrarOut})
        pnl.Controls.Add(flpCamposOut)
        pnl.Controls.Add(lblInfoOut)
        pnl.Controls.Add(lblTitulo)
        pnl.Controls.Add(pnlPie)

        Return pnl
    End Function

End Module