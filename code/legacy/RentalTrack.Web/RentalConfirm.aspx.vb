Imports System.Text

Public Class RentalConfirm
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("CurrentUser") Is Nothing Then Response.Redirect("Login.aspx")
        If Session("NewRental") Is Nothing Then Response.Redirect("RentalNew.aspx")
        If Not IsPostBack Then ShowSummary()
    End Sub

    Private Function LineTotal(ByVal nDays As Integer, ByVal it As CartItem) As Decimal
        Dim wks As Integer = Math.Floor(nDays / 7)
        If wks = 0 Then
            Return Math.Min(nDays * it.DailyRate, it.WeeklyRate) * it.Qty
        End If
        Dim left As Integer = nDays - wks * 7
        Return (wks * it.WeeklyRate + left * it.DailyRate) * it.Qty
    End Function

    Private Sub ShowSummary()
        Dim c As RentalCart = Session("NewRental")
        Dim nDays As Integer = c.DueDate.Subtract(c.StartDate).Days
        Dim tot As Decimal = 0
        Dim sb As New StringBuilder
        sb.Append("<table class='frm'>")
        sb.Append("<tr><td class='lbl'>Customer</td><td>" & Server.HtmlEncode(c.CustName) & "</td></tr>")
        sb.Append("<tr><td class='lbl'>Dates</td><td>" & FmtDate(c.StartDate) & " to " & FmtDate(c.DueDate) & " (" & nDays & " days)</td></tr>")
        If c.PONumber <> "" Then sb.Append("<tr><td class='lbl'>PO</td><td>" & Server.HtmlEncode(c.PONumber) & "</td></tr>")
        sb.Append("</table><table class='grid'><tr><th>Equipment</th><th>Qty</th><th class='num'>Amount</th></tr>")
        For Each it As CartItem In c.Items
            Dim a As Decimal = LineTotal(nDays, it)
            tot += a
            sb.Append("<tr><td>" & Server.HtmlEncode(it.Descr) & "</td><td>" & it.Qty & "</td><td class='num'>" & FmtMoney(a) & "</td></tr>")
        Next
        sb.Append("<tr><td colspan='2'><b>Total before tax</b></td><td class='num'><b>" & FmtMoney(tot) & "</b></td></tr></table>")
        litSummary.Text = sb.ToString()
        ViewState("Tot") = tot
    End Sub

    Protected Sub btnBack_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnBack.Click
        Response.Redirect("RentalNewItems.aspx")
    End Sub

    Protected Sub btnSave_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSave.Click
        Dim c As RentalCart = Session("NewRental")
        Dim u As UserInfo = Session("CurrentUser")
        Dim tot As Decimal = ViewState("Tot")

        Dim cr As DataRow = DB.GetTable("usp_Rental_CheckCredit", "@CustomerID", c.CustomerID).Rows(0)
        If cr("Exposure") + tot > cr("CreditLimit") And Not u.IsManager Then
            lblErr.Text = "This rental puts the customer over their credit limit. A manager has to write it."
            Exit Sub
        End If
        For Each it As CartItem In c.Items
            If it.Qty > DB.Scalar("usp_CheckAvailability", "@EquipmentID", it.EquipmentID, "@BranchID", c.BranchID) Then
                lblErr.Text = it.Descr & " is no longer available."
                Exit Sub
            End If
        Next

        Dim id As Integer = DB.Scalar("usp_Rental_Insert", "@CustomerID", c.CustomerID, "@BranchID", c.BranchID, "@EmpID", u.EmpID, _
            "@StartDate", c.StartDate, "@DueDate", c.DueDate, "@PONumber", IIf(c.PONumber = "", Nothing, c.PONumber), _
            "@Notes", IIf(c.Notes = "", Nothing, c.Notes), "@RentalAmt", tot)
        Dim nDays As Integer = c.DueDate.Subtract(c.StartDate).Days
        For Each it As CartItem In c.Items
            DB.RunProc("usp_RentalItem_Insert", "@RentalID", id, "@EquipmentID", it.EquipmentID, "@Qty", it.Qty, _
                "@DailyRate", it.DailyRate, "@WeeklyRate", it.WeeklyRate, "@LineAmt", LineTotal(nDays, it))
        Next
        Session.Remove("NewRental")
        Session("RentalID") = id
        Session("Flash") = "Rental created."
        Response.Redirect("RentalView.aspx")
    End Sub
End Class
