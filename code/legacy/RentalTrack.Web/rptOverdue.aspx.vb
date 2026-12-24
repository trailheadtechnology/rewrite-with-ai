Public Class rptOverdue
    Inherits BasePage

    Dim total As Decimal

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            FillBranches(ddlBranch, True)
            ddlBranch.SelectedValue = IIf(Request.QueryString("br") <> "", Request.QueryString("br"), ReportFilter.Current().BranchID)
            RunReport()
        End If
    End Sub

    Private Sub RunReport()
        total = 0
        gvRpt.DataSource = DB.GetTable("rpt_Overdue", "@BranchID", CInt(ddlBranch.SelectedValue))
        gvRpt.DataBind()
    End Sub

    Protected Sub ddlBranch_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles ddlBranch.SelectedIndexChanged
        ReportFilter.Current().BranchID = CInt(ddlBranch.SelectedValue)
        RunReport()
    End Sub

    Protected Sub gvRpt_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles gvRpt.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            Dim d As DataRowView = e.Row.DataItem
            Dim fee As Decimal = 0
            If d("DaysLate") > 1 Then
                fee = Math.Round((d("DaysLate") - 1) * d("DailyRate") * d("LateFeePct") * d("QtyOut"), 2)
            End If
            e.Row.Cells(7).Text = FmtMoney(fee)
            total += fee
        ElseIf e.Row.RowType = DataControlRowType.Footer Then
            e.Row.Cells(7).Text = FmtMoney(total)
        End If
    End Sub
End Class
