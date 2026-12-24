Public Class RentalNewItems
    Inherits BasePage

    Dim cart As RentalCart
    Dim runTot As Decimal = 0

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        cart = Session("NewRental")
        If cart Is Nothing Then Response.Redirect("RentalNew.aspx")
        If Not IsPostBack Then
            lblHead.Text = Server.HtmlEncode(cart.CustName) & ", " & FmtDate(cart.StartDate) & " to " & FmtDate(cart.DueDate)
            ddlCat.DataSource = DB.GetTable("usp_Category_List")
            ddlCat.DataTextField = "CatName"
            ddlCat.DataValueField = "CategoryID"
            ddlCat.DataBind()
            ddlCat.Items.Insert(0, New ListItem("All categories", "0"))
            LoadEquip()
            BindItems()
        End If
    End Sub

    Private Sub LoadEquip()
        ddlEquip.Items.Clear()
        For Each r As DataRow In DB.GetTable("usp_Equip_ListForRental", "@BranchID", cart.BranchID, "@CategoryID", CInt(ddlCat.SelectedValue)).Rows
            ddlEquip.Items.Add(New ListItem(r("Descr") & " - " & FmtMoney(r("DailyRate")) & "/day (" & r("QtyOnHand") & " avail)", r("EquipmentID").ToString()))
        Next
    End Sub

    Private Sub BindItems()
        Dim days As Integer = DateDiff(DateInterval.Day, cart.StartDate, cart.DueDate)
        If days < 1 Then days = 1
        For Each it As CartItem In cart.Items
            If days < 7 Then
                it.Amt = days * it.DailyRate
                If it.Amt > it.WeeklyRate Then it.Amt = it.WeeklyRate
            Else
                it.Amt = (days \ 7) * it.WeeklyRate + (days Mod 7) * it.DailyRate
            End If
            it.Amt = it.Amt * it.Qty
        Next
        runTot = 0
        gvItems.DataSource = cart.Items
        gvItems.DataBind()
    End Sub

    Protected Sub ddlCat_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles ddlCat.SelectedIndexChanged
        LoadEquip()
    End Sub

    Protected Sub btnAdd_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnAdd.Click
        Dim q As Integer
        If Not Integer.TryParse(txtQty.Text, q) OrElse q < 1 Then
            lblErr.Text = "Enter a quantity."
            Exit Sub
        End If
        If ddlEquip.SelectedValue = "" Then lblErr.Text = "No equipment selected." : Exit Sub
        Dim eqId As Integer = CInt(ddlEquip.SelectedValue)
        Dim already As Integer = 0
        Dim found As CartItem = Nothing
        For Each it As CartItem In cart.Items
            If it.EquipmentID = eqId Then
                found = it
                already = it.Qty
            End If
        Next
        Dim avail As Integer = DB.Scalar("usp_CheckAvailability", "@EquipmentID", eqId, "@BranchID", cart.BranchID)
        If q + already > avail Then
            lblErr.Text = "Only " & avail & " available."
            Exit Sub
        End If
        If found IsNot Nothing Then
            found.Qty += q
        Else
            Dim r As DataRow = DB.GetTable("sp_GetEquipRates", "@EquipID", eqId).Rows(0)
            Dim n As New CartItem
            n.EquipmentID = eqId
            n.Descr = r("Descr")
            n.DailyRate = r("DailyRate")
            n.WeeklyRate = r("WeeklyRate")
            n.Qty = q
            cart.Items.Add(n)
        End If
        Session("NewRental") = cart
        BindItems()
    End Sub

    Protected Sub gvItems_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles gvItems.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            runTot += CType(e.Row.DataItem, CartItem).Amt
        ElseIf e.Row.RowType = DataControlRowType.Footer Then
            e.Row.Cells(4).Text = FmtMoney(runTot)
        End If
    End Sub

    Protected Sub gvItems_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs) Handles gvItems.RowCommand
        If e.CommandName = "RemoveItem" Then
            cart.Items.RemoveAt(CInt(e.CommandArgument))
            BindItems()
        End If
    End Sub

    Protected Sub btnBack_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnBack.Click
        Response.Redirect("RentalNew.aspx?back=1")
    End Sub

    Protected Sub btnNext_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnNext.Click
        If cart.Items.Count = 0 Then
            lblErr.Text = "Add at least one piece of equipment."
            Exit Sub
        End If
        Response.Redirect("RentalConfirm.aspx")
    End Sub
End Class
