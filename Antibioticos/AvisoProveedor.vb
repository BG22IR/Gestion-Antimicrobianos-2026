Imports System.Data.SQLite
Imports System.IO
Imports System.Security.Cryptography
Imports System.Text

' Copia del Aviso de Funcionamiento (PDF) de cada proveedor. Es opcional.
Public Module AvisoProveedor
    Private ReadOnly Property Carpeta As String
        Get
            Return Path.Combine(ConfigDB.RutaCarpetaApp, "Avisos de proveedores")
        End Get
    End Property

    Private Function Consulta(sql As String, proveedor As String, Optional archivo As String = "") As Object
        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Using crear As New SQLiteCommand("CREATE TABLE IF NOT EXISTS AvisosProveedor (Proveedor TEXT PRIMARY KEY, Archivo TEXT)", con)
                crear.ExecuteNonQuery()
            End Using
            Using cmd As New SQLiteCommand(sql, con)
                cmd.Parameters.AddWithValue("@p", proveedor.Trim().ToUpper())
                cmd.Parameters.AddWithValue("@a", archivo)
                Return cmd.ExecuteScalar()
            End Using
        End Using
    End Function

    ' Ruta del PDF guardado, o vacío si no hay
    Public Function Archivo(proveedor As String) As String
        Dim nombre = Convert.ToString(Consulta("SELECT Archivo FROM AvisosProveedor WHERE Proveedor = @p", proveedor))
        If nombre = "" Then Return ""
        Dim ruta = Path.Combine(Carpeta, nombre)
        Return If(File.Exists(ruta), ruta, "")
    End Function

    Public Function Elegir() As String
        Using d As New OpenFileDialog With {.Filter = "Documento PDF (*.pdf)|*.pdf", .Title = "Aviso de Funcionamiento del proveedor"}
            Return If(d.ShowDialog() = DialogResult.OK, d.FileName, "")
        End Using
    End Function

    ' Guarda una copia propia; la anterior se conserva en la carpeta
    Public Sub Guardar(proveedor As String, origen As String)
        Directory.CreateDirectory(Carpeta)
        Dim huella = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(proveedor.Trim().ToUpper()))).Substring(0, 12)
        Dim nombre = $"Aviso_{huella}_{Date.Now:yyyyMMdd_HHmmss}.pdf"
        File.Copy(origen, Path.Combine(Carpeta, nombre), True)
        Consulta("INSERT OR REPLACE INTO AvisosProveedor (Proveedor, Archivo) VALUES (@p, @a)", proveedor, nombre)
    End Sub

    ' Quita la relación con el proveedor; el PDF se conserva en la carpeta
    Public Sub Quitar(proveedor As String)
        Consulta("DELETE FROM AvisosProveedor WHERE Proveedor = @p", proveedor)
    End Sub
End Module
