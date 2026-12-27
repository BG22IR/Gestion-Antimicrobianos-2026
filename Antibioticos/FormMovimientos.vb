Imports System.Data.SQLite

' Consulta y reimpresión de destrucciones y devoluciones (se abre desde Reportes).
Public Class FormMovimientos
    Inherits Form

    Private ReadOnly periodo As New SelectorPeriodo With {.Size = New Size(280, 36)}
    Private ReadOnly cmbTipo As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 180, .Margin = New Padding(8)}
    Private ReadOnly tabla As New DataGridView With {.Dock = DockStyle.Fill, .AllowUserToAddRows = False, .RowHeadersVisible = False,
                                                     .BackgroundColor = Color.White, .BorderStyle = BorderStyle.None,
                                                     .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                                                     .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill}

    Public Sub New()
        Dim arriba As New FlowLayoutPanel With {.Dock = DockStyle.Top, .AutoSize = True, .Padding = New Padding(10)}
        cmbTipo.Items.AddRange(New String() {"Todos", "Destrucciones", "Devoluciones"})
        cmbTipo.SelectedIndex = 0
        Dim todos As New Button With {.Text = "Marcar todos", .Size = New Size(130, 36)}
        Dim imprimir As New Button With {.Text = "Imprimir o PDF de los marcados", .Size = New Size(260, 36)}
        arriba.Controls.AddRange(New Control() {periodo, cmbTipo, todos, imprimir})

        tabla.Columns.Add(New DataGridViewCheckBoxColumn With {.Name = "Marca", .HeaderText = "✔", .FillWeight = 30})
        For Each c In {("Id", "Id"), ("Fecha", "Fecha"), ("Folio", "Folio"), ("Movimiento", "Movimiento"), ("Generico", "Producto"),
                       ("Lote", "Lote"), ("Surtido", "Cant."), ("Nombre", "Proveedor / Motivo")}
            tabla.Columns.Add(New DataGridViewTextBoxColumn With {.Name = c.Item1, .HeaderText = c.Item2, .ReadOnly = True})
        Next
        tabla.Columns("Id").Visible = False
        tabla.Columns("Generico").FillWeight = 180
        tabla.Columns("Nombre").FillWeight = 220
        Controls.Add(tabla)
        Controls.Add(arriba)

        AddHandler periodo.Cambiado, Sub(s, e) Cargar()
        AddHandler cmbTipo.SelectedIndexChanged, Sub(s, e) Cargar()
        AddHandler todos.Click, Sub(s, e)
                                    For Each fila As DataGridViewRow In tabla.Rows
                                        fila.Cells("Marca").Value = True
                                    Next
                                    tabla.EndEdit()
                                End Sub
        AddHandler imprimir.Click, AddressOf Imprimir_Click
        Cargar()
    End Sub

    Private Sub Cargar()
        tabla.Rows.Clear()
        Dim filtro As String = If(cmbTipo.SelectedIndex = 1, "Movimiento LIKE 'Destru%'",
                               If(cmbTipo.SelectedIndex = 2, "Movimiento LIKE 'Devol%'", "(Movimiento LIKE 'Destru%' OR Movimiento LIKE 'Devol%')"))
        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Using cmd As New SQLiteCommand(
                "SELECT Id, Fecha, Folio, Movimiento, Generico, Lote, Surtido, Nombre FROM Salidas WHERE " & filtro & " AND " & periodo.Condicion("Fecha") &
                " ORDER BY substr(Fecha,7,4) || substr(Fecha,4,2) || substr(Fecha,1,2) || substr(Fecha,11) DESC", con)
                Using r = cmd.ExecuteReader()
                    While r.Read()
                        tabla.Rows.Add(False, r("Id"), r("Fecha"), r("Folio"), r("Movimiento"), r("Generico"), r("Lote"), r("Surtido"), r("Nombre"))
                    End While
                End Using
            End Using
        End Using
    End Sub

    Private Sub Imprimir_Click(sender As Object, e As EventArgs)
        tabla.EndEdit()
        Dim ids = tabla.Rows.Cast(Of DataGridViewRow)().
            Where(Function(f) CBool(f.Cells("Marca").Value)).
            Select(Function(f) Convert.ToInt32(f.Cells("Id").Value)).Reverse().ToArray()
        If ids.Length = 0 Then
            MessageBox.Show("Marca al menos un movimiento de la lista.", "Comprobante")
            Return
        End If
        Comprobante.Abrir(ids)
    End Sub
End Class
