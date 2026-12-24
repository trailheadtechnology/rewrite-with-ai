Public Class CustStatement
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("SelectedCustomer") Is Nothing Then Response.Redirect("CustomerSearch.aspx")
        If Not IsPostBack Then
            txtTo.Text = FmtDateBox(BizDate())
            txtFrom.Text = FmtDateBox(BizDate().AddMonths(-3))
            RunIt()
        End If
    End Sub

    Private Sub RunIt()
        Dim c As CustomerInfo = Session("SelectedCustomer")
        Dim d1, d2 As Date
        lblCust.Text = Server.HtmlEncode(c.CustName)
        If Not Date.TryParse(txtFrom.Text, d1) OrElse Not Date.TryParse(txtTo.Text, d2) Then
            lblErr.Text = "Enter valid dates."
            Exit Sub
        End If
        Dim ds As DataSet = DB.GetDataSet("usp_Cust_Statement", "@CustomerID", c.CustomerID, "@FromDate", d1, "@ToDate", d2)
        Dim bal As Decimal = ds.Tables(1).Rows(0)(0)
        Dim h As String = "<table class='grid'><tr><th>Date</th><th>Type</th><th>Ref</th><th class='num'>Amount</th><th class='num'>Balance</th></tr>"
        h &= "<tr><td colspan='4'>Opening balance</td><td class='num'>" & FmtMoney(bal) & "</td></tr>"
        For Each r As DataRow In ds.Tables(0).Rows
            bal = bal + r("Amt")
            h &= "<tr><td>" & FmtDate(r("TranDate")) & "</td><td>" & r("TranType") & "</td><td>" & r("RefNo") & "</td><td class='num'>" & FmtMoney(r("Amt")) & "</td><td class='num'>" & FmtMoney(bal) & "</td></tr>"
        Next
        h &= "<tr><td colspan='4'><b>Balance due</b></td><td class='num'><b>" & FmtMoney(bal) & "</b></td></tr></table>"
        litStmt.Text = h
    End Sub

    Protected Sub btnRun_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnRun.Click
        RunIt()
    End Sub
End Class
