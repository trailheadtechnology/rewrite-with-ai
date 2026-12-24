Imports System.Data.SqlClient

Public Class Employees
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If CurUser().RoleCd <> "A" Then Response.Redirect("Default.aspx")
        If Not IsPostBack Then
            ViewState("EmpID") = 0
            FillBranches(ddlBranch, False)
            BindGrid()
        End If
    End Sub

    Private Sub BindGrid()
        gvEmp.DataSource = DB.GetTable("usp_Employee_List")
        gvEmp.DataBind()
    End Sub

    Protected Sub gvEmp_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs) Handles gvEmp.RowCommand
        If e.CommandName = "EditEmp" Then
            Dim id As Integer = gvEmp.DataKeys(CInt(e.CommandArgument)).Value
            For Each r As DataRow In DB.GetTable("usp_Employee_List").Rows
                If r("EmpID") = id Then
                    txtCode.Text = r("EmpCode")
                    txtFirst.Text = r("FirstName")
                    txtLast.Text = r("LastName")
                    ddlBranch.SelectedValue = r("BranchID")
                    ddlRole.SelectedValue = r("RoleCd")
                    chkActive.Checked = r("Active")
                End If
            Next
            ViewState("EmpID") = id
            lblMode.Text = "Edit employee"
        End If
    End Sub

    Protected Sub btnSave_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSave.Click
        If txtCode.Text.Trim() = "" Or txtFirst.Text.Trim() = "" Or txtLast.Text.Trim() = "" Then
            lblErr.Text = "Code and name are required."
            Exit Sub
        End If
        Try
            DB.RunProc("usp_Employee_Save", "@EmpID", ViewState("EmpID"), "@EmpCode", txtCode.Text.Trim().ToUpper(), "@FirstName", txtFirst.Text.Trim(), "@LastName", txtLast.Text.Trim(), _
                "@BranchID", CInt(ddlBranch.SelectedValue), "@RoleCd", ddlRole.SelectedValue, "@Active", chkActive.Checked)
        Catch ex As SqlException
            lblErr.Text = "That code is already used."
            Exit Sub
        End Try
        ViewState("EmpID") = 0
        lblMode.Text = "Add employee"
        txtCode.Text = ""
        txtFirst.Text = ""
        txtLast.Text = ""
        BindGrid()
    End Sub
End Class
