Public Class InvoiceCreate
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            If Request.QueryString("rental") <> "" Then
                Preview(CInt(Request.QueryString("rental")))
            Else
                gvReady.DataSource = DB.GetTable("usp_Rental_ReadyToInvoice")
                gvReady.DataBind()
            End If
        End If
    End Sub

    Protected Sub gvReady_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs) Handles gvReady.RowCommand
        If e.CommandName = "Pick" Then Preview(gvReady.DataKeys(CInt(e.CommandArgument)).Value)
    End Sub

    Private Sub Preview(ByVal rentalId As Integer)
        Dim dtR As DataTable = DB.GetTable("usp_Rental_Get", "@RentalID", rentalId)
        If dtR.Rows.Count = 0 Then Response.Redirect("InvoiceCreate.aspx")
        Dim r As DataRow = dtR.Rows(0)
        If r("StatusCd") <> "R" Then
            lblErr.Text = "Rental " & r("RentalNo") & " is not ready to invoice."
            Exit Sub
        End If
        Session("RentalID") = rentalId

        Dim lines As New DataTable
        lines.Columns.Add("LineType", GetType(String))
        lines.Columns.Add("Descr", GetType(String))
        lines.Columns.Add("Qty", GetType(Integer))
        lines.Columns.Add("Amt", GetType(Decimal))
        Dim rent, late, dmg As Decimal
        For Each i As DataRow In DB.GetTable("usp_RentalItems_Get", "@RentalID", rentalId).Rows
            lines.Rows.Add("R", i("Descr"), i("Qty"), i("LineAmt"))
            rent += i("LineAmt")
            If i("LateFee") > 0 Then
                lines.Rows.Add("L", "Late fee - " & i("Descr"), 1, i("LateFee"))
                late += i("LateFee")
            End If
        Next
        For Each d As DataRow In DB.GetTable("usp_Damage_ListByRental", "@RentalID", rentalId).Rows
            lines.Rows.Add("D", "Damage - " & d("DamageDesc") & ", " & d("Descr"), 1, d("ChargeAmt"))
            dmg += d("ChargeAmt")
        Next
        Session("InvLines") = lines

        Dim rate As Decimal = 0
        Dim o As Object = DB.Scalar("usp_Invoice_GetTaxRate", "@RentalID", rentalId)
        If o IsNot Nothing Then rate = o
        Dim disc As Decimal = Math.Round(rent * r("DiscountPct") / 100, 2, MidpointRounding.AwayFromZero)
        Dim tax As Decimal = Math.Round((rent - disc + late) * rate, 2, MidpointRounding.AwayFromZero)

        lblHead.Text = r("RentalNo") & " - " & Server.HtmlEncode(r("CustName"))
        gvLines.DataSource = lines
        gvLines.DataBind()
        lblRent.Text = FmtMoney(rent)
        lblDisc.Text = FmtMoney(-disc)
        lblLate.Text = FmtMoney(late)
        lblDmg.Text = FmtMoney(dmg)
        lblTax.Text = FmtMoney(tax)
        lblTotal.Text = FmtMoney(rent - disc + late + dmg + tax)
        ViewState("RentalID") = rentalId
        pnlList.Visible = False
        pnlPreview.Visible = True
    End Sub

    Protected Sub btnCreate_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnCreate.Click
        Dim id As Integer = ViewState("RentalID")
        Dim lines As DataTable = Session("InvLines")
        If lines Is Nothing OrElse Session("RentalID") <> id Then
            Response.Redirect("InvoiceCreate.aspx?rental=" & id)
        End If
        If DB.GetTable("usp_Rental_Get", "@RentalID", id).Rows(0)("StatusCd") <> "R" Then
            lblErr.Text = "This rental has already been invoiced."
            Exit Sub
        End If
        Dim invId As Integer = DB.Scalar("usp_Invoice_Create", "@RentalID", id, "@EmpID", CurUser().EmpID)
        For Each l As DataRow In lines.Rows
            DB.RunProc("usp_InvoiceLine_Insert", "@InvoiceID", invId, "@LineType", l("LineType"), "@Descr", l("Descr"), "@Qty", l("Qty"), "@Amt", l("Amt"))
        Next
        DB.RunProc("usp_Invoice_CalcTotals", "@InvoiceID", invId)
        Session.Remove("InvLines")
        Session("InvoiceID") = invId
        Response.Redirect("InvoiceView.aspx")
    End Sub
End Class
