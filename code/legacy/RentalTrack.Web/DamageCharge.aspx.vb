Public Class DamageCharge
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("CurrentUser") Is Nothing Then Response.Redirect("Login.aspx")
        If Session("RentalID") Is Nothing Then Response.Redirect("Rentals.aspx")
        If Not IsPostBack Then
            Dim r As DataRow = DB.GetTable("usp_Rental_Get", "@RentalID", Session("RentalID")).Rows(0)
            If r("StatusCd") <> "O" And r("StatusCd") <> "R" Then Response.Redirect("RentalView.aspx")
            lblNo.Text = r("RentalNo")
            ddlItem.DataSource = DB.GetTable("usp_RentalItems_Get", "@RentalID", Session("RentalID"))
            ddlItem.DataTextField = "Descr"
            ddlItem.DataValueField = "RentalItemID"
            ddlItem.DataBind()
            Dim t As DataTable = DB.GetTable("usp_DamageType_List")
            Session("DamageTypes") = t
            ddlType.DataSource = t
            ddlType.DataTextField = "DamageDesc"
            ddlType.DataValueField = "DamageTypeID"
            ddlType.DataBind()
            SetDefaultCost()
            BindCharges()
        End If
    End Sub

    Private Sub SetDefaultCost()
        Dim rows() As DataRow = CType(Session("DamageTypes"), DataTable).Select("DamageTypeID = " & ddlType.SelectedValue)
        txtCost.Text = CDec(rows(0)("DefaultCost")).ToString("0.00")
        lblCharge.Text = ""
    End Sub

    Private Sub BindCharges()
        gvDamage.DataSource = DB.GetTable("usp_Damage_ListByRental", "@RentalID", Session("RentalID"))
        gvDamage.DataBind()
    End Sub

    Protected Sub ddlType_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles ddlType.SelectedIndexChanged
        SetDefaultCost()
    End Sub

    Protected Sub btnCalc_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnCalc.Click
        If IsNumeric(txtCost.Text) Then
            lblCharge.Text = "Customer charge " & FmtMoney(CDec(txtCost.Text) * 1.15D)
        End If
        If Not IsNumeric(txtCost.Text) Then lblErr.Text = "Enter the repair cost."
    End Sub
    Protected Sub btnAdd_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnAdd.Click
        If Not IsNumeric(txtCost.Text) OrElse CDec(txtCost.Text) <= 0 Then
            lblErr.Text = "Enter the repair cost."
            Exit Sub
        End If
        Dim cost As Decimal = CDec(txtCost.Text)
        Dim chg As Decimal = Math.Round(cost * 1.15D, 2, MidpointRounding.AwayFromZero)
        DB.RunProc("usp_Damage_Insert", "@RentalID", Session("RentalID"), "@RentalItemID", CInt(ddlItem.SelectedValue), _
            "@DamageTypeID", CInt(ddlType.SelectedValue), "@RepairCost", cost, "@ChargeAmt", chg, _
            "@Notes", txtNotes.Text, "@EmpID", CType(Session("CurrentUser"), UserInfo).EmpID)
        txtNotes.Text = ""
        lblCharge.Text = ""
        BindCharges()
    End Sub

    Protected Sub gvDamage_RowDeleting(ByVal sender As Object, ByVal e As GridViewDeleteEventArgs) Handles gvDamage.RowDeleting
        DB.RunProc("usp_Damage_Delete", "@DamageID", gvDamage.DataKeys(e.RowIndex).Value)
        BindCharges()
    End Sub
End Class
