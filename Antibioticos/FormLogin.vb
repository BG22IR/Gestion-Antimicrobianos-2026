Imports System.Data.SQLite

Public Class FormLogin
    Private txtUsuario As New TextBox()
    Private txtPassword As New TextBox()
    Private WithEvents btnIngresar As New Button()
    Private WithEvents btnSalir As New Button()
    Private lblError As New Label()

    Private Sub FormLogin_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.Text = "Acceso al Sistema"
        Me.ClientSize = New Size(760, 460)
        Me.FormBorderStyle = FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.BackColor = Drawing.Color.White

        Dim marca As Panel = Bienvenida.PanelMarca(340, 460)
        marca.Location = New Point(0, 0)

        Dim gris = Drawing.Color.FromArgb(100, 116, 139)
        Dim lblTitulo As New Label With {.Text = "Bienvenido", .Location = New Point(400, 56), .AutoSize = True,
                                         .Font = New Font("Segoe UI", 22.0F, FontStyle.Bold), .ForeColor = Drawing.Color.FromArgb(15, 23, 42)}
        Dim lblSub As New Label With {.Text = "Inicia sesión para continuar", .Location = New Point(404, 108), .AutoSize = True,
                                      .Font = New Font("Segoe UI", 10.5F), .ForeColor = gris}
        Dim lblUser As New Label With {.Text = "Usuario", .Location = New Point(404, 154), .AutoSize = True, .Font = New Font("Segoe UI", 10.0F)}
        Dim lblPass As New Label With {.Text = "Contraseña", .Location = New Point(404, 232), .AutoSize = True, .Font = New Font("Segoe UI", 10.0F)}

        txtUsuario.Font = New Font("Segoe UI", 12.0F)
        txtPassword.Font = New Font("Segoe UI", 12.0F)
        txtPassword.UseSystemPasswordChar = True
        Dim cajaUsuario = AspectoSuave.CampoRedondeado(txtUsuario)
        Dim cajaPassword = AspectoSuave.CampoRedondeado(txtPassword)
        For Each caja In {cajaUsuario, cajaPassword}
            caja.Dock = DockStyle.None
            caja.Width = 312
        Next
        cajaUsuario.Location = New Point(404, 178)
        cajaPassword.Location = New Point(404, 256)

        lblError.Location = New Point(404, 304)
        lblError.Size = New Size(312, 22)
        lblError.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        lblError.ForeColor = Drawing.Color.FromArgb(220, 38, 38)
        lblError.Visible = False

        btnIngresar.Text = "Entrar al Sistema"
        btnIngresar.Location = New Point(404, 332)
        btnIngresar.Size = New Size(312, 46)
        btnIngresar.BackColor = Tema.Principal
        btnIngresar.ForeColor = Drawing.Color.White
        btnIngresar.Font = New Font("Segoe UI", 11.0F, FontStyle.Bold)

        btnSalir.Text = "Cancelar"
        btnSalir.Location = New Point(404, 388)
        btnSalir.Size = New Size(312, 34)
        btnSalir.BackColor = Drawing.Color.White
        btnSalir.ForeColor = gris
        btnSalir.Font = New Font("Segoe UI", 10.0F)

        For Each boton In {btnIngresar, btnSalir}
            boton.FlatStyle = FlatStyle.Flat
            boton.FlatAppearance.BorderSize = 0
            boton.Cursor = Cursors.Hand
        Next

        Me.Controls.AddRange(New Control() {marca, lblTitulo, lblSub, lblUser, cajaUsuario, lblPass, cajaPassword, lblError, btnIngresar, btnSalir})
        Me.AcceptButton = btnIngresar
        Me.CancelButton = btnSalir
        Aspecto.Preparar(Me)
        ' Centrar después de fijar el tamaño final
        Me.CenterToScreen()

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