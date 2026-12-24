Public Class Login
    Inherits System.Web.UI.Page

    Protected Sub btnLogin_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnLogin.Click
        Dim dt As DataTable = DB.GetTable("usp_Employee_Login", "@EmpCode", txtCode.Text.Trim())
        If dt.Rows.Count = 0 Then
            lblMsg.Text = "Employee code not found."
            Exit Sub
        End If
        Dim u As New UserInfo
        u.EmpID = dt.Rows(0)("EmpID")
        u.EmpCode = dt.Rows(0)("EmpCode")
        u.FullName = dt.Rows(0)("FirstName") & " " & dt.Rows(0)("LastName")
        u.RoleCd = dt.Rows(0)("RoleCd")
        u.BranchID = dt.Rows(0)("BranchID")
        u.BranchName = dt.Rows(0)("BranchName")
        Session("CurrentUser") = u
        Session("BranchID") = u.BranchID
        Dim ret As String = Request.QueryString("ret")
        If ret <> "" AndAlso ret.StartsWith("/") AndAlso Not ret.StartsWith("//") AndAlso Not ret.StartsWith("/\") Then
            Response.Redirect(ret)
        Else
            Response.Redirect("Default.aspx")
        End If
    End Sub
End Class
