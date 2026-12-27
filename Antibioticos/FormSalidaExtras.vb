Imports System.Data.SQLite

' Campos de Destrucción y Devolución. Se guardan en las columnas que ya existen en Salidas:
'   Destrucción: Folio = folio interno · Nombre = motivo · Dirección = destinatario · Cédula = manifiesto
'   Devolución:  Folio = folio interno · Nombre = proveedor, RFC y motivo · Cédula = factura de origen · Dirección = domicilio
Partial Public Class FormSalida
    Private ReadOnly txtFolioDes As New TextBox()
    Private ReadOnly txtMotivoDes As New TextBox()
    Private ReadOnly txtDestino As New TextBox()
    Private ReadOnly txtManifiesto As New TextBox()
    Private ReadOnly txtFolioDev As New TextBox()
    Private ReadOnly cmbProvDev As New ComboBox()
    Private ReadOnly txtRfcDev As New TextBox()
    Private ReadOnly txtDirDev As New TextBox()
    Private ReadOnly txtFacturaDev As New TextBox()
    Private ReadOnly txtMotivoDev As New TextBox()
    Private grpDes As GroupBox
    Private grpDev As GroupBox

    Private ReadOnly Property EsDestruccion As Boolean
        Get
            Return cmbMovimiento.Text.StartsWith("Destru")
        End Get
    End Property

    Private ReadOnly Property EsDevolucion As Boolean
        Get
            Return cmbMovimiento.Text.StartsWith("Devol")
        End Get
    End Property

    Private Function GrupoDestruccion() As GroupBox
        grpDes = Grupo("III. Datos de la destrucción",
                       Campo("Folio de la hoja de destrucción *", txtFolioDes), Campo("Motivo *", txtMotivoDes),
                       Campo("Destinatario", txtDestino), Campo("Folio de manifiesto", txtManifiesto))
        Return grpDes
    End Function

    Private Function GrupoDevolucion() As GroupBox
        grpDev = Grupo("III. Datos de la devolución",
                       Campo("Folio interno *", txtFolioDev), Campo("Proveedor *", cmbProvDev),
                       Campo("RFC *", txtRfcDev), Campo("Domicilio *", txtDirDev),
                       Campo("Factura de origen *", txtFacturaDev), Campo("Motivo *", txtMotivoDev))
        Return grpDev
    End Function

    Private Sub PrepararExtras()
        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Using cmd As New SQLiteCommand("SELECT Proveedor FROM Proveedores ORDER BY Proveedor", con)
                Using r = cmd.ExecuteReader()
                    While r.Read()
                        cmbProvDev.Items.Add(r(0).ToString())
                    End While
                End Using
            End Using
        End Using
        AddHandler cmbProvDev.SelectedIndexChanged, AddressOf LlenarProveedor
        AddHandler cmbMovimiento.SelectedIndexChanged, Sub(s, e) MostrarGrupos()
        MostrarGrupos()
    End Sub

    Private Sub MostrarGrupos()
        grpDes.Visible = EsDestruccion
        grpDev.Visible = EsDevolucion
    End Sub

    Private Sub LlenarProveedor(sender As Object, e As EventArgs)
        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Using cmd As New SQLiteCommand("SELECT RFC, Direccion FROM Proveedores WHERE Proveedor = @p", con)
                cmd.Parameters.AddWithValue("@p", cmbProvDev.Text)
                Using r = cmd.ExecuteReader()
                    If r.Read() Then
                        txtRfcDev.Text = r("RFC").ToString()
                        txtDirDev.Text = r("Direccion").ToString()
                    End If
                End Using
            End Using
        End Using
    End Sub

    Private Function ExtrasCompletos() As Boolean
        If EsDestruccion Then Return Completos(Campo("Folio de destrucción", txtFolioDes), Campo("Motivo", txtMotivoDes))
        If EsDevolucion Then
            Return Completos(Campo("Folio interno", txtFolioDev), Campo("Proveedor", cmbProvDev), Campo("RFC", txtRfcDev),
                             Campo("Domicilio", txtDirDev), Campo("Factura de origen", txtFacturaDev), Campo("Motivo", txtMotivoDev))
        End If
        Return True
    End Function

    Private folioAsignado As String = ""

    Private ReadOnly Property EsRetenida As Boolean
        Get
            Return cmbMovimiento.Text = "Salida con Receta Retenida"
        End Get
    End Property

    ' En receta retenida el folio lo pone el sistema
    Private Sub MostrarFolio()
        txtFolio.ReadOnly = EsRetenida
        txtFolio.TabStop = Not EsRetenida
        txtFolio.Text = If(EsRetenida, FolioReceta.Proximo(), "")
    End Sub

    Private Function ValorFolio() As String
        If EsRetenida Then Return folioAsignado
        If EsDestruccion Then Return txtFolioDes.Text.Trim()
        If EsDevolucion Then Return txtFolioDev.Text.Trim()
        Return txtFolio.Text.Trim()
    End Function

    Private Function ValorCedula() As String
        If EsDestruccion Then Return txtManifiesto.Text.Trim()
        If EsDevolucion Then Return txtFacturaDev.Text.Trim()
        Return cmbCedula.Text.Trim()
    End Function

    Private Function ValorNombre() As String
        If EsDestruccion Then Return "MOTIVO: " & txtMotivoDes.Text.Trim().ToUpper()
        If EsDevolucion Then
            Return $"{cmbProvDev.Text.Trim()} (RFC: {txtRfcDev.Text.Trim()}) - MOTIVO: {txtMotivoDev.Text.Trim()}".ToUpper()
        End If
        Return cmbNombreMed.Text.Trim().ToUpper()
    End Function

    Private Function ValorDireccion() As String
        If EsDestruccion Then Return txtDestino.Text.Trim().ToUpper()
        If EsDevolucion Then Return txtDirDev.Text.Trim().ToUpper()
        Return String.Join(" ", {txtCalle.Text, txtNoExt.Text, txtNoInt.Text, txtColonia.Text, txtCiudad.Text}.Where(Function(t) t.Trim() <> "")).ToUpper()
    End Function

    Private Sub LimpiarExtras()
        For Each c As Control In New Control() {txtFolioDes, txtMotivoDes, txtDestino, txtManifiesto, txtFolioDev, txtRfcDev, txtDirDev, txtFacturaDev, txtMotivoDev, cmbProvDev}
            c.Text = ""
        Next
    End Sub
End Class
