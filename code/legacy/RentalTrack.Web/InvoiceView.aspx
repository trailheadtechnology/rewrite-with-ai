<%@ Page Title="Invoice" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="InvoiceView.aspx.vb" Inherits="RentalTrack.InvoiceView" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Invoice <asp:Label ID="lblNo" runat="server" /></h1>
    <asp:Label ID="lblOk" runat="server" CssClass="ok" EnableViewState="false" />
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <table class="frm">
        <tr><td class="lbl">Customer</td><td><asp:Label ID="lblCust" runat="server" /></td><td class="lbl">Rental</td><td><asp:HyperLink ID="lnkRental" runat="server" /></td></tr>
        <tr><td class="lbl">Date</td><td><asp:Label ID="lblDate" runat="server" /></td><td class="lbl">Status</td><td><asp:Label ID="lblStatus" runat="server" /></td></tr>
        <tr><td class="lbl">Due</td><td colspan="3"><asp:TextBox ID="txtDue" runat="server" TextMode="Date" /> <asp:Button ID="btnDue" runat="server" Text="Change" /></td></tr>
    </table>
    <asp:GridView ID="gvLines" runat="server" CssClass="grid" AutoGenerateColumns="false">
        <Columns>
            <asp:BoundField HeaderText="#" DataField="LineNum" />
            <asp:BoundField HeaderText="Description" DataField="Descr" />
            <asp:BoundField HeaderText="Qty" DataField="Qty" />
            <asp:BoundField HeaderText="Amount" DataField="Amt" DataFormatString="{0:c}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
        </Columns>
    </asp:GridView>
    <asp:Literal ID="litTotals" runat="server" />
    <asp:HyperLink ID="lnkPrint" runat="server" Text="Print" NavigateUrl="InvoicePrint.aspx" Target="_blank" /> |
    <asp:HyperLink ID="lnkPay" runat="server" Text="Enter payment" /> |
    <asp:HyperLink ID="lnkCredit" runat="server" Text="Credit memo" NavigateUrl="CreditMemo.aspx" />
    <asp:Button ID="btnVoid" runat="server" Text="Void" OnClientClick="return confirm('Void this invoice?');" />
    <h2>Payments</h2>
    <asp:GridView ID="gvPay" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="PaymentID" EmptyDataText="None.">
        <Columns>
            <asp:BoundField HeaderText="Date" DataField="PayDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Amount" DataField="Amt" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Method" DataField="PayMethod" />
            <asp:BoundField HeaderText="Ref" DataField="RefNo" />
            <asp:CommandField ShowDeleteButton="true" DeleteText="Reverse" />
        </Columns>
    </asp:GridView>
    <h2>Credits</h2>
    <asp:GridView ID="gvCM" runat="server" CssClass="grid" AutoGenerateColumns="false" EmptyDataText="None.">
        <Columns>
            <asp:BoundField HeaderText="Credit" DataField="CMNo" />
            <asp:BoundField HeaderText="Date" DataField="CMDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Amount" DataField="Amt" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Reason" DataField="Reason" />
        </Columns>
    </asp:GridView>
</asp:Content>
