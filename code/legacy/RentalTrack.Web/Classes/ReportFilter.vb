<Serializable()> _
Public Class ReportFilter
    Public FromDate As Date
    Public ToDate As Date
    Public BranchID As Integer = 0

    Public Shared Function Current() As ReportFilter
        Dim f As ReportFilter = CType(HttpContext.Current.Session("RptFilter"), ReportFilter)
        If f Is Nothing Then
            f = New ReportFilter
            f.ToDate = BizDate()
            f.FromDate = New Date(f.ToDate.Year, f.ToDate.Month, 1)
            HttpContext.Current.Session("RptFilter") = f
        End If
        Return f
    End Function
End Class
