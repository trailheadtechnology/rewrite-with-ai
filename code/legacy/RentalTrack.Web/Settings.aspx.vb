Public Class Settings
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If CurUser().RoleCd <> "A" Then Response.Redirect("Default.aspx")
        If Not IsPostBack Then BindIt()
    End Sub

    Private Sub BindIt()
        gvSet.DataSource = DB.GetTable("usp_Settings_List")
        gvSet.DataBind()
    End Sub

    Protected Sub gvSet_RowEditing(ByVal sender As Object, ByVal e As GridViewEditEventArgs) Handles gvSet.RowEditing
        gvSet.EditIndex = e.NewEditIndex
        BindIt()
    End Sub

    Protected Sub gvSet_RowCancelingEdit(ByVal sender As Object, ByVal e As GridViewCancelEditEventArgs) Handles gvSet.RowCancelingEdit
        gvSet.EditIndex = -1
        BindIt()
    End Sub

    Protected Sub gvSet_RowUpdating(ByVal sender As Object, ByVal e As GridViewUpdateEventArgs) Handles gvSet.RowUpdating
        Dim k As String = gvSet.DataKeys(e.RowIndex).Value
        Dim v As String = CType(gvSet.Rows(e.RowIndex).Cells(1).Controls(0), TextBox).Text.Trim()
        Dim d As Date
        If k = "BusinessDate" Then
            If Not Date.TryParse(v, d) Then
                lblMsg.Text = "Not a valid date."
                Exit Sub
            End If
            v = d.ToString("yyyy-MM-dd")
        ElseIf k <> "CompanyName" AndAlso Not IsNumeric(v) Then
            lblMsg.Text = "Must be a number."
            Exit Sub
        End If
        DB.RunProc("usp_Setting_Save", "@SettingKey", k, "@SettingValue", v)
        gvSet.EditIndex = -1
        lblMsg.Text = "Saved."
        BindIt()
    End Sub
End Class
