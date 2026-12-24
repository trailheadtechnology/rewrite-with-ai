Public Class Maintenance
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            FillBranches(ddlBranch, False)
            ddlBranch.SelectedValue = CurUser().BranchID
            BindGrid()
        End If
    End Sub

    Private Sub BindGrid()
        gvMaint.DataSource = DB.GetTable("usp_Maint_List", "@StatusCd", rblStatus.SelectedValue)
        gvMaint.DataBind()
        gvMaint.Columns(6).Visible = (rblStatus.SelectedValue = "O")
    End Sub

    Protected Sub rblStatus_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles rblStatus.SelectedIndexChanged
        pnlClose.Visible = False
        BindGrid()
    End Sub

    Protected Sub gvMaint_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs) Handles gvMaint.RowCommand
        If e.CommandName = "CloseIt" Then
            Session("MaintID") = gvMaint.DataKeys(CInt(e.CommandArgument)).Value
            Dim r As DataRow = DB.GetTable("usp_Maint_Get", "@MaintID", Session("MaintID")).Rows(0)
            lblClosing.Text = r("EquipDescr") & ", " & Server.HtmlEncode(r("Descr").ToString())
            pnlClose.Visible = True
        End If
    End Sub

    Protected Sub btnClose_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnClose.Click
        If Not IsNumeric(txtCost.Text) OrElse CDec(txtCost.Text) < 0 Then
            lblErr.Text = "Enter the cost."
            Exit Sub
        End If
        DB.RunProc("usp_Maint_Close", "@MaintID", Session("MaintID"), "@Cost", CDec(txtCost.Text))
        pnlClose.Visible = False
        txtCost.Text = ""
        BindGrid()
    End Sub

    Protected Sub btnOpen_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnOpen.Click
        Dim q As Integer
        If Not Integer.TryParse(txtQty.Text, q) OrElse q < 1 OrElse txtWork.Text.Trim() = "" Then
            lblErr.Text = "Enter a quantity and the work needed."
            Exit Sub
        End If
        If DB.Scalar("usp_CheckAvailability", "@EquipmentID", CInt(ddlEquip.SelectedValue), "@BranchID", CInt(ddlBranch.SelectedValue)) < q Then
            lblErr.Text = "Not enough on hand at that branch."
            Exit Sub
        End If
        DB.RunProc("usp_Maint_Open", "@EquipmentID", CInt(ddlEquip.SelectedValue), "@BranchID", CInt(ddlBranch.SelectedValue), "@Qty", q, "@Descr", txtWork.Text)
        txtWork.Text = ""
        BindGrid()
    End Sub
End Class
