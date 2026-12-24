Public Class CustomerSearch
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            If Session("CustSearch") IsNot Nothing Then txtName.Text = Session("CustSearch")
            DoSearch()
        End If
    End Sub

    Private Sub DoSearch()
        GridView1.DataSource = DB.GetTable("usp_Customer_Search", "@Name", txtName.Text.Trim(), "@City", txtCity.Text.Trim(), "@StatusCd", ddlStat.SelectedValue)
        GridView1.DataBind()
    End Sub

    Protected Sub btnGo_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnGo.Click
        Session("CustSearch") = txtName.Text.Trim()
        DoSearch()
    End Sub

    Protected Sub btnNew_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnNew.Click
        Response.Redirect("CustomerEdit.aspx?id=0")
    End Sub

    Protected Sub GridView1_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles GridView1.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            e.Row.Cells(6).Text = IIf(e.Row.Cells(6).Text = "H", "<b style='color:red'>Hold</b>", "Active")
        End If
    End Sub

    Protected Sub GridView1_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs) Handles GridView1.RowCommand
        If e.CommandName = "Rent" Then
            Session("SelectedCustomer") = CustomerInfo.Load(GridView1.DataKeys(CInt(e.CommandArgument)).Value)
            Response.Redirect("RentalNew.aspx")
        End If
    End Sub
End Class
