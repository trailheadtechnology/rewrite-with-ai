Public Class rptUtilization
    Inherits BasePage

    Protected Sub gvUtil_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles gvUtil.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            Dim own As Integer = e.Row.DataItem("Owned")
            Dim oh As Integer = e.Row.DataItem("OnHand")
            If own > 0 AndAlso (own - oh) / own >= 0.75 Then e.Row.Style("background") = "#fff4cc"
        End If
    End Sub
End Class
