Public Class EquipmentList
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            ddlCat.DataSource = DB.GetTable("usp_Category_List")
            ddlCat.DataTextField = "CatName"
            ddlCat.DataValueField = "CategoryID"
            ddlCat.DataBind()
            ddlCat.Items.Insert(0, New ListItem("All categories", "0"))
            BindGrid()
        End If
    End Sub

    Private Sub BindGrid()
        Dim s As String = Nothing
        If txtFind.Text.Trim() <> "" Then s = txtFind.Text.Trim()
        gvEquip.DataSource = DB.GetTable("usp_Equip_List", "@CategoryID", CInt(ddlCat.SelectedValue), "@Search", s, "@ShowInactive", chkInactive.Checked)
        gvEquip.DataBind()
        gvEquip.Columns(7).Visible = CurUser().IsManager
        phMgr.Visible = CurUser().IsManager
    End Sub

    Protected Sub btnFind_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnFind.Click
        BindGrid()
    End Sub

    Protected Sub gvEquip_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles gvEquip.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            If Not e.Row.DataItem("IsActive") Then
                e.Row.Style("color") = "#999"
                Dim lnk As LinkButton = e.Row.Cells(7).Controls(0)
                lnk.Text = "Reactivate"
                lnk.CommandName = "React"
            End If
            If e.Row.DataItem("OnHand") = 0 Then e.Row.Cells(6).Style("background") = "#ffd9d9"
        End If
    End Sub

    Protected Sub gvEquip_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs) Handles gvEquip.RowCommand
        If e.CommandName = "Deact" Then
            If DB.Scalar("usp_Equip_Deactivate", "@EquipmentID", gvEquip.DataKeys(CInt(e.CommandArgument)).Value) = 0 Then
                lblErr.Text = "Equipment is out on a rental."
            End If
            BindGrid()
        ElseIf e.CommandName = "React" Then
            DB.RunProc("usp_Equip_Reactivate", "@EquipmentID", gvEquip.DataKeys(CInt(e.CommandArgument)).Value)
            BindGrid()
        End If
    End Sub
End Class
