Imports System.Text.RegularExpressions

' Entiende las distintas formas en que se ha escrito una caducidad (JUL 28, 08/2027, junio 2028...)
Public Module ReglasCaducidad
    Public ReadOnly Meses As String() = {"ENE", "FEB", "MAR", "ABR", "MAY", "JUN", "JUL", "AGO", "SEP", "OCT", "NOV", "DIC"}

    ' Formato único: ENE 27
    Public Function Texto(d As Date) As String
        Return Meses(d.Month - 1) & " " & (d.Year Mod 100).ToString("00")
    End Function

    ' Unifica lo escrito; si no se entiende, se deja igual
    Public Function Normal(escrito As String) As String
        Dim d = Fecha(escrito)
        Return If(d.HasValue, Texto(d.Value), escrito)
    End Function

    ' Devuelve el último día del mes de caducidad, o Nothing si no se entiende
    Public Function Fecha(texto As String) As Date?
        Dim t As String = If(texto, "").Trim().ToLower()
        Dim numeros = Regex.Matches(t, "\d+").Cast(Of Match)().Select(Function(m) m.Value).ToList()
        If numeros.Count = 0 Then Return Nothing
        Dim mes As Integer = 0
        Dim anio As Integer = 0
        Dim meses = {"ene|jan", "feb", "mar", "abr|apr", "may", "jun", "jul", "ago|aug", "sep|set", "oct", "nov", "dic|dec"}
        For i As Integer = 0 To 11
            If Regex.IsMatch(t, "(^|[^a-z])(" & meses(i) & ")") Then mes = i + 1
        Next
        If mes > 0 Then
            Integer.TryParse(numeros.Last(), anio)
        ElseIf numeros.Count >= 2 Then
            If numeros(0).Length = 4 Then
                Integer.TryParse(numeros(0), anio)
                Integer.TryParse(numeros(1), mes)
            Else
                Integer.TryParse(numeros(numeros.Count - 2), mes)
                Integer.TryParse(numeros.Last(), anio)
            End If
        End If
        If anio > 0 AndAlso anio < 100 Then anio += 2000
        If mes < 1 OrElse mes > 12 OrElse anio < 2000 OrElse anio > 2100 Then Return Nothing
        Return New Date(anio, mes, Date.DaysInMonth(anio, mes))
    End Function
End Module
