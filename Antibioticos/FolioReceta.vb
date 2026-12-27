Imports System.Data.SQLite

' Folio consecutivo de receta retenida. Nunca se reutiliza, aunque el movimiento se deshaga.
Public Module FolioReceta
    Private Const Retenida As String = "Salida con Receta Retenida"

    ' Las reglas viven en la base de datos, así aplican desde cualquier pantalla
    Public Sub Preparar()
        Dim sql As String = $"
CREATE TABLE IF NOT EXISTS FolioReceta (Id INTEGER PRIMARY KEY, Ultimo INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS FoliosCancelados (Folio TEXT, FechaMovimiento TEXT, FechaCancelacion TEXT, Codigo TEXT, Surtido REAL);
INSERT OR IGNORE INTO FolioReceta (Id, Ultimo)
  SELECT 1, IFNULL(MAX(CAST(Folio AS INTEGER)), 0) FROM Salidas WHERE Movimiento = '{Retenida}';
CREATE TRIGGER IF NOT EXISTS FolioRecetaUsado AFTER INSERT ON Salidas WHEN NEW.Movimiento = '{Retenida}'
BEGIN
  UPDATE FolioReceta SET Ultimo = MAX(Ultimo, CAST(NEW.Folio AS INTEGER)) WHERE Id = 1;
END;
CREATE TRIGGER IF NOT EXISTS FolioRecetaCancelado AFTER DELETE ON Salidas WHEN OLD.Movimiento = '{Retenida}'
BEGIN
  INSERT INTO FoliosCancelados VALUES (OLD.Folio, OLD.Fecha, strftime('%d/%m/%Y %H:%M', 'now', 'localtime'), OLD.Codigo, OLD.Surtido);
END;
CREATE TRIGGER IF NOT EXISTS FolioRecetaFijo BEFORE UPDATE OF Folio, Movimiento ON Salidas
WHEN OLD.Movimiento = '{Retenida}' AND (NEW.Folio IS NOT OLD.Folio OR NEW.Movimiento IS NOT OLD.Movimiento)
BEGIN
  SELECT RAISE(ABORT, 'El folio de una receta retenida no se puede modificar');
END;"
        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Using cmd As New SQLiteCommand(sql, con)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Function Siguiente(con As SQLiteConnection, Optional transaccion As SQLiteTransaction = Nothing) As String
        Using cmd As New SQLiteCommand("SELECT Ultimo + 1 FROM FolioReceta WHERE Id = 1", con, transaccion)
            Return Convert.ToInt64(cmd.ExecuteScalar()).ToString()
        End Using
    End Function

    Public Function Proximo() As String
        Using con As New SQLiteConnection(ConfigDB.CadenaConexion)
            con.Open()
            Return Siguiente(con)
        End Using
    End Function
End Module
