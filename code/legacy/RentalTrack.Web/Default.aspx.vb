Public Class _Default
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            FillBranches(ddlBranch, True)
            ddlBranch.SelectedValue = CStr(Session("BranchID"))
            LoadPage()
        End If
    End Sub

    Private Sub LoadPage()
        Dim br As Integer = CInt(ddlBranch.SelectedValue)
        Dim r As DataRow = DB.GetTable("usp_Dash_Counts", "@BranchID", br).Rows(0)
        Dim s As String = ""
        s &= "<a class='box' href='rptRentalsOut.aspx?br=" & br & "'>Open rentals<b>" & r("OpenRentals") & "</b></a>"
        s &= "<a class='box' href='rptOverdue.aspx?br=" & br & "'" & IIf(r("Overdue") > 0, " style='background:#ffe9e9'", "") & ">Overdue<b>" & r("Overdue") & "</b></a>"
        s &= "<a class='box' href='InvoiceCreate.aspx'>To invoice<b>" & r("ToInvoice") & "</b></a>"
        If CurUser().IsManager Then
            s &= "<a class='box' href='rptAging.aspx'>Open A/R<b>" & FmtMoney(r("OpenAR")) & "</b></a>"
        End If
        s &= "<a class='box' href='Maintenance.aspx'>In shop<b>" & r("InShop") & "</b></a>"
        litBoxes.Text = s
        gvDue.DataSource = DB.GetTable("usp_Rental_DueToday", "@BranchID", br)
        gvDue.DataBind()
        rptActivity.DataSource = DB.GetTable("usp_Dash_RecentActivity")
        rptActivity.DataBind()
    End Sub

    Protected Sub ddlBranch_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles ddlBranch.SelectedIndexChanged
        Session("BranchID") = CInt(ddlBranch.SelectedValue)
        LoadPage()
    End Sub

    Protected Sub btnFind_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnFind.Click
        Dim t As String = txtFind.Text.Trim()
        If t = "" Then Exit Sub
        Session("LastSearch") = t
        If t.ToUpper().StartsWith("R-") Then
            Dim dt As DataTable = DB.GetTable("usp_Rental_GetByNo", "@RentalNo", t)
            If dt.Rows.Count = 1 Then
                Response.Redirect("RentalView.aspx?id=" & dt.Rows(0)("RentalID"))
            End If
            lblMsg.Text = "Rental not found."
        Else
            gvFind.DataSource = DB.GetTable("sp_RentalSearch", "@txt", t)
            gvFind.DataBind()
            gvFind.Visible = True
        End If
    End Sub

    Protected Sub gvDue_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles gvDue.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            If e.Row.DataItem("DaysLate") > 0 Then
                e.Row.CssClass = "late"
            Else
                e.Row.Cells(4).Text = ""
            End If
        End If
    End Sub
End Class
