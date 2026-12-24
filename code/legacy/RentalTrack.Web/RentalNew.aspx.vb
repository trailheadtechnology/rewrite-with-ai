Public Class RentalNew
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            ddlCustomer.DataSource = DB.GetTable("usp_Customer_GetList")
            ddlCustomer.DataTextField = "DisplayName"
            ddlCustomer.DataValueField = "CustomerID"
            ddlCustomer.DataBind()
            ddlCustomer.Items.Insert(0, New ListItem("-- select --", "0"))
            FillBranches(ddlBranch, False)

            If Request.QueryString("back") = "1" And Session("NewRental") IsNot Nothing Then
                Dim c As RentalCart = Session("NewRental")
                ddlCustomer.SelectedValue = c.CustomerID
                ddlBranch.SelectedValue = c.BranchID
                txtStart.Text = FmtDateBox(c.StartDate)
                txtDue.Text = FmtDateBox(c.DueDate)
                txtPO.Text = c.PONumber
                txtNotes.Text = c.Notes
            Else
                Session.Remove("NewRental")
                ddlBranch.SelectedValue = CurUser().BranchID
                txtStart.Text = FmtDateBox(BizDate())
                txtDue.Text = FmtDateBox(BizDate().AddDays(1))
                If Session("SelectedCustomer") IsNot Nothing Then
                    ddlCustomer.SelectedValue = CType(Session("SelectedCustomer"), CustomerInfo).CustomerID
                End If
            End If
            ShowCredit()
        End If
    End Sub

    Private Sub ShowCredit()
        lblCredit.Text = ""
        If ddlCustomer.SelectedValue = "0" Then Exit Sub
        Dim r As DataRow = DB.GetTable("usp_Rental_CheckCredit", "@CustomerID", CInt(ddlCustomer.SelectedValue)).Rows(0)
        lblCredit.Text = "Credit used " & FmtMoney(r("Exposure")) & " of " & FmtMoney(r("CreditLimit"))
        If r("StatusCd") = "H" Then lblCredit.Text &= " <b style='color:red'>ON HOLD</b>"
    End Sub

    Protected Sub ddlCustomer_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles ddlCustomer.SelectedIndexChanged
        ShowCredit()
    End Sub

    Protected Sub btnNext_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnNext.Click
        Dim d1, d2 As Date
        If ddlCustomer.SelectedValue = "0" Then
            lblErr.Text = "Select a customer."
            Exit Sub
        End If
        If Not Date.TryParse(txtStart.Text, d1) Or Not Date.TryParse(txtDue.Text, d2) Then
            lblErr.Text = "Enter valid dates."
            Exit Sub
        End If
        If d2 <= d1 Then
            lblErr.Text = "Due date must be after start date."
            Exit Sub
        End If
        If DateDiff(DateInterval.Day, d1, d2) > CInt(GetAppSetting("MaxRentalDays")) Then
            lblErr.Text = "Rental is longer than the maximum of " & GetAppSetting("MaxRentalDays") & " days."
            Exit Sub
        End If
        Dim cust As CustomerInfo = CustomerInfo.Load(CInt(ddlCustomer.SelectedValue))
        If cust.OnHold And Not CurUser().IsManager Then
            lblErr.Text = "Customer is on hold. A manager has to write this rental."
            Exit Sub
        End If
        Session("SelectedCustomer") = cust

        Dim c As RentalCart = Session("NewRental")
        If c Is Nothing Then c = New RentalCart
        If c.BranchID <> CInt(ddlBranch.SelectedValue) Then c.Items.Clear()
        c.CustomerID = cust.CustomerID
        c.CustName = cust.CustName
        c.BranchID = CInt(ddlBranch.SelectedValue)
        c.StartDate = d1
        c.DueDate = d2
        c.PONumber = txtPO.Text.Trim()
        c.Notes = txtNotes.Text.Trim()
        Session("NewRental") = c
        Response.Redirect("RentalNewItems.aspx")
    End Sub
End Class
