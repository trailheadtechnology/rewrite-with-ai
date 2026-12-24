Public Class RentalReturn
    Inherits BasePage

    Private feeTot As Decimal
    Private Const GRACE As Integer = 1

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("RentalID") Is Nothing Then Response.Redirect("Rentals.aspx")
        If Not IsPostBack Then
            Dim r As DataRow = DB.GetTable("usp_Rental_Get", "@RentalID", Session("RentalID")).Rows(0)
            If r("StatusCd") <> "O" Then Response.Redirect("RentalView.aspx")
            lblNo.Text = r("RentalNo")
            lblInfo.Text = Server.HtmlEncode(r("CustName")) & ", due " & FmtDate(r("DueDate"))
            ViewState("Due") = r("DueDate")
            ViewState("Start") = r("StartDate")
            txtRetDate.Text = FmtDateBox(BizDate())
            Session("ReturnItems") = DB.GetTable("usp_Return_GetOpenItems", "@RentalID", Session("RentalID"))
            BindGrid()
        End If
    End Sub

    Private Sub BindGrid()
        feeTot = 0
        gvReturn.DataSource = Session("ReturnItems")
        gvReturn.DataBind()
    End Sub

    Private Function CalcFee(ByVal row As DataRow, ByVal qty As Integer) As Decimal
        Dim dRet As Date = CDate(txtRetDate.Text)
        Dim late As Integer = DateDiff(DateInterval.Day, CDate(ViewState("Due")), dRet)
        late = late - GRACE
        If late <= 0 Then Return 0
        Dim perDay As Decimal = row("DailyRate") * row("LateFeePct")
        Return Math.Round(late * perDay * qty, 2)
    End Function

    Protected Sub gvReturn_RowDataBound(ByVal sender As Object, ByVal e As GridViewRowEventArgs) Handles gvReturn.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            Dim f As Decimal = CalcFee(CType(e.Row.DataItem, DataRowView).Row, e.Row.DataItem("QtyOut"))
            CType(e.Row.FindControl("lblFee"), Label).Text = FmtMoney(f)
            feeTot += f
        ElseIf e.Row.RowType = DataControlRowType.Footer Then
            CType(e.Row.FindControl("lblFeeTot"), Label).Text = FmtMoney(feeTot)
        End If
    End Sub

    Private Function DateOk() As Boolean
        Dim d As Date
        If Not Date.TryParse(txtRetDate.Text, d) Then
            lblErr.Text = "Enter a valid return date."
            Return False
        End If
        If d < CDate(ViewState("Start")) Or d > BizDate() Then
            lblErr.Text = "Return date must be between the start date and today."
            Return False
        End If
        Return True
    End Function

    Protected Sub btnCalc_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnCalc.Click
        If DateOk() Then Recalc()
    End Sub

    Protected Sub btnReturn_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnReturn.Click
        If Not DateOk() Then Exit Sub
        Dim dt As DataTable = Session("ReturnItems")
        If dt Is Nothing Then Response.Redirect("RentalReturn.aspx")
        Dim n As Integer = 0
        Dim q As Integer
        For Each gr As GridViewRow In gvReturn.Rows
            If CType(gr.FindControl("chkBack"), CheckBox).Checked Then
                If Not Integer.TryParse(CType(gr.FindControl("txtRetQty"), TextBox).Text, q) OrElse q < 1 OrElse q > dt.Rows(gr.RowIndex)("QtyOut") Then
                    lblErr.Text = "Check the quantity on line " & (gr.RowIndex + 1) & "."
                    Exit Sub
                End If
                n += 1
            End If
        Next
        If n = 0 Then
            lblErr.Text = "Nothing checked."
            Exit Sub
        End If

        For Each gr As GridViewRow In gvReturn.Rows
            If CType(gr.FindControl("chkBack"), CheckBox).Checked Then
                q = CInt(CType(gr.FindControl("txtRetQty"), TextBox).Text)
                DB.RunProc("usp_Return_Item", "@RentalItemID", gvReturn.DataKeys(gr.RowIndex).Value, "@Qty", q, _
                    "@LateFee", CalcFee(dt.Rows(gr.RowIndex), q))
            End If
        Next
        DB.RunProc("usp_Return_Complete", "@RentalID", Session("RentalID"), "@ReturnDate", CDate(txtRetDate.Text))
        Session.Remove("ReturnItems")

        Dim r As DataRow = DB.GetTable("usp_Rental_Get", "@RentalID", Session("RentalID")).Rows(0)
        pnlEntry.Visible = False
        pnlDone.Visible = True
        If r("StatusCd") = "R" Then
            lblDone.Text = "All equipment is back."
            lnkInvoice.NavigateUrl = "InvoiceCreate.aspx?rental=" & Session("RentalID")
        Else
            lblDone.Text = "Return saved. Some equipment is still out."
            lnkInvoice.Visible = False
        End If
        gvFees.DataSource = DB.GetTable("usp_LateFee_GetByRental", "@RentalID", Session("RentalID"))
        gvFees.DataBind()
    End Sub

    Private Sub Recalc()
        Dim dt As DataTable = Session("ReturnItems")
        If dt Is Nothing Then Response.Redirect("RentalReturn.aspx")
        Dim q As Integer
        Dim f As Decimal
        feeTot = 0
        For Each gr As GridViewRow In gvReturn.Rows
            f = 0
            If CType(gr.FindControl("chkBack"), CheckBox).Checked Then
                If Not Integer.TryParse(CType(gr.FindControl("txtRetQty"), TextBox).Text, q) OrElse q < 1 OrElse q > dt.Rows(gr.RowIndex)("QtyOut") Then
                    lblErr.Text = "Check the quantity on line " & (gr.RowIndex + 1) & "."
                    Exit Sub
                End If
                f = CalcFee(dt.Rows(gr.RowIndex), q)
            End If
            CType(gr.FindControl("lblFee"), Label).Text = FmtMoney(f)
            feeTot += f
        Next
        CType(gvReturn.FooterRow.FindControl("lblFeeTot"), Label).Text = FmtMoney(feeTot)
    End Sub
End Class
