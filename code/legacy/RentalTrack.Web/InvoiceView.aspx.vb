Public Class InvoiceView
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Request.QueryString("id") <> "" Then Session("InvoiceID") = CInt(Request.QueryString("id"))
        If Session("InvoiceID") Is Nothing Then Response.Redirect("Rentals.aspx")
        If Not IsPostBack Then LoadInv()
    End Sub

    Private Sub LoadInv()
        Dim id As Integer = Session("InvoiceID")
        Dim dt As DataTable = DB.GetTable("usp_Invoice_Get", "@InvoiceID", id)
        If dt.Rows.Count = 0 Then Response.Redirect("Rentals.aspx")
        Dim r As DataRow = dt.Rows(0)
        lblNo.Text = r("InvoiceNo")
        lblCust.Text = Server.HtmlEncode(r("CustName"))
        lnkRental.Text = r("RentalNo")
        lnkRental.NavigateUrl = "RentalView.aspx?id=" & r("RentalID")
        lblDate.Text = FmtDate(r("InvoiceDate"))
        txtDue.Text = FmtDateBox(r("DueDate"))
        lblStatus.Text = IIf(r("StatusCd") = "O", "Open", IIf(r("StatusCd") = "P", "Paid", "Void"))
        gvLines.DataSource = DB.GetTable("usp_InvoiceLines_Get", "@InvoiceID", id)
        gvLines.DataBind()

        Dim s As String = "<table class='totals'>"
        s &= "<tr><td>Rental</td><td class='num'>" & FmtMoney(r("RentalAmt")) & "</td></tr>"
        If r("DiscountAmt") > 0 Then s &= "<tr><td>Discount " & CDec(r("DiscountPct")).ToString("0.##") & "%</td><td class='num'>" & FmtMoney(-r("DiscountAmt")) & "</td></tr>"
        If r("LateFeeAmt") > 0 Then s &= "<tr><td>Late fees</td><td class='num'>" & FmtMoney(r("LateFeeAmt")) & "</td></tr>"
        If r("DamageAmt") > 0 Then s &= "<tr><td>Damage</td><td class='num'>" & FmtMoney(r("DamageAmt")) & "</td></tr>"
        s &= "<tr><td>Tax</td><td class='num'>" & FmtMoney(r("TaxAmt")) & "</td></tr>"
        s &= "<tr><td><b>Total</b></td><td class='num'><b>" & FmtMoney(r("TotalAmt")) & "</b></td></tr>"
        s &= "<tr><td>Paid</td><td class='num'>" & FmtMoney(r("AmtPaid")) & "</td></tr>"
        s &= "<tr><td><b>Balance</b></td><td class='num'><b>" & FmtMoney(r("TotalAmt") - r("AmtPaid")) & "</b></td></tr></table>"
        litTotals.Text = s

        lnkPay.NavigateUrl = "PaymentEntry.aspx?cust=" & r("CustomerID")
        lnkPay.Visible = (r("StatusCd") = "O")
        lnkCredit.Visible = (r("StatusCd") = "O" And CurUser().IsManager)
        btnVoid.Visible = (r("StatusCd") = "O" And r("AmtPaid") = 0 And CurUser().IsManager)
        btnDue.Visible = CurUser().IsManager
        gvPay.DataSource = DB.GetTable("usp_Payment_ListByInvoice", "@InvoiceID", id)
        gvPay.DataBind()
        gvPay.Columns(4).Visible = CurUser().IsManager
        gvCM.DataSource = DB.GetTable("usp_CreditMemo_ListByInvoice", "@InvoiceID", id)
        gvCM.DataBind()
    End Sub

    Protected Sub btnDue_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnDue.Click
        Dim d As Date
        If Not Date.TryParse(txtDue.Text, d) Then
            lblErr.Text = "Bad date."
            Exit Sub
        End If
        DB.RunProc("usp_Invoice_UpdateDueDate", "@InvoiceID", Session("InvoiceID"), "@DueDate", d)
        lblOk.Text = "Due date changed."
        LoadInv()
    End Sub

    Protected Sub btnVoid_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnVoid.Click
        If DB.Scalar("usp_Invoice_Void", "@InvoiceID", Session("InvoiceID")) = 1 Then
            lblOk.Text = "Invoice voided. The rental can be invoiced again."
        Else
            lblErr.Text = "Can't void an invoice with payments."
        End If
        LoadInv()
    End Sub

    Protected Sub gvPay_RowDeleting(ByVal sender As Object, ByVal e As GridViewDeleteEventArgs) Handles gvPay.RowDeleting
        DB.RunProc("usp_Payment_Delete", "@PaymentID", gvPay.DataKeys(e.RowIndex).Value)
        LoadInv()
    End Sub
End Class
