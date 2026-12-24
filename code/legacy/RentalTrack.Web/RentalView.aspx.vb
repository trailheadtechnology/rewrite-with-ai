Public Class RentalView
    Inherits BasePage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Request.QueryString("id") <> "" Then Session("RentalID") = CInt(Request.QueryString("id"))
        If Session("RentalID") Is Nothing Then Response.Redirect("Rentals.aspx")
        If Not IsPostBack Then
            If Session("Flash") IsNot Nothing Then
                lblOk.Text = Session("Flash")
                Session.Remove("Flash")
            End If
            LoadRental()
        End If
    End Sub

    Private Sub LoadRental()
        Dim id As Integer = Session("RentalID")
        Dim dt As DataTable = DB.GetTable("usp_Rental_Get", "@RentalID", id)
        If dt.Rows.Count = 0 Then Response.Redirect("Rentals.aspx")
        Dim r As DataRow = dt.Rows(0)
        lblNo.Text = r("RentalNo")
        lnkCust.Text = Server.HtmlEncode(r("CustName"))
        lnkCust.NavigateUrl = "CustomerEdit.aspx?id=" & r("CustomerID")
        lblStatus.Text = r("StatusDesc")
        lblBranch.Text = r("BranchName")
        lblEmp.Text = r("EmpName").ToString()
        lblStart.Text = FmtDate(r("StartDate"))
        lblDue.Text = FmtDate(r("DueDate"))
        If r("StatusCd") = "O" And r("DueDate") < BizDate() Then
            lblDue.Text &= " <span style='color:red'>" & DateDiff(DateInterval.Day, r("DueDate"), BizDate()) & " days late</span>"
        End If
        lblReturned.Text = FmtDate(r("ReturnDate"))
        lblAmt.Text = FmtMoney(r("RentalAmt"))
        lblLate.Text = FmtMoney(r("LateFee"))
        lblDamage.Text = FmtMoney(r("DamageTotal"))
        txtPO.Text = r("PONumber").ToString()
        txtNotes.Text = r("Notes").ToString()

        Dim inv As DataTable = DB.GetTable("usp_Invoice_GetByRental", "@RentalID", id)
        lnkInv.Text = ""
        If inv.Rows.Count > 0 Then
            lnkInv.Text = inv.Rows(0)("InvoiceNo")
            lnkInv.NavigateUrl = "InvoiceView.aspx?id=" & inv.Rows(0)("InvoiceID")
        End If

        gvItems.DataSource = DB.GetTable("usp_RentalItems_Get", "@RentalID", id)
        gvItems.DataBind()
        gvExt.DataSource = DB.GetTable("usp_RentalExt_GetByRental", "@RentalID", id)
        gvExt.DataBind()
        pnlExt.Visible = gvExt.Rows.Count > 0
        gvDmg.DataSource = DB.GetTable("usp_Damage_ListByRental", "@RentalID", id)
        gvDmg.DataBind()
        pnlDmg.Visible = gvDmg.Rows.Count > 0

        Dim st As String = r("StatusCd")
        btnReturn.Visible = (st = "O")
        btnExtend.Visible = (st = "O")
        btnDamage.Visible = (st = "O" Or st = "R")
        btnInvoice.Visible = (st = "R")
        btnWaive.Visible = (st = "R" And r("LateFee") > 0 And CurUser().IsManager)
        btnCancel.Visible = (st = "O")
    End Sub

    Protected Sub btnReturn_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnReturn.Click
        Response.Redirect("RentalReturn.aspx")
    End Sub
    Protected Sub btnExtend_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnExtend.Click
        Response.Redirect("RentalExtend.aspx")
    End Sub
    Protected Sub btnDamage_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnDamage.Click
        Response.Redirect("DamageCharge.aspx")
    End Sub
    Protected Sub btnInvoice_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnInvoice.Click
        Response.Redirect("InvoiceCreate.aspx?rental=" & Session("RentalID"))
    End Sub

    Protected Sub btnWaive_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnWaive.Click
        DB.RunProc("usp_LateFee_Waive", "@RentalID", Session("RentalID"), "@EmpID", CurUser().EmpID)
        lblOk.Text = "Late fee waived."
        LoadRental()
    End Sub

    Protected Sub btnCancel_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnCancel.Click
        Dim n As Integer = DB.ScalarSql("SELECT COUNT(*) FROM RentalItems WHERE ReturnedQty > 0 AND RentalID = " & CInt(Session("RentalID")))
        If n > 0 Then
            lblErr.Text = "Some equipment is already back. Return the rest instead."
            Exit Sub
        End If
        DB.RunProc("usp_Rental_Cancel", "@RentalID", Session("RentalID"))
        lblOk.Text = "Rental cancelled."
        LoadRental()
    End Sub

    Protected Sub btnPO_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnPO.Click
        DB.RunProc("usp_Rental_UpdatePO", "@RentalID", Session("RentalID"), "@PONumber", txtPO.Text.Trim())
        lblOk.Text = "Saved."
        LoadRental()
    End Sub

    Protected Sub btnNotes_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnNotes.Click
        DB.RunProc("usp_Rental_UpdateNotes", "@RentalID", Session("RentalID"), "@Notes", Left(txtNotes.Text, 500))
        lblOk.Text = "Saved."
        LoadRental()
    End Sub
End Class
