Public Class BasePage
    Inherits System.Web.UI.Page

    Protected Overrides Sub OnInit(ByVal e As EventArgs)
        If Session("CurrentUser") Is Nothing Then
            Response.Redirect("Login.aspx?ret=" & Server.UrlEncode(Request.Url.PathAndQuery), True)
        End If
        MyBase.OnInit(e)
    End Sub

    Protected Sub FillBranches(ByVal ddl As DropDownList, ByVal withAll As Boolean)
        ddl.DataSource = DB.GetTable("usp_Branch_List")
        ddl.DataTextField = "BranchName"
        ddl.DataValueField = "BranchID"
        ddl.DataBind()
        If withAll Then ddl.Items.Insert(0, New ListItem("All branches", "0"))
    End Sub
End Class
