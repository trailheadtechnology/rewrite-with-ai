Public Class Rentals
    Inherits BasePage

    Private dtToday As Date

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        dtToday = BizDate()
        If Not IsPostBack Then
            ddlStatus.DataBind()
            ddlStatus.SelectedValue = "O"
            BindTab()
        End If
    End Sub

    Private Sub BindTab()
        Dim tab As String = Session("RentalTab")
        If tab = "" Then tab = "R"
        lnkTabRentals.CssClass = IIf(tab = "R", "on", "")
        lnkTabCust.CssClass = IIf(tab = "C", "on", "")
        lnkTabInv.CssClass = IIf(tab = "I", "on", "")
        pnlRentals.Visible = (tab = "R")
        pnlCust.Visible = (tab = "C")
        pnlInv.Visible = (tab = "I")
        ddlStatus.Visible = (tab = "R")
        Dim srch As String = Nothing
        If txtSearch.Text.Trim() <> "" Then srch = txtSearch.Text.Trim()
        Select Case tab
            Case "R"
                Dim st As String = Nothing
                If ddlStatus.SelectedValue <> "" Then st = ddlStatus.SelectedValue
                gvRentals.DataSource = DB.GetTable("usp_Rental_GetList", "@StatusCd", st, "@Search", srch)
                gvRentals.DataBind()
            Case "C"
                gvCust.DataSource = DB.GetTable("usp_Customer_Search", "@Name", srch)
                gvCust.DataBind()
            Case "I"
                gvInv.DataSource = DB.GetTable("usp_Invoice_GetList", "@Search", srch)
                gvInv.DataBind()
        End Select
    End Sub

    Protected Sub Tab_Click(ByVal sender As Object, ByVal e As EventArgs) Handles lnkTabRentals.Click, lnkTabCust.Click, lnkTabInv.Click
        Session("RentalTab") = CType(sender, LinkButton).CommandArgument
        BindTab()
    End Sub

    Protected Sub btnSearch_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSearch.Click, ddlStatus.SelectedIndexChanged
        gvRentals.PageIndex = 0
        gvCust.PageIndex = 0
        gvInv.PageIndex = 0
        BindTab()
    End Sub

    Protected Sub Grid_Page(ByVal sender As Object, ByVal e As GridViewPageEventArgs) Handles gvRentals.PageIndexChanging, gvCust.PageIndexChanging, gvInv.PageIndexChanging
        CType(sender, GridView).PageIndex = e.NewPageIndex
        BindTab()
    End Sub

    Protected Sub gvRentals_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles gvRentals.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            If e.Row.DataItem("StatusCd") = "O" AndAlso CDate(e.Row.DataItem("DueDate")) < dtToday Then
                e.Row.CssClass = "late"
            End If
        End If
    End Sub

    Protected Sub gvRentals_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs) Handles gvRentals.RowCommand
        If e.CommandName = "OpenRental" Then
            Session("RentalID") = CInt(e.CommandArgument)
            Response.Redirect("RentalView.aspx")
        End If
    End Sub
End Class
