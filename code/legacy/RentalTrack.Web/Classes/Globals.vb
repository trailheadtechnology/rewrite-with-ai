Public Module Globals

    Public Function BizDate() As Date
        Return CDate(DB.ScalarSql("SELECT dbo.fnBizDate()"))
    End Function

    Public Function GetAppSetting(ByVal key As String) As String
        Dim o As Object = DB.ScalarSql("SELECT SettingValue FROM AppSettings WHERE SettingKey = '" & key.Replace("'", "''") & "'")
        If o Is Nothing Then Return ""
        Return o.ToString()
    End Function

    Public Function FmtMoney(ByVal o As Object) As String
        If o Is Nothing OrElse IsDBNull(o) Then Return ""
        Return CDec(o).ToString("$#,##0.00;-$#,##0.00")
    End Function

    Public Function FmtDate(ByVal o As Object) As String
        If o Is Nothing OrElse IsDBNull(o) Then Return ""
        Return CDate(o).ToString("MM/dd/yyyy")
    End Function

    ' date inputs only accept yyyy-MM-dd
    Public Function FmtDateBox(ByVal o As Object) As String
        If o Is Nothing OrElse IsDBNull(o) Then Return ""
        Return CDate(o).ToString("yyyy-MM-dd")
    End Function

    Public Function CurUser() As UserInfo
        Return CType(HttpContext.Current.Session("CurrentUser"), UserInfo)
    End Function

End Module
