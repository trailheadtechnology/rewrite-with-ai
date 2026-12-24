Public Class EquipmentEdit
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            Session("EquipID") = CInt("0" & Request.QueryString("id"))
            ddlCat.DataSource = DB.GetTable("usp_Category_List")
            ddlCat.DataTextField = "CatName"
            ddlCat.DataValueField = "CategoryID"
            ddlCat.DataBind()
            If Session("EquipID") > 0 Then
                LoadEquip()
            Else
                ddlCat_SelectedIndexChanged(Nothing, Nothing)
            End If
        End If
    End Sub

    Private Sub LoadEquip()
        Dim dt As DataTable = DB.GetTable("usp_Equip_Get", "@EquipmentID", Session("EquipID"))
        If dt.Rows.Count = 0 Then Response.Redirect("EquipmentList.aspx")
        Dim r As DataRow = dt.Rows(0)
        lblTitle.Text = Server.HtmlEncode(r("Descr"))
        txtCode.Text = r("EquipCode")
        txtDescr.Text = r("Descr")
        ddlCat.SelectedValue = r("CategoryID")
        txtDaily.Text = CDec(r("DailyRate")).ToString("0.00")
        txtWeekly.Text = CDec(r("WeeklyRate")).ToString("0.00")
        txtRepl.Text = CDec(r("ReplacementValue")).ToString("0.00")
        pnlInfo.Visible = True
        gvStock.DataSource = DB.GetTable("usp_Stock_GetByEquip", "@EquipmentID", Session("EquipID"))
        gvStock.DataBind()
        gvMaint.DataSource = DB.GetTable("usp_Maint_HistoryByEquip", "@EquipmentID", Session("EquipID"))
        gvMaint.DataBind()
    End Sub

    Protected Sub ddlCat_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles ddlCat.SelectedIndexChanged
        If Session("EquipID") > 0 Then Exit Sub
        Dim r As DataRow = DB.GetTable("usp_Category_Get", "@CategoryID", CInt(ddlCat.SelectedValue)).Rows(0)
        txtDaily.Text = CDec(r("DefDailyRate")).ToString("0.00")
        txtWeekly.Text = CDec(r("DefWeeklyRate")).ToString("0.00")
    End Sub

    Protected Sub btnSave_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSave.Click
        If txtCode.Text.Trim() = "" Or txtDescr.Text.Trim() = "" Then
            lblErr.Text = "Code and description are required."
            Exit Sub
        End If
        If Not IsNumeric(txtDaily.Text) Or Not IsNumeric(txtWeekly.Text) Or Not IsNumeric(txtRepl.Text) Then
            lblErr.Text = "Rates and replacement value must be numbers."
            Exit Sub
        End If
        If Session("EquipID") = 0 Then
            Dim id As Integer = DB.Scalar("usp_Equip_Insert", "@EquipCode", txtCode.Text.Trim(), "@Descr", txtDescr.Text.Trim(), "@CategoryID", CInt(ddlCat.SelectedValue), _
                "@DailyRate", CDec(txtDaily.Text), "@WeeklyRate", CDec(txtWeekly.Text), "@ReplacementValue", CDec(txtRepl.Text))
            For Each b As DataRow In DB.GetTable("usp_Branch_List").Rows
                DB.RunProc("usp_Stock_InitBranch", "@EquipmentID", id, "@BranchID", b("BranchID"), "@Qty", 0)
            Next
            Session("EquipID") = id
        Else
            DB.RunProc("usp_Equip_Update", "@EquipmentID", Session("EquipID"), "@EquipCode", txtCode.Text.Trim(), "@Descr", txtDescr.Text.Trim(), "@CategoryID", CInt(ddlCat.SelectedValue), _
                "@DailyRate", CDec(txtDaily.Text), "@WeeklyRate", CDec(txtWeekly.Text), "@ReplacementValue", CDec(txtRepl.Text))
        End If
        lblMsg.Text = "Saved."
        LoadEquip()
    End Sub

    Protected Sub Page_PreRender(ByVal sender As Object, ByVal e As EventArgs) Handles Me.PreRender
        If CurUser().IsManager Then Exit Sub
        If Session("EquipID") = 0 Then Response.Redirect("EquipmentList.aspx")
        btnSave.Visible = False
        txtCode.Enabled = False
        txtDescr.Enabled = False
        ddlCat.Enabled = False
        txtDaily.Enabled = False
        txtWeekly.Enabled = False
        txtRepl.Enabled = False
    End Sub
End Class
