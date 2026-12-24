<%@ Page Language="VB" AutoEventWireup="false" CodeBehind="InvoicePrint.aspx.vb" Inherits="RentalTrack.InvoicePrint" %>
<!DOCTYPE html>
<html>
<head runat="server">
    <title>Invoice</title>
    <link href="Styles/site.css" rel="stylesheet" type="text/css" />
</head>
<body style="background:#fff">
    <form id="form1" runat="server">
        <div style="width:680px;margin:20px auto">
            <div class="noprint" style="float:right"><a href="javascript:window.print()">Print</a></div>
            <h1><%= Server.HtmlEncode(GetAppSetting("CompanyName")) %></h1>
            <asp:Literal ID="litFrom" runat="server" />
            <h2>INVOICE <%= Inv("InvoiceNo") %></h2>
            <table class="frm" style="width:100%"><tr>
                <td><asp:Literal ID="litTo" runat="server" /></td>
                <td>Date: <%= FmtDate(Inv("InvoiceDate")) %><br />Due: <%= FmtDate(Inv("DueDate")) %><br />Rental: <%= Inv("RentalNo") %><br />PO: <%= Server.HtmlEncode(Inv("PONumber").ToString()) %></td>
            </tr></table>
            <asp:Repeater ID="rptLines" runat="server">
                <HeaderTemplate><table class="grid"><tr><th>Description</th><th>Qty</th><th class="num">Amount</th></tr></HeaderTemplate>
                <ItemTemplate><tr><td><%# Server.HtmlEncode(Eval("Descr")) %></td><td><%# Eval("Qty") %></td><td class="num"><%# FmtMoney(Eval("Amt")) %></td></tr></ItemTemplate>
                <FooterTemplate></table></FooterTemplate>
            </asp:Repeater>
            <table class="totals" style="float:right">
                <tr><td>Subtotal</td><td class="num"><%= FmtMoney(Inv("RentalAmt") + Inv("LateFeeAmt") + Inv("DamageAmt")) %></td></tr>
                <tr><td>Discount</td><td class="num"><%= FmtMoney(0 - Inv("DiscountAmt")) %></td></tr>
                <tr><td>Tax</td><td class="num"><%= FmtMoney(Inv("TaxAmt")) %></td></tr>
                <tr><td>Paid</td><td class="num"><%= FmtMoney(0 - Inv("AmtPaid")) %></td></tr>
                <tr><td><b>Amount due</b></td><td class="num"><b><%= FmtMoney(Inv("TotalAmt") - Inv("AmtPaid")) %></b></td></tr>
            </table>
        </div>
    </form>
</body>
</html>
