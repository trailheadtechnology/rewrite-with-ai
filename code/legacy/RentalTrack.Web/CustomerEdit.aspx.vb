Public Class CustomerEdit
    Inherits BasePage

    Private ReadOnly Property CustID() As Integer
        Get
            Return CInt(ViewState("CustID"))
        End Get
    End Property

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            If Request.QueryString("id") <> "" Then
                ViewState("CustID") = CInt(Request.QueryString("id"))
            ElseIf Session("SelectedCustomer") IsNot Nothing Then
                ViewState("CustID") = CType(Session("SelectedCustomer"), CustomerInfo).CustomerID
            Else
                Response.Redirect("CustomerSearch.aspx")
            End If
            LoadCust()
        End If
    End Sub

    Private Sub LoadCust()
        pnlMore.Visible = (CustID > 0)
        btnHold.Visible = (CustID > 0 And CurUser().IsManager)
        If CustID = 0 Then
            lblTitle.Text = "New Customer"
            Exit Sub
        End If
        Dim dt As DataTable = DB.GetTable("usp_Customer_Get", "@CustomerID", CustID)
        If dt.Rows.Count = 0 Then Response.Redirect("CustomerSearch.aspx")
        With dt.Rows(0)
            lblTitle.Text = Server.HtmlEncode(.Item("CustName") & " (" & .Item("CustNo") & ")") & IIf(.Item("StatusCd") = "H", " - ON HOLD", "")
            txtName.Text = .Item("CustName")
            txtAddr.Text = .Item("Addr1").ToString()
            txtCity.Text = .Item("City").ToString()
            txtState.Text = .Item("State").ToString()
            txtZip.Text = .Item("Zip").ToString()
            txtPhone.Text = .Item("Phone").ToString()
            txtEmail.Text = .Item("Email").ToString()
            txtLimit.Text = CDec(.Item("CreditLimit")).ToString("0.00")
            txtDisc.Text = CDec(.Item("DiscountPct")).ToString("0.##")
            chkExempt.Checked = .Item("TaxExempt")
            btnHold.Text = IIf(.Item("StatusCd") = "H", "Release Hold", "Hold")
            ViewState("Hold") = (.Item("StatusCd") = "H")
        End With
        Session("SelectedCustomer") = CustomerInfo.Load(CustID)
        Dim b As DataRow = DB.GetTable("usp_Cust_GetBalance", "@CustomerID", CustID).Rows(0)
        lblBal.Text = FmtMoney(b("Balance"))
        lblPast.Text = IIf(b("PastDue") > 0, FmtMoney(b("PastDue")) & " past due", "")
        gvContacts.DataSource = DB.GetTable("usp_CustContact_List", "@CustomerID", CustID)
        gvContacts.DataBind()
        rptNotes.DataSource = DB.GetTable("usp_CustNote_List", "@CustomerID", CustID)
        rptNotes.DataBind()
        gvHist.DataSource = DB.GetTable("usp_Rental_HistoryByCustomer", "@CustomerID", CustID)
        gvHist.DataBind()
    End Sub

    Protected Sub btnSave_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSave.Click
        If Not IsNumeric(txtLimit.Text) Or Not IsNumeric(txtDisc.Text) Then
            lblErr.Text = "Credit limit and discount must be numbers."
            Exit Sub
        End If
        If CDec(txtDisc.Text) < 0 Or CDec(txtDisc.Text) > 25 Then
            lblErr.Text = "Discount can't be more than 25%."
            Exit Sub
        End If
        If CDec(txtDisc.Text) > 10 And Not CurUser().IsManager Then
            lblErr.Text = "Discounts over 10% need a manager."
            Exit Sub
        End If
        If CustID = 0 Then
            ViewState("CustID") = CInt(DB.Scalar("usp_Customer_Insert", "@CustName", txtName.Text.Trim(), "@Addr1", txtAddr.Text, "@City", txtCity.Text, "@State", txtState.Text.ToUpper(), "@Zip", txtZip.Text, _
                "@Phone", txtPhone.Text, "@Email", txtEmail.Text, "@CreditLimit", CDec(txtLimit.Text), "@TaxExempt", chkExempt.Checked, "@DiscountPct", CDec(txtDisc.Text)))
        Else
            DB.RunProc("usp_Customer_Update", "@CustomerID", CustID, "@CustName", txtName.Text.Trim(), "@Addr1", txtAddr.Text, "@City", txtCity.Text, "@State", txtState.Text.ToUpper(), "@Zip", txtZip.Text, _
                "@Phone", txtPhone.Text, "@Email", txtEmail.Text, "@CreditLimit", CDec(txtLimit.Text), "@TaxExempt", chkExempt.Checked, "@DiscountPct", CDec(txtDisc.Text))
        End If
        lblMsg.Text = "Saved."
        LoadCust()
    End Sub

    Protected Sub btnHold_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnHold.Click
        DB.RunProc("usp_Customer_SetHold", "@CustomerID", CustID, "@Hold", Not CBool(ViewState("Hold")))
        LoadCust()
    End Sub

    Protected Sub btnAddContact_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnAddContact.Click
        If txtCName.Text.Trim() = "" Then lblErr.Text = "Enter the contact's name." : Exit Sub
        DB.RunProc("usp_CustContact_Save", "@ContactID", 0, "@CustomerID", CustID, "@ContactName", txtCName.Text, "@Phone", txtCPhone.Text, "@Email", txtCEmail.Text, "@IsPrimary", chkCPrimary.Checked)
        txtCName.Text = ""
        txtCPhone.Text = ""
        txtCEmail.Text = ""
        LoadCust()
    End Sub

    Protected Sub gvContacts_RowDeleting(ByVal sender As Object, ByVal e As GridViewDeleteEventArgs) Handles gvContacts.RowDeleting
        DB.RunProc("usp_CustContact_Delete", "@ContactID", gvContacts.DataKeys(e.RowIndex).Value)
        LoadCust()
    End Sub

    Protected Sub btnAddNote_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnAddNote.Click
        If txtNote.Text.Trim() = "" Then lblErr.Text = "Enter a note." : Exit Sub
        DB.RunProc("usp_CustNote_Add", "@CustomerID", CustID, "@NoteText", txtNote.Text, "@EmpID", CurUser().EmpID)
        txtNote.Text = ""
        LoadCust()
    End Sub
End Class
