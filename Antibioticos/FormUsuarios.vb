Imports System.Data.SQLite
Imports System.Drawing.Drawing2D

Public Class FormUsuarios
    Private dgvUsuarios As New DataGridView()
    Private txtUsuario As New TextBox()
    Private txtPassword As New TextBox()
    Private txtNombre As New TextBox()
    Private cmbRol As New ComboBox()

    Private WithEvents btnGuardar As New Button()
    Private WithEvents btnNuevo As New Button()
    Private WithEvents btnEliminar As New Button()
    Private idUsuarioSeleccionado As Integer = 0

    Private Sub FormUsuarios_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.Text = "Control de Usuarios y Permisos"
        Me.Size = New Size(780, 520)
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.FormBorderStyle = FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.BackColor = Drawing.Color.White

        Try
            ConfigDB.InicializarBaseDatos()
        Catch ex As Exception
            MessageBox.Show("Error al inicializar la base de datos:" & vbCrLf & ex.Message,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        ConfigurarInterfaz()
        CargarListaUsuarios()
    End Sub

    Private Sub ConfigurarInterfaz()
        Dim lblTitulo As New Label With {
            .Text = "👥 Administración de Usuarios y Roles",
            .Font = New Font("Segoe UI", 14.0F, FontStyle.Bold),
            .ForeColor = Drawing.Color.FromArgb(15, 23, 42),
            .Location = New Point(25, 15),
            .AutoSize = True
        }
        Me.Controls.Add(lblTitulo)

        ' Panel de captura (Izquierda)
        Dim pnlForm As New Panel With {
            .Location = New Point(25, 55),
            .Size = New Size(280, 400),
            .BackColor = Drawing.Color.FromArgb(248, 250, 252)
        }
        RedondearPanelBorde(pnlForm, 10, Drawing.Color.FromArgb(203, 213, 225), 1.2F)
        Me.Controls.Add(pnlForm)

        Dim lblNom As New Label With {.Text = "Nombre Completo:", .Location = New Point(15, 15), .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .AutoSize = True}
        txtNombre.Location = New Point(15, 35)
        txtNombre.Size = New Size(250, 26)
        txtNombre.Font = New Font("Segoe UI", 10.0F)

        Dim lblUser As New Label With {.Text = "Nombre de Usuario:", .Location = New Point(15, 75), .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .AutoSize = True}
        txtUsuario.Location = New Point(15, 95)
        txtUsuario.Size = New Size(250, 26)
        txtUsuario.Font = New Font("Segoe UI", 10.0F)

        Dim lblPass As New Label With {.Text = "Contraseña (vacío = conservar):", .Location = New Point(15, 135), .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .AutoSize = True}
        txtPassword.Location = New Point(15, 155)
        txtPassword.Size = New Size(250, 26)
        txtPassword.Font = New Font("Segoe UI", 10.0F)
        txtPassword.UseSystemPasswordChar = True

        Dim lblRol As New Label With {.Text = "Rol / Nivel de Acceso:", .Location = New Point(15, 195), .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .AutoSize = True}
        cmbRol.Location = New Point(15, 215)
        cmbRol.Size = New Size(250, 26)
        cmbRol.Font = New Font("Segoe UI", 10.0F)
        cmbRol.DropDownStyle = ComboBoxStyle.DropDownList
        cmbRol.Items.AddRange(New String() {"ADMIN", "USUARIO"})
        cmbRol.SelectedIndex = 1

        btnGuardar.Text = "💾 Guardar Usuario"
        btnGuardar.Location = New Point(15, 270)
        btnGuardar.Size = New Size(250, 36)
        btnGuardar.BackColor = Drawing.Color.FromArgb(0, 102, 204)
        btnGuardar.ForeColor = Drawing.Color.White
        btnGuardar.Font = New Font("Segoe UI", 9.5F, FontStyle.Bold)
        btnGuardar.FlatStyle = FlatStyle.Flat
        btnGuardar.FlatAppearance.BorderSize = 0
        btnGuardar.Cursor = Cursors.Hand

        btnNuevo.Text = "➕ Nuevo / Limpiar"
        btnNuevo.Location = New Point(15, 312)
        btnNuevo.Size = New Size(120, 32)
        btnNuevo.BackColor = Drawing.Color.FromArgb(226, 232, 240)
        btnNuevo.ForeColor = Drawing.Color.FromArgb(15, 23, 42)
        btnNuevo.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        btnNuevo.FlatStyle = FlatStyle.Flat
        btnNuevo.FlatAppearance.BorderSize = 0
        btnNuevo.Cursor = Cursors.Hand

        btnEliminar.Text = "🗑 Eliminar"
        btnEliminar.Location = New Point(145, 312)
        btnEliminar.Size = New Size(120, 32)
        btnEliminar.BackColor = Drawing.Color.FromArgb(254, 226, 226)
        btnEliminar.ForeColor = Drawing.Color.FromArgb(185, 28, 28)
        btnEliminar.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        btnEliminar.FlatStyle = FlatStyle.Flat
        btnEliminar.FlatAppearance.BorderSize = 0
        btnEliminar.Cursor = Cursors.Hand

        pnlForm.Controls.Add(lblNom)
        pnlForm.Controls.Add(txtNombre)
        pnlForm.Controls.Add(lblUser)
        pnlForm.Controls.Add(txtUsuario)
        pnlForm.Controls.Add(lblPass)
        pnlForm.Controls.Add(txtPassword)
        pnlForm.Controls.Add(lblRol)
        pnlForm.Controls.Add(cmbRol)
        pnlForm.Controls.Add(btnGuardar)
        pnlForm.Controls.Add(btnNuevo)
        pnlForm.Controls.Add(btnEliminar)

        ' Tabla de Usuarios (Derecha)
        dgvUsuarios.Location = New Point(320, 55)
        dgvUsuarios.Size = New Size(420, 400)
        dgvUsuarios.BackgroundColor = Drawing.Color.White
        dgvUsuarios.BorderStyle = BorderStyle.None
        dgvUsuarios.RowHeadersVisible = False
        dgvUsuarios.AllowUserToAddRows = False
        dgvUsuarios.AllowUserToDeleteRows = False
        dgvUsuarios.ReadOnly = True
        dgvUsuarios.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        dgvUsuarios.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvUsuarios.EnableHeadersVisualStyles = False
        dgvUsuarios.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        dgvUsuarios.ColumnHeadersDefaultCellStyle.BackColor = Drawing.Color.FromArgb(15, 23, 42)
        dgvUsuarios.ColumnHeadersDefaultCellStyle.ForeColor = Drawing.Color.White
        dgvUsuarios.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)
        dgvUsuarios.ColumnHeadersHeight = 40
        dgvUsuarios.RowTemplate.Height = 32
        dgvUsuarios.AlternatingRowsDefaultCellStyle.BackColor = Drawing.Color.FromArgb(248, 250, 252)

        AddHandler dgvUsuarios.CellClick, AddressOf dgvUsuarios_CellClick
        Me.Controls.Add(dgvUsuarios)
    End Sub

    Private Sub RedondearPanelBorde(pnl As Panel, radio As Integer, colorBorde As Color, grosor As Single)
        AddHandler pnl.Paint, Sub(s, e)
                                  e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                                  Dim rect As New Rectangle(0, 0, pnl.Width - 1, pnl.Height - 1)
                                  Using path As New GraphicsPath()
                                      Dim d As Integer = radio * 2
                                      path.AddArc(rect.X, rect.Y, d, d, 180, 90)
                                      path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90)
                                      path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90)
                                      path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90)
                                      path.CloseFigure()
                                      Using pen As New Pen(colorBorde, grosor)
                                          e.Graphics.DrawPath(pen, path)
                                      End Using
                                  End Using
                              End Sub
    End Sub

    Private Sub CargarListaUsuarios()
        Try
            Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
                con.Open()
                Dim sql As String = "SELECT Id, Usuario, Nombre, Rol FROM Usuarios ORDER BY Id"
                Using da As New SQLiteDataAdapter(sql, con)
                    Dim dt As New DataTable()
                    da.Fill(dt)
                    dgvUsuarios.DataSource = dt
                    If dgvUsuarios.Columns.Contains("Id") Then
                        dgvUsuarios.Columns("Id").Width = 45
                    End If
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error al cargar la lista de usuarios:" & vbCrLf & ex.Message,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub dgvUsuarios_CellClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 OrElse dgvUsuarios.Rows.Count = 0 Then Return

        Dim fila As DataGridViewRow = dgvUsuarios.Rows(e.RowIndex)
        idUsuarioSeleccionado = Convert.ToInt32(fila.Cells("Id").Value)
        txtUsuario.Text = fila.Cells("Usuario").Value.ToString()
        txtNombre.Text = If(IsDBNull(fila.Cells("Nombre").Value), "", fila.Cells("Nombre").Value.ToString())
        txtPassword.Clear()

        Dim rol As String = If(IsDBNull(fila.Cells("Rol").Value), "USUARIO", fila.Cells("Rol").Value.ToString().ToUpper())
        If cmbRol.Items.Contains(rol) Then
            cmbRol.SelectedItem = rol
        Else
            cmbRol.SelectedIndex = 1
        End If
    End Sub

    Private Sub LimpiarFormulario()
        idUsuarioSeleccionado = 0
        txtNombre.Clear()
        txtUsuario.Clear()
        txtPassword.Clear()
        cmbRol.SelectedIndex = 1
        txtNombre.Focus()
    End Sub

    Private Sub btnNuevo_Click(sender As Object, e As EventArgs) Handles btnNuevo.Click
        LimpiarFormulario()
    End Sub

    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        Dim nombre As String = txtNombre.Text.Trim()
        Dim usuario As String = txtUsuario.Text.Trim().ToUpper()
        Dim pass As String = txtPassword.Text
        Dim rol As String = If(cmbRol.SelectedItem IsNot Nothing, cmbRol.SelectedItem.ToString().ToUpper(), "USUARIO")

        If usuario = "" Then
            MessageBox.Show("El nombre de usuario es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtUsuario.Focus()
            Return
        End If

        If idUsuarioSeleccionado = 0 AndAlso pass = "" Then
            MessageBox.Show("Debes ingresar una contraseña para el nuevo usuario.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtPassword.Focus()
            Return
        End If

        Try
            Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
                con.Open()

                If idUsuarioSeleccionado = 0 Then
                    Dim sqlInsert As String = "INSERT INTO Usuarios (Usuario, Password, Nombre, Rol) VALUES (@u, @p, @n, @r)"
                    Using cmd As New SQLiteCommand(sqlInsert, con)
                        cmd.Parameters.AddWithValue("@u", usuario)
                        cmd.Parameters.AddWithValue("@p", SeguridadHelper.HashPassword(pass))
                        cmd.Parameters.AddWithValue("@n", nombre)
                        cmd.Parameters.AddWithValue("@r", rol)
                        cmd.ExecuteNonQuery()
                    End Using
                    MessageBox.Show("Usuario creado correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    If pass <> "" Then
                        Dim sqlUpdateConPass As String = "UPDATE Usuarios SET Usuario = @u, Password = @p, Nombre = @n, Rol = @r WHERE Id = @id"
                        Using cmd As New SQLiteCommand(sqlUpdateConPass, con)
                            cmd.Parameters.AddWithValue("@u", usuario)
                            cmd.Parameters.AddWithValue("@p", SeguridadHelper.HashPassword(pass))
                            cmd.Parameters.AddWithValue("@n", nombre)
                            cmd.Parameters.AddWithValue("@r", rol)
                            cmd.Parameters.AddWithValue("@id", idUsuarioSeleccionado)
                            cmd.ExecuteNonQuery()
                        End Using
                    Else
                        Dim sqlUpdateSinPass As String = "UPDATE Usuarios SET Usuario = @u, Nombre = @n, Rol = @r WHERE Id = @id"
                        Using cmd As New SQLiteCommand(sqlUpdateSinPass, con)
                            cmd.Parameters.AddWithValue("@u", usuario)
                            cmd.Parameters.AddWithValue("@n", nombre)
                            cmd.Parameters.AddWithValue("@r", rol)
                            cmd.Parameters.AddWithValue("@id", idUsuarioSeleccionado)
                            cmd.ExecuteNonQuery()
                        End Using
                    End If
                    MessageBox.Show("Usuario actualizado correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End Using

            LimpiarFormulario()
            CargarListaUsuarios()
        Catch ex As SQLiteException When ex.Message.Contains("UNIQUE")
            MessageBox.Show("Ese nombre de usuario ya existe. Elige otro.", "Usuario Duplicado", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Catch ex As Exception
            MessageBox.Show("Error al guardar usuario:" & vbCrLf & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub btnEliminar_Click(sender As Object, e As EventArgs) Handles btnEliminar.Click
        If idUsuarioSeleccionado = 0 Then
            MessageBox.Show("Selecciona un usuario de la tabla para eliminar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        If idUsuarioSeleccionado = SesionActual.IdUsuario Then
            MessageBox.Show("No puedes eliminar el usuario con el que iniciaste sesión.", "Operación No Permitida", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If MessageBox.Show($"¿Seguro que deseas eliminar al usuario '{txtUsuario.Text}'?",
                           "Confirmar Eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
            Return
        End If

        Try
            Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
                con.Open()
                Using cmd As New SQLiteCommand("DELETE FROM Usuarios WHERE Id = @id", con)
                    cmd.Parameters.AddWithValue("@id", idUsuarioSeleccionado)
                    cmd.ExecuteNonQuery()
                End Using
            End Using

            MessageBox.Show("Usuario eliminado correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information)
            LimpiarFormulario()
            CargarListaUsuarios()
        Catch ex As Exception
            MessageBox.Show("Error al eliminar usuario:" & vbCrLf & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
End Class