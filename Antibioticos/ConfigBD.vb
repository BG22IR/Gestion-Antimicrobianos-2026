Imports System.Data.SQLite
Imports System.IO

Public Module ConfigDB
    Public ReadOnly RutaCarpetaApp As String = ObtenerCarpetaApp()
    Public ReadOnly RutaDB As String = Path.Combine(RutaCarpetaApp, "BaseDatos.db")
    Public ReadOnly CadenaConexion As String = $"Data Source={RutaDB};Version=3;Journal Mode=WAL;"

    Private Function ObtenerCarpetaApp() As String
        Dim carpetaPrincipal As String = "C:\Gestion de Antimicrobianos"
        Try
            If Not Directory.Exists(carpetaPrincipal) Then
                Directory.CreateDirectory(carpetaPrincipal)
            End If
            ' Comprobar que se puede escribir en la carpeta
            Dim prueba As String = Path.Combine(carpetaPrincipal, ".permiso_tmp")
            File.WriteAllText(prueba, "ok")
            File.Delete(prueba)
            Return carpetaPrincipal
        Catch
            Dim fallback As String = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Gestion de Antimicrobianos")
            Directory.CreateDirectory(fallback)
            Return fallback
        End Try
    End Function

    Public Sub InicializarBaseDatos()
        Using conexion As New SQLiteConnection(CadenaConexion)
            conexion.Open()
            Using comando As New SQLiteCommand(conexion)
                comando.CommandText = "CREATE TABLE IF NOT EXISTS Inventario (Codigo TEXT PRIMARY KEY, Generico TEXT, Distintivo TEXT, Presentacion TEXT, AWARE TEXT, ExistenciaActual REAL)"
                comando.ExecuteNonQuery()

                comando.CommandText = "CREATE TABLE IF NOT EXISTS Proveedores (Proveedor TEXT PRIMARY KEY, RFC TEXT, Direccion TEXT)"
                comando.ExecuteNonQuery()

                comando.CommandText = "CREATE TABLE IF NOT EXISTS Entradas (Id INTEGER PRIMARY KEY AUTOINCREMENT, Fecha TEXT, Codigo TEXT, Generico TEXT, Distintivo TEXT, Presentacion TEXT, AWARE TEXT, Lote TEXT, Caducidad TEXT, Existencia REAL, Surtido REAL, Saldo REAL, Factura TEXT, Proveedor TEXT, RFC TEXT, Direccion TEXT)"
                comando.ExecuteNonQuery()

                comando.CommandText = "CREATE TABLE IF NOT EXISTS Medicos (Cedula TEXT PRIMARY KEY, NombreMed TEXT, Calle TEXT, NoInt TEXT, NoExt TEXT, Colonia TEXT, Ciudad TEXT, Estado TEXT, CP TEXT, Pais TEXT, Tel TEXT)"
                comando.ExecuteNonQuery()

                comando.CommandText = "CREATE TABLE IF NOT EXISTS Salidas (Id INTEGER PRIMARY KEY AUTOINCREMENT, Fecha TEXT, Codigo TEXT, Generico TEXT, Distintivo TEXT, Presentacion TEXT, AWARE TEXT, Lote TEXT, Caducidad TEXT, Existencia REAL, Surtido REAL, Saldo REAL, Movimiento TEXT, Folio TEXT, Cedula TEXT, Nombre TEXT, Direccion TEXT, Telefono TEXT)"
                comando.ExecuteNonQuery()

                comando.CommandText = "CREATE TABLE IF NOT EXISTS Configuracion (Id INTEGER PRIMARY KEY, NombreFarmacia TEXT, Direccion TEXT, Responsable TEXT, RutaLogo TEXT)"
                comando.ExecuteNonQuery()

                comando.CommandText = "INSERT OR IGNORE INTO Configuracion (Id, NombreFarmacia, Direccion, Responsable, RutaLogo) VALUES (1, '', '', '', '')"
                comando.ExecuteNonQuery()

                comando.CommandText = "CREATE TABLE IF NOT EXISTS Usuarios (Id INTEGER PRIMARY KEY AUTOINCREMENT, Usuario TEXT UNIQUE, Password TEXT, Nombre TEXT, Rol TEXT)"
                comando.ExecuteNonQuery()

                Using cmdCount As New SQLiteCommand("SELECT COUNT(*) FROM Usuarios", conexion)
                    Dim total As Long = Convert.ToInt64(cmdCount.ExecuteScalar())
                    If total = 0 Then
                        Using cmdIns As New SQLiteCommand(
                            "INSERT INTO Usuarios (Usuario, Password, Nombre, Rol) VALUES (@u, @p, @n, @r)", conexion)
                            cmdIns.Parameters.AddWithValue("@u", "ADMIN")
                            cmdIns.Parameters.AddWithValue("@p", SeguridadHelper.HashPassword("admin123"))
                            cmdIns.Parameters.AddWithValue("@n", "Administrador General")
                            cmdIns.Parameters.AddWithValue("@r", "ADMIN")
                            cmdIns.ExecuteNonQuery()
                        End Using
                    End If
                End Using
            End Using
        End Using
    End Sub
End Module