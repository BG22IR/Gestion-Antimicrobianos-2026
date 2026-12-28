' Productos y lotes que forman un mismo movimiento (un solo folio o factura)
Public Class Linea
    Public Codigo, Generico, Distintivo, Presentacion, Aware, Lote, Cad, Factura As String
    Public Cant As Double
End Class

Public Class ListaLineas
    Inherits GroupBox

    Public ReadOnly Lineas As New List(Of Linea)
    Public Event Cambio As EventHandler
    Public ReadOnly BotonAgregar As New Button With {.Text = "Agregar a la lista", .Size = New Size(190, 34)}
    Private ReadOnly tabla As New DataGridView With {.Dock = DockStyle.Fill, .ReadOnly = True, .AllowUserToAddRows = False,
                                                     .RowHeadersVisible = False, .BackgroundColor = Color.White, .BorderStyle = BorderStyle.None,
                                                     .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                                                     .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill}

    Public Sub New()
        Text = "Productos de este movimiento (una fila por lote)"
        Dock = DockStyle.Fill
        Height = 200
        Padding = New Padding(10, 8, 10, 8)
        Margin = New Padding(0, 0, 0, 8)
        For Each titulo In {"Producto", "Lote", "Caducidad", "Piezas"}
            tabla.Columns.Add(titulo, titulo)
        Next
        tabla.Columns(0).FillWeight = 300
        Dim quitar As New Button With {.Text = "Quitar fila", .Size = New Size(140, 34)}
        AddHandler quitar.Click, Sub(s, e)
                                     If tabla.CurrentRow Is Nothing Then Return
                                     Lineas.RemoveAt(tabla.CurrentRow.Index)
                                     Refrescar()
                                 End Sub
        Dim barra As New FlowLayoutPanel With {.Dock = DockStyle.Bottom, .AutoSize = True}
        barra.Controls.AddRange(New Control() {BotonAgregar, quitar})
        Controls.Add(tabla)
        Controls.Add(barra)
    End Sub

    Public Sub Agregar(nueva As Linea)
        Dim igual = Lineas.FirstOrDefault(Function(x) x.Codigo = nueva.Codigo AndAlso x.Lote = nueva.Lote AndAlso x.Cad = nueva.Cad)
        If igual Is Nothing Then Lineas.Add(nueva) Else igual.Cant += nueva.Cant
        Refrescar()
    End Sub

    Public Sub Vaciar()
        Lineas.Clear()
        Refrescar()
    End Sub

    ' Piezas de un producto que ya están en la lista
    Public Function Apartado(codigo As String, Optional lote As String = Nothing) As Double
        Return Lineas.Where(Function(x) x.Codigo = codigo AndAlso (lote Is Nothing OrElse x.Lote = lote)).Sum(Function(x) x.Cant)
    End Function

    Private Sub Refrescar()
        tabla.Rows.Clear()
        For Each l In Lineas
            tabla.Rows.Add(l.Generico & " (" & l.Distintivo & ")", l.Lote, l.Cad, l.Cant)
        Next
        RaiseEvent Cambio(Me, EventArgs.Empty)
    End Sub
End Class
