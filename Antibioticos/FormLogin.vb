Imports System.Data.SQLite

Public Class FormLogin
    Private txtUsuario As New TextBox()
    Private txtPassword As New TextBox()
    Private WithEvents btnIngresar As New Button()
    Private WithEvents btnSalir As New Button()
    Private lblError As New Label()

    Private Sub FormLogin_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.Text = "Acceso al Sistema"
        Me.ClientSize = New Size(406, 440)
        Me.FormBorderStyle = FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.BackColor = Drawing.Color.White

        Dim pnlCard As New Panel With {
            .Size = New Size(350, 390),
            .BackColor = Drawing.Color.FromArgb(248, 250, 252)
        }
        pnlCard.Location = New Point((Me.ClientSize.Width - pnlCard.Width) \ 2, (Me.ClientSize.Height - pnlCard.Height) \ 2)
        Me.Controls.Add(pnlCard)

        Dim lblIcono As New Label With {
            .Text = "🔐",
            .Font = New Font("Segoe UI", 32.0F),
            .Size = New Size(350, 55),
            .Location = New Point(0, 15),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        Dim lblTitulo As New Label With {
            .Text = "Iniciar Sesión",
            .Font = New Font("Segoe UI", 16.0F, FontStyle.Bold),
            .ForeColor = Drawing.Color.FromArgb(15, 23, 42),
            .Size = New Size(350, 30),
            .Location = New Point(0, 75),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        Dim lblSub As New Label With {
            .Text = "Ingresa tus credenciales para continuar",
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
            .ForeColor = Drawing.Color.FromArgb(100, 116, 139),
            .Size = New Size(350, 20),
            .Location = New Point(0, 105),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        Dim lblUser As New Label With {
            .Text = "Usuario:",
            .Location = New Point(30, 135),
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
            .AutoSize = True
        }
        txtUsuario.Location = New Point(30, 158)
        txtUsuario.Size = New Size(290, 30)
        txtUsuario.Font = New Font("Segoe UI", 11.0F)

        Dim lblPass As New Label With {
            .Text = "Contraseña:",
            .Location = New Point(30, 200),
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
            .AutoSize = True
        }
        txtPassword.Location = New Point(30, 223)
        txtPassword.Size = New Size(290, 30)
        txtPassword.Font = New Font("Segoe UI", 11.0F)
        txtPassword.UseSystemPasswordChar = True

        lblError.Location = New Point(30, 258)
        lblError.Size = New Size(290, 22)
        lblError.Font = New Font("Segoe UI", 8.5F, FontStyle.Bold)
        lblError.ForeColor = Drawing.Color.FromArgb(220, 38, 38)
        lblError.TextAlign = ContentAlignment.MiddleCenter
        lblError.Visible = False

        btnIngresar.Text = "Entrar al Sistema"
        btnIngresar.Location = New Point(30, 285)
        btnIngresar.Size = New Size(290, 42)
        btnIngresar.BackColor = Drawing.Color.FromArgb(0, 102, 204)
        btnIngresar.ForeColor = Drawing.Color.White
        btnIngresar.Font = New Font("Segoe UI", 10.5F, FontStyle.Bold)
        btnIngresar.FlatStyle = FlatStyle.Flat
        btnIngresar.FlatAppearance.BorderSize = 0
        btnIngresar.Cursor = Cursors.Hand

        btnSalir.Text = "Cancelar"
        btnSalir.Location = New Point(30, 335)
        btnSalir.Size = New Size(290, 32)
        btnSalir.BackColor = Drawing.Color.Transparent
        btnSalir.ForeColor = Drawing.Color.FromArgb(100, 116, 139)
        btnSalir.Font = New Font("Segoe UI", 9.5F)
        btnSalir.FlatStyle = FlatStyle.Flat
        btnSalir.FlatAppearance.BorderSize = 0
        btnSalir.Cursor = Cursors.Hand

        pnlCard.Controls.Add(lblIcono)
        pnlCard.Controls.Add(lblTitulo)
        pnlCard.Controls.Add(lblSub)
        pnlCard.Controls.Add(lblUser)
        pnlCard.Controls.Add(txtUsuario)
        pnlCard.Controls.Add(lblPass)
        pnlCard.Controls.Add(txtPassword)
        pnlCard.Controls.Add(lblError)
        pnlCard.Controls.Add(btnIngresar)
        pnlCard.Controls.Add(btnSalir)

        Me.AcceptButton = btnIngresar
        Me.CancelButton = btnSalir

        Try
            ConfigDB.InicializarBaseDatos()
        Catch ex As Exception
            MessageBox.Show(
                "Error al inicializar la base de datos:" & vbCrLf & ex.Message,
                "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub FormLogin_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        txtUsuario.Focus()
    End Sub

    Private Sub btnIngresar_Click(sender As Object, e As EventArgs) Handles btnIngresar.Click
        lblError.Visible = False

        Dim user As String = txtUsuario.Text.Trim()
        Dim pass As String = txtPassword.Text

        If user = "" OrElse pass = "" Then
            lblError.Text = "Ingresa usuario y contraseña."
            lblError.Visible = True
            If user = "" Then
                txtUsuario.Focus()
            Else
                txtPassword.Focus()
            End If
            Return
        End If

        Try
            Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
                con.Open()

                Dim consulta As String = "SELECT Id, Usuario, Nombre, Rol, Password FROM Usuarios WHERE UPPER(Usuario) = @u LIMIT 1"
                Using cmd As New SQLiteCommand(consulta, con)
                    cmd.Parameters.AddWithValue("@u", user.ToUpper())

                    Using lector As SQLiteDataReader = cmd.ExecuteReader()
                        If lector.Read() Then
                            Dim passGuardada As String = lector("Password").ToString()
                            If SeguridadHelper.VerificarPassword(pass, passGuardada) Then
                                Dim idUsuario As Integer = Convert.ToInt32(lector("Id"))
                                ' Contraseñas de fábrica o en texto plano deben cambiarse
                                If pass = "admin" OrElse pass = "admin123" OrElse passGuardada.Split("."c).Length <> 3 Then
                                    If Not CambiarPassword(idUsuario) Then Return
                                End If

                                SesionActual.IdUsuario = Convert.ToInt32(lector("Id"))
                                SesionActual.Usuario = lector("Usuario").ToString()
                                SesionActual.NombreCompleto = If(IsDBNull(lector("Nombre")), "", lector("Nombre").ToString())
                                SesionActual.Rol = If(IsDBNull(lector("Rol")), "", lector("Rol").ToString().ToUpper())

                                Me.DialogResult = DialogResult.OK
                                Me.Close()
                                Return
                            End If
                        End If

                        txtPassword.Clear()
                        txtPassword.Focus()
                        lblError.Text = "Credenciales incorrectas."
                        lblError.Visible = True
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show(
                "Error al validar el acceso en la base de datos:" & vbCrLf & vbCrLf &
                ex.Message,
                "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Function CambiarPassword(idUsuario As Integer) As Boolean
        Dim nueva As String = InputBox("Por seguridad, escribe una contraseña nueva (mínimo 8 caracteres)." & vbCrLf &
                                       "Nota: se verá en pantalla mientras la escribes.", "Cambiar contraseña")
        If nueva = "" Then Return False
        If nueva.Length < 8 OrElse nueva = "admin123" OrElse
           nueva <> InputBox("Escríbela otra vez para confirmar.", "Cambiar contraseña") Then
            MessageBox.Show("La contraseña es muy corta o no coincide. Vuelve a iniciar sesión para intentarlo.")
            Return False
        End If

        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Using cmd As New SQLiteCommand("UPDATE Usuarios SET Password = @p WHERE Id = @id", con)
                cmd.Parameters.AddWithValue("@p", SeguridadHelper.HashPassword(nueva))
                cmd.Parameters.AddWithValue("@id", idUsuario)
                cmd.ExecuteNonQuery()
            End Using
        End Using
        Return True
    End Function

    Private Sub btnSalir_Click(sender As Object, e As EventArgs) Handles btnSalir.Click
        Me.DialogResult = DialogResult.Cancel
        Me.Close()
    End Sub
End Class