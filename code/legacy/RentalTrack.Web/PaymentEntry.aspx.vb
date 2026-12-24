Public Class PaymentEntry
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            ddlCust.DataSource = DB.GetTable("usp_Customer_GetList")
            ddlCust.DataTextField = "DisplayName"
            ddlCust.DataValueField = "CustomerID"
            ddlCust.DataBind()
            If Request.QueryString("cust") <> "" Then
                ddlCust.SelectedValue = Request.QueryString("cust")
            ElseIf Session("SelectedCustomer") IsNot Nothing Then
                ddlCust.SelectedValue = CType(Session("SelectedCustomer"), CustomerInfo).CustomerID
            End If
            LoadGrids()
        End If
    End Sub

    Private Sub LoadGrids()
        Dim dt As DataTable = DB.GetTable("usp_Invoice_OpenByCustomer", "@CustomerID", CInt(ddlCust.SelectedValue))
        Session("OpenInv") = dt
        gvOpen.DataSource = dt
        gvOpen.DataBind()
        gvRecent.DataSource = DB.GetTable("usp_Payment_RecentByCustomer", "@CustomerID", CInt(ddlCust.SelectedValue))
        gvRecent.DataBind()
    End Sub

    Protected Sub ddlCust_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles ddlCust.SelectedIndexChanged
        Session("SelectedCustomer") = CustomerInfo.Load(CInt(ddlCust.SelectedValue))
        LoadGrids()
    End Sub

    Protected Sub btnPost_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnPost.Click
        Dim dt As DataTable = Session("OpenInv")
        Dim t As String
        Dim n As Integer = 0
        For Each gr As GridViewRow In gvOpen.Rows
            t = CType(gr.FindControl("txtAmt"), TextBox).Text.Trim()
            If t <> "" Then
                If Not IsNumeric(t) OrElse CDec(t) <= 0 Then
                    lblErr.Text = "Amounts must be more than zero."
                    Exit Sub
                End If
                Dim rows() As DataRow = dt.Select("InvoiceID = " & gvOpen.DataKeys(gr.RowIndex).Value)
                If rows.Length = 0 OrElse CDec(t) > rows(0)("Balance") Then
                    lblErr.Text = "Payment is more than the balance."
                    Exit Sub
                End If
                n += 1
            End If
        Next
        If n = 0 Then
            lblErr.Text = "Enter an amount."
            Exit Sub
        End If
        For Each gr As GridViewRow In gvOpen.Rows
            t = CType(gr.FindControl("txtAmt"), TextBox).Text.Trim()
            If t <> "" Then
                DB.RunProc("usp_Payment_Insert", "@InvoiceID", gvOpen.DataKeys(gr.RowIndex).Value, "@Amt", CDec(t), "@PayMethod", ddlMethod.SelectedValue, "@RefNo", txtRef.Text, "@EmpID", CurUser().EmpID)
            End If
        Next
        lblOk.Text = "Payment posted."
        txtRef.Text = ""
        LoadGrids()
    End Sub
End Class
