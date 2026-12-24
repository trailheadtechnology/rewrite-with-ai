Public Class rptAging
    Inherits BasePage

    Private sums(5) As Decimal

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not CurUser().IsManager Then Response.Redirect("Default.aspx")
        If Not IsPostBack Then
            txtAsOf.Text = FmtDateBox(BizDate())
            RunReport()
        End If
    End Sub

    Private Sub RunReport()
        Dim d As Date
        If Not Date.TryParse(txtAsOf.Text, d) Then
            lblErr.Text = "Enter a valid date."
            Exit Sub
        End If
        gvAging.DataSource = DB.GetTable("rpt_Aging", "@AsOf", d)
        gvAging.DataBind()
    End Sub

    Protected Sub btnRun_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnRun.Click
        pnlDetail.Visible = False
        RunReport()
    End Sub

    Protected Sub gvAging_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles gvAging.RowDataBound
        Dim i As Integer
        If e.Row.RowType = DataControlRowType.DataRow Then
            For i = 1 To 5
                sums(i) += e.Row.DataItem(i + 1)
            Next
            If e.Row.DataItem("D90") > 0 Then e.Row.Cells(4).Style("color") = "#b00000"
        ElseIf e.Row.RowType = DataControlRowType.Footer Then
            e.Row.Cells(0).Text = "Total"
            For i = 1 To 5
                e.Row.Cells(i).Text = FmtMoney(sums(i))
            Next
        End If
    End Sub

    Protected Sub gvAging_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs) Handles gvAging.RowCommand
        If e.CommandName = "Detail" Then
            Dim id As Integer = gvAging.DataKeys(CInt(e.CommandArgument)).Value
            lblDetail.Text = Server.HtmlEncode(CustomerInfo.Load(id).CustName)
            gvDetail.DataSource = DB.GetTable("rpt_AgingDetail", "@CustomerID", id, "@AsOf", CDate(txtAsOf.Text))
            gvDetail.DataBind()
            pnlDetail.Visible = True
        End If
    End Sub
End Class
