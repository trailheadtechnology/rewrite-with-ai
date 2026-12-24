Public Class InvoicePrint
    Inherits System.Web.UI.Page

    Protected Inv As DataRow

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("CurrentUser") Is Nothing Then Response.Redirect("Login.aspx")
        If Session("InvoiceID") Is Nothing Then Response.Redirect("Rentals.aspx")
        Dim id As Integer = Session("InvoiceID")
        Inv = DB.GetTable("usp_Invoice_Get", "@InvoiceID", id).Rows(0)
        Dim a As DataRow = DB.GetTable("usp_Invoice_GetBillTo", "@InvoiceID", id).Rows(0)
        litFrom.Text = a("BranchName") & "<br />" & a("BranchAddr") & ", " & a("BranchCity") & ", " & a("BranchState") & "<br />" & a("BranchPhone")
        litTo.Text = "<b>Bill to</b><br />" & Server.HtmlEncode(a("CustName")) & "<br />" & Server.HtmlEncode(a("Addr1").ToString()) & "<br />" & _
            Server.HtmlEncode(a("City").ToString() & ", " & a("State").ToString() & " " & a("Zip").ToString())
        rptLines.DataSource = DB.GetTable("usp_InvoiceLines_Get", "@InvoiceID", id)
        rptLines.DataBind()
        DB.RunProc("usp_Invoice_MarkPrinted", "@InvoiceID", id)
    End Sub
End Class
