Imports System.IO
Imports Microsoft.Web.WebView2.WinForms

' Muestra un PDF dentro del programa, sin depender del visor configurado en Windows.
Public Class FormVisorPdf
    Inherits Form

    Private ReadOnly visor As New WebView2 With {.Dock = DockStyle.Fill}
    Private ReadOnly ruta As String

    Public Sub New(archivo As String)
        ruta = archivo
        visor.CreationProperties = New CoreWebView2CreationProperties With {
            .UserDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GestionAntimicrobianos", "Visor")}
        Controls.Add(visor)
    End Sub

    Protected Overrides Async Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Try
            Await visor.EnsureCoreWebView2Async()
            visor.CoreWebView2.Navigate(New Uri(ruta).AbsoluteUri)
        Catch ex As Exception
            If Not IsDisposed Then MessageBox.Show("No se pudo abrir el visor. Falta o falla Microsoft Edge WebView2 Runtime." & vbCrLf & ex.Message, "Visor de PDF")
        End Try
    End Sub
End Class
