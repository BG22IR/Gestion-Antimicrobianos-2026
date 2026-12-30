Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Data.SQLite
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Data
Imports System.Windows.Media.Imaging

Public Class Entrada
    Public Property Fecha As String
    Public Property Orden As Date
    Public Property Codigo As String
    Public Property Generico As String
    Public Property Distintivo As String
    Public Property Presentacion As String
    Public Property Aware As String
    Public Property Lote As String
    Public Property Caducidad As String
    Public Property Piezas As String
    Public Property Factura As String
    Public Property Proveedor As String

    Public ReadOnly Property Fondo As String
        Get
            Return If(Aware.StartsWith("ACCE"), "#DCFCE7", If(Aware.StartsWith("VIGI"), "#FEF3C7", If(Aware.StartsWith("RESE"), "#FEE2E2", "#F1F5F9")))
        End Get
    End Property

    Public ReadOnly Property Letra As String
        Get
            Return If(Aware.StartsWith("ACCE"), "#15803D", If(Aware.StartsWith("VIGI"), "#B45309", If(Aware.StartsWith("RESE"), "#B91C1C", "#475569")))
        End Get
    End Property
End Class

Class MainWindow
    Private vista As ICollectionView
    Private grupo As String = ""

    Public Sub New()
        InitializeComponent()
        Try
            Cargar(CopiaDePrueba())
        Catch ex As Exception
            MessageBox.Show("No se pudieron cargar los datos de prueba: " & ex.Message, "Piloto WPF")
        End Try
    End Sub

    ' El piloto trabaja con una copia; la base real solo se lee la primera vez
    Private Function CopiaDePrueba() As String
        Dim local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        Dim carpeta = Path.Combine(local, "AntimicrobianosWPF-Pruebas")
        Dim copia = Path.Combine(carpeta, "BaseDatos.db")
        If File.Exists(copia) Then Return copia

        Dim real = {"C:\Gestion de Antimicrobianos\BaseDatos.db", Path.Combine(local, "Gestion de Antimicrobianos", "BaseDatos.db")}.
            FirstOrDefault(Function(r) File.Exists(r))
        If real Is Nothing Then Throw New FileNotFoundException("No se encontró la base de datos actual.")

        Directory.CreateDirectory(carpeta)
        Using origen As New SQLiteConnection($"Data Source={real};Read Only=True;Pooling=False"),
              destino As New SQLiteConnection($"Data Source={copia};Pooling=False")
            origen.Open()
            destino.Open()
            origen.BackupDatabase(destino, "main", "main", -1, Nothing, 0)
        End Using
        Return copia
    End Function

    Private Sub Cargar(ruta As String)
        Dim lista As New List(Of Entrada)
        Using con As New SQLiteConnection($"Data Source={ruta};Read Only=True")
            con.Open()
            Using cmd As New SQLiteCommand("SELECT * FROM Entradas", con), r = cmd.ExecuteReader()
                While r.Read()
                    Dim fecha = r("Fecha").ToString()
                    Dim orden As Date
                    Date.TryParseExact(fecha, {"dd/MM/yyyy HH:mm", "dd/MM/yyyy"}, CultureInfo.InvariantCulture, DateTimeStyles.None, orden)
                    lista.Add(New Entrada With {.Fecha = fecha, .Orden = orden, .Codigo = r("Codigo").ToString(), .Generico = r("Generico").ToString(),
                        .Distintivo = r("Distintivo").ToString(), .Presentacion = r("Presentacion").ToString(), .Aware = r("AWARE").ToString().Trim().ToUpper(),
                        .Lote = r("Lote").ToString(), .Caducidad = r("Caducidad").ToString(), .Piezas = r("Surtido").ToString(),
                        .Factura = r("Factura").ToString(), .Proveedor = r("Proveedor").ToString()})
                End While
            End Using
            Using cmd As New SQLiteCommand("SELECT NombreFarmacia, RutaLogo FROM Configuracion WHERE Id = 1", con), r = cmd.ExecuteReader()
                If r.Read() Then
                    Farmacia.Text = r(0).ToString()
                    Dim logoRuta = r(1).ToString()
                    If File.Exists(logoRuta) Then
                        Dim img As New BitmapImage()
                        img.BeginInit()
                        img.CacheOption = BitmapCacheOption.OnLoad
                        img.UriSource = New Uri(logoRuta)
                        img.EndInit()
                        Logo.Source = img
                    Else
                        CajaLogo.Visibility = Visibility.Collapsed
                    End If
                End If
            End Using
        End Using

        vista = CollectionViewSource.GetDefaultView(lista.OrderByDescending(Function(x) x.Orden).ToList())
        vista.Filter = AddressOf Coincide
        Tabla.ItemsSource = vista

        For Each f In {("Todos", ""), ("Acceso", "ACCE"), ("Vigilancia", "VIGI"), ("Reserva", "RESE")}
            Dim clave = f.Item2
            Dim boton As New RadioButton With {.Style = CType(FindResource("Filtro"), Style), .IsChecked = clave = "",
                .Content = $"{f.Item1}  {lista.Where(Function(x) x.Aware.StartsWith(clave)).Count()}"}
            AddHandler boton.Checked, Sub(s, e)
                                          grupo = clave
                                          Refrescar()
                                      End Sub
            Filtros.Children.Add(boton)
        Next
        AddHandler Buscador.TextChanged, Sub(s, e) Refrescar()
        Refrescar()
    End Sub

    Private Function Coincide(item As Object) As Boolean
        Dim x = DirectCast(item, Entrada)
        If Not x.Aware.StartsWith(grupo) Then Return False
        Dim todo = String.Join(" ", x.Fecha, x.Codigo, x.Generico, x.Distintivo, x.Lote)
        Return Buscador.Text.Split(" "c, StringSplitOptions.RemoveEmptyEntries).All(Function(p) todo.Contains(p, StringComparison.OrdinalIgnoreCase))
    End Function

    Private Sub Refrescar()
        vista.Refresh()
        Subtitulo.Text = $"Facturas de proveedor · {vista.Cast(Of Object)().Count()} registros"
    End Sub
End Class
