Imports System.Globalization
Imports System.IO
Imports System.Management
Imports System.Security.Cryptography
Imports System.Text
Imports Microsoft.Win32

Public Class LicenciaManager

    ' =========================================================================
    ' CLAVE SECRETA MAESTRA (Firma Criptográfica)
    ' Nota: Para máxima seguridad comercial, en un siguiente paso puedes migrar
    ' la verificación a clave pública RSA (dejando la clave privada solo en tu generador).
    ' =========================================================================
    Private Const MasterSecretKey As String = "ADN_FARMACIAS_SECRET_KEY_@2026#MX_SECURE"

    Private Shared ReadOnly RutaArchivoLic As String = Path.Combine(Application.StartupPath, "licencia.lic")

    ' Propiedades de la licencia activa
    Public Shared Property HardwareIDActual As String = ""
    Public Shared Property TipoLicencia As String = ""
    Public Shared Property FechaVencimiento As String = ""

    ''' <summary>
    ''' Extrae el Hardware ID corto de 8 caracteres (CPU + Motherboard).
    ''' Si WMI falla, usa MachineGuid de Windows (no cambia si el usuario cambia de cuenta o renombra la PC).
    ''' Formato: ADN-XXXX-XXXX
    ''' </summary>
    Public Shared Function ObtenerHardwareID() As String
        Dim idHardware As String = ""

        Try
            Using mbs As New ManagementObjectSearcher("Select ProcessorId From Win32_processor")
                For Each mo As ManagementObject In mbs.Get()
                    If mo("ProcessorId") IsNot Nothing Then
                        idHardware &= mo("ProcessorId").ToString().Trim()
                        Exit For
                    End If
                Next
            End Using

            Using mbsBoard As New ManagementObjectSearcher("Select SerialNumber From Win32_BaseBoard")
                For Each mo As ManagementObject In mbsBoard.Get()
                    If mo("SerialNumber") IsNot Nothing Then
                        idHardware &= "-" & mo("SerialNumber").ToString().Trim()
                        Exit For
                    End If
                Next
            End Using
        Catch ex As Exception
            idHardware = ""
        End Try

        ' Fallback estable a nivel de equipo (no depende del usuario ni del nombre de PC)
        If String.IsNullOrWhiteSpace(idHardware) OrElse idHardware = "-" Then
            Try
                Using key As RegistryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\Microsoft\Cryptography")
                    If key IsNot Nothing Then
                        Dim guid As Object = key.GetValue("MachineGuid")
                        If guid IsNot Nothing Then
                            idHardware = guid.ToString().Trim()
                        End If
                    End If
                End Using
            Catch
                idHardware = ""
            End Try
        End If

        If String.IsNullOrWhiteSpace(idHardware) Then
            idHardware = Environment.MachineName & "-DEFAULT-ADN"
        End If

        Using sha As SHA256 = SHA256.Create()
            Dim hashBytes() As Byte = sha.ComputeHash(Encoding.UTF8.GetBytes(idHardware))
            Dim hashStr As String = BitConverter.ToString(hashBytes).Replace("-", "").Substring(0, 8).ToUpper()
            HardwareIDActual = "ADN-" & hashStr.Substring(0, 4) & "-" & hashStr.Substring(4, 4)
            Return HardwareIDActual
        End Using
    End Function

    ''' <summary>
    ''' Valida la licencia registrada en disco.
    ''' </summary>
    Public Shared Function ValidarLicenciaActual(ByRef mensajeError As String) As Boolean
        Try
            If Not File.Exists(RutaArchivoLic) Then
                mensajeError = "No se encontró ninguna licencia registrada en este equipo."
                Return False
            End If

            Dim serialGuardado As String = File.ReadAllText(RutaArchivoLic).Trim()
            Return ValidarSerial(serialGuardado, mensajeError)
        Catch ex As Exception
            mensajeError = "No se pudo leer el archivo de licencia: " & ex.Message
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Valida el Serial corto (ADN-XXXX-XXXX-YYMMDD-CCCCCCCC).
    ''' </summary>
    Public Shared Function ValidarSerial(serialKey As String, ByRef mensajeError As String) As Boolean
        Try
            If String.IsNullOrWhiteSpace(serialKey) Then
                mensajeError = "El número de serie está vacío."
                Return False
            End If

            Dim clean As String = serialKey.Replace(" ", "").Replace("-", "").Replace(vbCr, "").Replace(vbLf, "").Trim().ToUpper()

            ' Estructura: ADN (3) + HWID (8) + FECHA (6) + CHECKSUM (8) = 25 caracteres
            If Not clean.StartsWith("ADN") OrElse clean.Length <> 25 Then
                mensajeError = "El número de serie es inválido o está incompleto."
                Return False
            End If

            Dim hwidInKey As String = clean.Substring(3, 8)
            Dim expInKey As String = clean.Substring(11, 6)
            Dim sigInKey As String = clean.Substring(17, 8)

            ' 1. Verificar firma HMAC-SHA256 en tiempo constante
            Dim payload As String = hwidInKey & "-" & expInKey
            If Not VerificarFirma(payload, sigInKey) Then
                mensajeError = "La firma del número de serie no es auténtica o fue alterada."
                Return False
            End If

            ' 2. Verificar que pertenezca a esta computadora
            Dim hwidActual As String = ObtenerHardwareID().Replace("-", "").Replace("ADN", "").Trim().ToUpper()
            If hwidInKey <> hwidActual Then
                mensajeError = "Este número de serie fue generado para otra computadora."
                Return False
            End If

            ' 3. Comprobar vigencia
            If expInKey = "999999" Then
                TipoLicencia = "VITALICIA"
                FechaVencimiento = "PERPETUA (Sin límite)"
            Else
                TipoLicencia = "SUSCRIPCIÓN"
                Dim fechaLimite As Date
                If Not Date.TryParseExact("20" & expInKey, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, fechaLimite) Then
                    mensajeError = "La fecha de vencimiento del número de serie no es válida."
                    Return False
                End If

                FechaVencimiento = fechaLimite.ToString("dd/MM/yyyy")

                If DateTime.Now.Date > fechaLimite Then
                    mensajeError = "Tu suscripción expiró el " & FechaVencimiento & ". Por favor renueva tu clave."
                    Return False
                End If
            End If

            mensajeError = ""
            Return True

        Catch ex As Exception
            mensajeError = "Error al procesar el serial: " & ex.Message
            Return False
        End Try
    End Function

    Private Shared Function VerificarFirma(payload As String, sigInKey As String) As Boolean
        Dim sigBytes() As Byte
        Using hmac As New HMACSHA256(Encoding.UTF8.GetBytes(MasterSecretKey))
            sigBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))
        End Using

        Dim sigEsperada As String = BitConverter.ToString(sigBytes).Replace("-", "").Substring(0, 8).ToUpper()
        Dim expectedBytes() As Byte = Encoding.UTF8.GetBytes(sigEsperada)
        Dim actualBytes() As Byte = Encoding.UTF8.GetBytes(sigInKey.ToUpper())

        Return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes)
    End Function

    Public Shared Sub GuardarLicencia(serialKey As String)
        Dim clean As String = serialKey.Replace(vbCr, "").Replace(vbLf, "").Trim().ToUpper()
        File.WriteAllText(RutaArchivoLic, clean, Encoding.UTF8)
    End Sub

End Class