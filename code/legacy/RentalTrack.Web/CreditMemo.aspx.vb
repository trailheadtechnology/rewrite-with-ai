Public Class CreditMemo
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("InvoiceID") Is Nothing Then Response.Redirect("Rentals.aspx")
        If Not CurUser().IsManager Then Response.Redirect("InvoiceView.aspx")
        If Not IsPostBack Then
            Dim r As DataRow = DB.GetTable("usp_Invoice_Get", "@InvoiceID", Session("InvoiceID")).Rows(0)
            If r("StatusCd") <> "O" Then Response.Redirect("InvoiceView.aspx")
            lblInv.Text = r("InvoiceNo")
            ViewState("bal") = r("TotalAmt") - r("AmtPaid")
            lblBal.Text = FmtMoney(ViewState("bal"))
        End If
    End Sub

    Protected Sub btnSave_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSave.Click
        If Not IsNumeric(txtAmt.Text) OrElse CDec(txtAmt.Text) <= 0 OrElse CDec(txtAmt.Text) > ViewState("bal") Then
            lblErr.Text = "Credit must be between zero and the balance."
            Exit Sub
        End If
        If txtReason.Text.Trim() = "" Then
            lblErr.Text = "Enter a reason."
            Exit Sub
        End If
        DB.RunProc("usp_CreditMemo_Insert", "@InvoiceID", Session("InvoiceID"), "@Amt", CDec(txtAmt.Text), "@Reason", txtReason.Text, "@EmpID", CurUser().EmpID)
        Response.Redirect("InvoiceView.aspx")
    End Sub
End Class
