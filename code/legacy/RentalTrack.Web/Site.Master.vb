Public Class Site
    Inherits System.Web.UI.MasterPage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("CurrentUser") IsNot Nothing Then
            Dim u As UserInfo = CType(Session("CurrentUser"), UserInfo)
            lblUser.Text = Server.HtmlEncode(u.FullName & " (" & u.BranchName & ")")
            phAdmin.Visible = (u.RoleCd = "A")
            phMgr.Visible = u.IsManager
        End If
        lblBizDate.Text = "Business date " & BizDate().ToString("MM/dd/yyyy")
    End Sub

    Protected Sub lnkLogout_Click(ByVal sender As Object, ByVal e As EventArgs) Handles lnkLogout.Click
        Session.Abandon()
        Response.Redirect("Login.aspx")
    End Sub
End Class
