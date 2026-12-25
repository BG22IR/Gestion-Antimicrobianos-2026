Imports System.Security.Cryptography

Public Module SeguridadHelper
    Private Const SaltSize As Integer = 16
    Private Const HashSize As Integer = 32
    Private Const Iterations As Integer = 100000

    Public Function HashPassword(password As String) As String
        Dim salt(SaltSize - 1) As Byte
        RandomNumberGenerator.Fill(salt)

        Dim hash() As Byte = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, HashSize)

        Return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}"
    End Function

    Public Function VerificarPassword(password As String, storedValue As String) As Boolean
        If String.IsNullOrEmpty(storedValue) Then Return False

        ' Compatibilidad temporal si aún existen contraseñas viejas en texto plano
        Dim partes() As String = storedValue.Split("."c)
        If partes.Length <> 3 Then
            Return String.Equals(password, storedValue, StringComparison.Ordinal)
        End If

        Dim iteraciones As Integer
        If Not Integer.TryParse(partes(0), iteraciones) Then Return False

        Dim salt() As Byte = Convert.FromBase64String(partes(1))
        Dim hashEsperado() As Byte = Convert.FromBase64String(partes(2))

        Dim hashActual() As Byte = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, iteraciones, HashAlgorithmName.SHA256, hashEsperado.Length)

        Return CryptographicOperations.FixedTimeEquals(hashActual, hashEsperado)
    End Function
End Module