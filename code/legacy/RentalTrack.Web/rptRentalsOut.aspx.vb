Public Class rptRentalsOut
    Inherits BasePage

    Dim tot As Decimal

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            FillBranches(ddlBranch, True)
            ddlBranch.SelectedValue = IIf(Request.QueryString("br") <> "", Request.QueryString("br"), ReportFilter.Current().BranchID)
            RunReport()
        End If
    End Sub

    Private Sub RunReport()
        Dim sql As String = "SELECT r.RentalID, r.RentalNo, c.CustName, e.Descr, i.Qty - i.ReturnedQty AS QtyOut, r.StartDate, r.DueDate, i.LineAmt " & _
            "FROM Rentals r WITH (NOLOCK), RentalItems i WITH (NOLOCK), Customers c, Equipment e " & _
            "WHERE i.RentalID = r.RentalID AND c.CustomerID = r.CustomerID AND e.EquipmentID = i.EquipmentID " & _
            "AND r.StatusCd = 'O' AND i.ReturnedQty < i.Qty"
        If ddlBranch.SelectedValue <> "0" Then sql &= " AND r.BranchID = " & CInt(ddlBranch.SelectedValue)
        sql &= " ORDER BY r.DueDate, r.RentalNo, i.RentalItemID"
        Dim dt As DataTable = DB.GetTableSql(sql)
        tot = 0
        gvRpt.DataSource = dt
        gvRpt.DataBind()
        lblCount.Text = dt.Rows.Count & " lines"
    End Sub

    Protected Sub ddlBranch_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles ddlBranch.SelectedIndexChanged
        ReportFilter.Current().BranchID = CInt(ddlBranch.SelectedValue)
        RunReport()
    End Sub

    Protected Sub gvRpt_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles gvRpt.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            tot += e.Row.DataItem("LineAmt")
        ElseIf e.Row.RowType = DataControlRowType.Footer Then
            e.Row.Cells(6).Text = FmtMoney(tot)
        End If
    End Sub
End Class
