Imports System.Data.SQLite

Partial Public Class FormSalida
    Private ReadOnly lista As New ListaLineas()

    Private ReadOnly Property ConReceta As Boolean
        Get
            Return cmbMovimiento.Text.Contains("Receta")
        End Get
    End Property

    Private Sub PrepararLista()
        AddHandler lista.BotonAgregar.Click, Sub(s, e) AgregarProducto()
        ' El tipo de movimiento no cambia a media captura
        AddHandler lista.Cambio, Sub(s, e) cmbMovimiento.Enabled = lista.Lineas.Count = 0
        AddHandler txtSurtido.KeyDown, Sub(s, e)
                                           If e.KeyCode <> Keys.Enter Then Return
                                           e.SuppressKeyPress = True
                                           AgregarProducto()
                                       End Sub
    End Sub

    Private Sub Avisar(mensaje As String)
        MessageBox.Show(mensaje, "Revisar", MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

    ' Reparte la cantidad entre lotes: primero el elegido y después el que caduca antes
    Private Function AgregarProducto() As Boolean
        Dim codigo = txtCodigo.Text.Trim()
        Dim cant, existencia As Double
        If codigo = "" OrElse Not Double.TryParse(txtSurtido.Text, cant) OrElse cant <= 0 Then
            Avisar("Carga un producto e ingresa una cantidad mayor a 0.")
            Return False
        End If
        Double.TryParse(txtExistencia.Text, existencia)
        If cant > existencia - lista.Apartado(codigo) Then
            Avisar($"Existencia insuficiente. Disponibles: {existencia - lista.Apartado(codigo):0.##}")
            Return False
        End If

        Dim lotes = cmbLotes.Items.Cast(Of LoteDisponible)().
            OrderBy(Function(l) If(ReglasCaducidad.Fecha(l.Caducidad), Date.MaxValue)).ToList()
        Dim manual = txtLote.Text.Trim().ToUpper()
        Dim cadManual = txtCaducidad.Text.Trim()
        If manual <> "" Then
            Dim elegido = lotes.FirstOrDefault(Function(l) l.Lote = manual)
            If elegido Is Nothing Then
                ' Lote que no está en la cuenta: se usa como se capturó
                lotes.Insert(0, New LoteDisponible With {.Lote = manual, .Caducidad = cadManual, .Quedan = cant})
            Else
                lotes.Remove(elegido)
                lotes.Insert(0, elegido)
            End If
        End If

        Dim partes As New List(Of Linea)
        Dim falta = cant
        For Each l In lotes
            If falta <= 0 Then Exit For
            Dim vence = ReglasCaducidad.Fecha(l.Caducidad)
            If ConReceta AndAlso vence.HasValue AndAlso vence.Value < Date.Today Then Continue For
            Dim toma = Math.Min(falta, l.Quedan - lista.Apartado(codigo, l.Lote))
            If toma <= 0 Then Continue For
            partes.Add(New Linea With {.Codigo = codigo, .Generico = txtGenerico.Text.Trim(), .Distintivo = txtDistintivo.Text.Trim(),
                                       .Presentacion = txtPresentacion.Text.Trim(), .Aware = txtAware.Text.Trim(),
                                       .Lote = l.Lote, .Cad = ReglasCaducidad.Normal(l.Caducidad), .Cant = toma})
            falta -= toma
        Next

        If falta > 0 Then
            Avisar($"Los lotes vigentes cubren {cant - falta:0.##} de {cant:0.##}. Agrega primero esa cantidad y después captura a mano el lote y la caducidad del resto.")
            Return False
        End If
        If partes.Any(Function(p) p.Cad = "") Then
            Avisar("Falta la caducidad del lote.")
            Return False
        End If

        For Each p In partes
            lista.Agregar(p)
        Next
        LimpiarProducto()
        Return True
    End Function

    Private Sub LimpiarProducto()
        For Each caja In {txtCodigo, txtGenerico, txtDistintivo, txtPresentacion, txtAware, txtLote, txtCaducidad, txtExistencia, txtSurtido}
            caja.Clear()
        Next
        cmbLotes.Items.Clear()
        codigoLotes = ""
        txtCodigo.Focus()
    End Sub

    Private Sub btnGuardarSalida_Click(sender As Object, e As EventArgs) Handles btnGuardarSalida.Click
        ' Si hay un producto sin agregar, se agrega solo
        If txtSurtido.Text.Trim() <> "" AndAlso Not AgregarProducto() Then Return
        If lista.Lineas.Count = 0 Then
            Avisar("La lista está vacía.")
            Return
        End If
        If ConReceta AndAlso Not Completos(Campo("Cédula", cmbCedula), Campo("Nombre del médico", cmbNombreMed), Campo("Calle", txtCalle)) Then Return
        If Not ExtrasCompletos() Then Return

        Dim ids As New List(Of Integer)
        Dim folio As String = ""
        Try
            Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
                con.Open()
                ' Se guarda todo o nada
                Using tr As SQLiteTransaction = con.BeginTransaction()
                    If EsRetenida Then folioAsignado = FolioReceta.Siguiente(con, tr)
                    folio = ValorFolio()
                    Dim conDatos = ConReceta OrElse EsDestruccion OrElse EsDevolucion
                    Dim fecha = Date.Now.ToString("dd/MM/yyyy HH:mm")

                    If ConReceta Then
                        Ejecutar(con, tr, "INSERT OR IGNORE INTO Medicos (Cedula, NombreMed, Calle, NoInt, NoExt, Colonia, Ciudad, Estado, CP, Pais, Tel) VALUES (@0,@1,@2,@3,@4,@5,@6,@7,@8,@9,@10)",
                                 cmbCedula.Text.Trim(), cmbNombreMed.Text.Trim().ToUpper(), txtCalle.Text.Trim().ToUpper(), txtNoInt.Text.Trim(), txtNoExt.Text.Trim(),
                                 txtColonia.Text.Trim().ToUpper(), txtCiudad.Text.Trim().ToUpper(), txtEstado.Text.Trim().ToUpper(), txtCP.Text.Trim(), txtPais.Text.Trim().ToUpper(), txtTel.Text.Trim())
                    End If

                    For Each l In lista.Lineas
                        Dim valor = Ejecutar(con, tr, "SELECT ExistenciaActual FROM Inventario WHERE Codigo = @0", l.Codigo)
                        Dim antes As Double = If(valor Is Nothing OrElse IsDBNull(valor), 0, Convert.ToDouble(valor))
                        If l.Cant > antes Then Throw New InvalidOperationException("Existencia insuficiente de " & l.Generico)
                        Ejecutar(con, tr, "UPDATE Inventario SET ExistenciaActual = @0 WHERE Codigo = @1", antes - l.Cant, l.Codigo)

                        ' En devoluciones cada lote cita su propia factura de origen
                        Dim cedula = If(conDatos, ValorCedula(), "")
                        If EsDevolucion Then
                            Dim factura = Ejecutar(con, tr, "SELECT Factura FROM Entradas WHERE Codigo = @0 AND UPPER(TRIM(Lote)) = @1 ORDER BY Id DESC LIMIT 1", l.Codigo, l.Lote)
                            If Convert.ToString(factura) <> "" Then cedula = Convert.ToString(factura)
                        End If

                        Ejecutar(con, tr, "INSERT INTO Salidas (Fecha, Codigo, Generico, Distintivo, Presentacion, AWARE, Lote, Caducidad, Existencia, Surtido, Saldo, Movimiento, Folio, Cedula, Nombre, Direccion, Telefono) VALUES (@0,@1,@2,@3,@4,@5,@6,@7,@8,@9,@10,@11,@12,@13,@14,@15,@16)",
                                 fecha, l.Codigo, l.Generico, l.Distintivo, l.Presentacion, l.Aware, l.Lote, l.Cad, antes, l.Cant, antes - l.Cant,
                                 cmbMovimiento.Text, folio, cedula, If(conDatos, ValorNombre(), ""), If(conDatos, ValorDireccion(), ""), If(ConReceta, txtTel.Text.Trim(), ""))
                        ids.Add(CInt(con.LastInsertRowId))
                    Next
                    tr.Commit()
                End Using
            End Using
        Catch ex As Exception
            Avisar("No se guardó nada:" & vbCrLf & ex.Message)
            Return
        End Try

        Aspecto.Aviso(Me, $"Salida registrada ({ids.Count} fila(s))")
        If EsRetenida Then
            MessageBox.Show($"FOLIO {folio}" & vbCrLf & vbCrLf & "Recuerda anotar este número en la receta retenida original.",
                            "Folio de receta retenida", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
        If EsDestruccion OrElse EsDevolucion Then Comprobante.Abrir(ids.ToArray())
        lista.Vaciar()
        LimpiarExtras()
        LimpiarProducto()
        MostrarFolio()
    End Sub

    Private Function Ejecutar(con As SQLiteConnection, tr As SQLiteTransaction, sql As String, ParamArray valores() As Object) As Object
        Using cmd As New SQLiteCommand(sql, con, tr)
            For i As Integer = 0 To valores.Length - 1
                cmd.Parameters.AddWithValue("@" & i, valores(i))
            Next
            Return cmd.ExecuteScalar()
        End Using
    End Function
End Class
