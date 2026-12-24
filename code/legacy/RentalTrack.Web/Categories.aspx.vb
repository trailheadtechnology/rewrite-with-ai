Public Class Categories
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not CurUser().IsManager Then Response.Redirect("EquipmentList.aspx")
        If Not IsPostBack Then BindGrid()
    End Sub

    Private Sub BindGrid()
        gvCats.DataSource = DB.GetTable("usp_Category_List")
        gvCats.DataBind()
    End Sub

    Protected Sub gvCats_RowEditing(ByVal sender As Object, ByVal e As GridViewEditEventArgs) Handles gvCats.RowEditing
        gvCats.EditIndex = e.NewEditIndex
        BindGrid()
    End Sub

    Protected Sub gvCats_RowCancelingEdit(ByVal sender As Object, ByVal e As GridViewCancelEditEventArgs) Handles gvCats.RowCancelingEdit
        gvCats.EditIndex = -1
        BindGrid()
    End Sub

    Protected Sub gvCats_RowUpdating(ByVal sender As Object, ByVal e As GridViewUpdateEventArgs) Handles gvCats.RowUpdating
        Dim row As GridViewRow = gvCats.Rows(e.RowIndex)
        Dim nm As String = CType(row.Cells(0).Controls(0), TextBox).Text
        Dim d As String = CType(row.Cells(1).Controls(0), TextBox).Text
        Dim w As String = CType(row.Cells(2).Controls(0), TextBox).Text
        Dim p As String = CType(row.FindControl("txtPct"), TextBox).Text
        If Not (IsNumeric(d) And IsNumeric(w) And IsNumeric(p)) Then
            lblMsg.Text = "Rates must be numbers."
            Exit Sub
        End If
        DB.RunProc("usp_Category_Save", "@CategoryID", gvCats.DataKeys(e.RowIndex).Value, "@CatName", nm, "@DefDailyRate", CDec(d), "@DefWeeklyRate", CDec(w), "@LateFeePct", CDec(p) / 100)
        gvCats.EditIndex = -1
        BindGrid()
    End Sub

    Protected Sub gvCats_RowDeleting(ByVal sender As Object, ByVal e As GridViewDeleteEventArgs) Handles gvCats.RowDeleting
        If DB.Scalar("usp_Category_Delete", "@CategoryID", gvCats.DataKeys(e.RowIndex).Value) = 0 Then lblMsg.Text = "Category has equipment in it."
        BindGrid()
    End Sub

    Protected Sub gvCats_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs) Handles gvCats.RowCommand
        If e.CommandName = "ApplyRates" Then
            DB.RunProc("usp_Category_ApplyRates", "@CategoryID", gvCats.DataKeys(CInt(e.CommandArgument)).Value)
            lblMsg.Text = "Rates applied."
        End If
    End Sub

    Protected Sub btnAdd_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnAdd.Click
        If txtName.Text.Trim() = "" Or Not IsNumeric(txtD.Text) Or Not IsNumeric(txtW.Text) Or Not IsNumeric(txtL.Text) Then
            lblMsg.Text = "Fill in every field."
            Exit Sub
        End If
        DB.RunProc("usp_Category_Save", "@CategoryID", 0, "@CatName", txtName.Text.Trim(), "@DefDailyRate", CDec(txtD.Text), "@DefWeeklyRate", CDec(txtW.Text), "@LateFeePct", CDec(txtL.Text) / 100)
        txtName.Text = ""
        BindGrid()
    End Sub
End Class
