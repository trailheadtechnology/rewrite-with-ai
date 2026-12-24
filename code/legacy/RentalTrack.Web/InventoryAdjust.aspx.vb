Public Class InventoryAdjust
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not CurUser().IsManager Then Response.Redirect("EquipmentList.aspx")
        If Not IsPostBack Then
            ddlEquip.DataSource = DB.GetTableSql("SELECT EquipmentID, EquipCode + ' ' + Descr AS D FROM Equipment WHERE IsActive = 1 ORDER BY EquipCode")
            ddlEquip.DataTextField = "D"
            ddlEquip.DataValueField = "EquipmentID"
            ddlEquip.DataBind()
            FillBranches(ddlBranch, False)
            FillBranches(ddlFrom, False)
            FillBranches(ddlTo, False)
            ShowStock()
        End If
    End Sub

    Private Sub ShowStock()
        Dim id As Integer = ddlEquip.SelectedValue
        gvStock.DataSource = DB.GetTable("usp_Stock_GetByEquip", "@EquipmentID", id)
        gvStock.DataBind()
        gvLog.DataSource = DB.GetTable("usp_InvLog_List", "@EquipmentID", id)
        gvLog.DataBind()
    End Sub

    Private Function OnHand(ByVal br As Integer) As Integer
        Return DB.Scalar("usp_CheckAvailability", "@EquipmentID", CInt(ddlEquip.SelectedValue), "@BranchID", br)
    End Function

    Protected Sub ddlEquip_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles ddlEquip.SelectedIndexChanged
        ShowStock()
    End Sub

    Protected Sub btnAdjust_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnAdjust.Click
        Dim q As Integer
        If Not Integer.TryParse(txtChg.Text, q) OrElse q = 0 OrElse txtReason.Text.Trim() = "" Then
            lblErr.Text = "Enter a change and a reason."
            Exit Sub
        End If
        If OnHand(ddlBranch.SelectedValue) + q < 0 Then
            lblErr.Text = "That would take stock below zero."
            Exit Sub
        End If
        DB.RunProc("usp_Stock_Adjust", "@EquipmentID", CInt(ddlEquip.SelectedValue), "@BranchID", CInt(ddlBranch.SelectedValue), "@QtyChange", q, "@Reason", txtReason.Text)
        lblOk.Text = "Adjusted."
        ShowStock()
    End Sub

    Protected Sub btnXfer_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnXfer.Click
        Dim q As Integer
        If Not Integer.TryParse(txtXfer.Text, q) OrElse q < 1 OrElse ddlFrom.SelectedValue = ddlTo.SelectedValue Then
            lblErr.Text = "Enter a quantity and two different branches."
            Exit Sub
        End If
        If OnHand(ddlFrom.SelectedValue) < q Then
            lblErr.Text = "Not enough on hand."
            Exit Sub
        End If
        DB.RunProc("usp_Stock_Transfer", "@EquipmentID", CInt(ddlEquip.SelectedValue), "@FromBranch", CInt(ddlFrom.SelectedValue), "@ToBranch", CInt(ddlTo.SelectedValue), "@Qty", q)
        lblOk.Text = "Transferred."
        ShowStock()
    End Sub
End Class
