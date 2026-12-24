Imports System.Data.SqlClient
Imports System.Text

Public Class rptRevenue
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not CurUser().IsManager Then Response.Redirect("Default.aspx")
        If Not IsPostBack Then
            FillBranches(ddlBranch, True)
            Dim f As ReportFilter = ReportFilter.Current()
            txtFrom.Text = FmtDateBox(f.FromDate)
            txtTo.Text = FmtDateBox(f.ToDate)
            ddlBranch.SelectedValue = f.BranchID
            RunReport()
        End If
    End Sub

    Protected Sub btnRun_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnRun.Click
        Dim d1, d2 As Date
        If Not Date.TryParse(txtFrom.Text, d1) OrElse Not Date.TryParse(txtTo.Text, d2) Then
            lblErr.Text = "Enter valid dates."
            Exit Sub
        End If
        Dim f As ReportFilter = ReportFilter.Current()
        f.FromDate = d1
        f.ToDate = d2
        f.BranchID = CInt(ddlBranch.SelectedValue)
        RunReport()
    End Sub

    Private Sub RunReport()
        Dim f As ReportFilter = Session("RptFilter")
        Dim sb As New StringBuilder
        Dim t(5) As Decimal
        Dim i As Integer
        sb.Append("<table class='grid'><tr><th>Month</th><th>Invoices</th><th class='num'>Rental</th><th class='num'>Discount</th><th class='num'>Late Fees</th><th class='num'>Damage</th><th class='num'>Tax</th><th class='num'>Total</th></tr>")
        Using cn As New SqlConnection(DB.ConnStr)
            Dim cmd As New SqlCommand("SELECT YEAR(i.InvoiceDate) AS Y, MONTH(i.InvoiceDate) AS M, COUNT(*) AS Cnt, " & _
                "SUM(i.RentalAmt) AS A1, SUM(i.DiscountAmt) AS A2, SUM(i.LateFeeAmt) AS A3, SUM(i.DamageAmt) AS A4, SUM(i.TaxAmt) AS A5, SUM(i.TotalAmt) AS A6 " & _
                "FROM Invoices i WITH (NOLOCK) INNER JOIN Rentals r WITH (NOLOCK) ON r.RentalID = i.RentalID " & _
                "WHERE i.StatusCd <> 'V' AND i.InvoiceDate BETWEEN @d1 AND @d2 AND (@br = 0 OR r.BranchID = @br) " & _
                "GROUP BY YEAR(i.InvoiceDate), MONTH(i.InvoiceDate) ORDER BY 1, 2", cn)
            cmd.Parameters.AddWithValue("@d1", f.FromDate)
            cmd.Parameters.AddWithValue("@d2", f.ToDate)
            cmd.Parameters.AddWithValue("@br", f.BranchID)
            cn.Open()
            Dim rd As SqlDataReader = cmd.ExecuteReader()
            While rd.Read()
                sb.Append("<tr><td>" & MonthName(rd("M")) & " " & rd("Y") & "</td><td>" & rd("Cnt") & "</td>")
                For i = 1 To 6
                    sb.Append("<td class='num'>" & FmtMoney(rd("A" & i)) & "</td>")
                    t(i - 1) += rd("A" & i)
                Next
                sb.Append("</tr>")
            End While
        End Using
        sb.Append("<tr><td colspan='2'><b>Total</b></td>")
        For i = 0 To 5
            sb.Append("<td class='num'><b>" & FmtMoney(t(i)) & "</b></td>")
        Next
        sb.Append("</tr></table>")
        litReport.Text = sb.ToString()
    End Sub
End Class
