Public Class RentalExtend
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("RentalID") Is Nothing Then Response.Redirect("Rentals.aspx")
        If Not IsPostBack Then
            Dim r As DataRow = DB.GetTable("usp_Rental_Get", "@RentalID", Session("RentalID")).Rows(0)
            If r("StatusCd") <> "O" Then Response.Redirect("RentalView.aspx")
            lblNo.Text = r("RentalNo")
            lblCust.Text = Server.HtmlEncode(r("CustName"))
            lblDue.Text = FmtDate(r("DueDate"))
            ViewState("start") = r("StartDate")
        End If
    End Sub

    Protected Sub btnSave_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSave.Click
        Dim d As Date
        If Not Date.TryParse(txtNewDue.Text, d) Then
            lblErr.Text = "Enter a valid date."
            Return
        End If
        If d <= CDate(lblDue.Text) Then
            lblErr.Text = "New due date must be after the current one."
            Return
        End If
        If (d - CDate(ViewState("start"))).Days > CInt(GetAppSetting("MaxRentalDays")) And Not CurUser().IsManager Then
            lblErr.Text = "Only a manager can go past " & GetAppSetting("MaxRentalDays") & " days."
            Return
        End If
        DB.RunProc("usp_Rental_Extend", "@RentalID", Session("RentalID"), "@NewDueDate", d, "@EmpID", CurUser().EmpID, "@Reason", txtReason.Text)
        Session("Flash") = "Rental extended to " & FmtDate(d) & "."
        Response.Redirect("RentalView.aspx")
    End Sub
End Class
