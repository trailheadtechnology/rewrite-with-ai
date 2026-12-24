<%@ Page Title="Create Invoice" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="InvoiceCreate.aspx.vb" Inherits="RentalTrack.InvoiceCreate" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Create Invoice</h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <asp:Panel ID="pnlList" runat="server">
        <asp:GridView ID="gvReady" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="RentalID" EmptyDataText="Nothing to invoice.">
            <Columns>
                <asp:ButtonField HeaderText="Rental" DataTextField="RentalNo" CommandName="Pick" />
                <asp:BoundField HeaderText="Customer" DataField="CustName" />
                <asp:BoundField HeaderText="Returned" DataField="ReturnDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:TemplateField HeaderText="Charges"><ItemTemplate><%# FmtMoney(Eval("RentalAmt") + Eval("LateFee") + Eval("DamageTotal")) %></ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView>
    </asp:Panel>
    <asp:Panel ID="pnlPreview" runat="server" Visible="false">
        <asp:Label ID="lblHead" runat="server" Font-Bold="true" />
        <asp:GridView ID="gvLines" runat="server" CssClass="grid" AutoGenerateColumns="false">
            <Columns>
                <asp:BoundField HeaderText="Description" DataField="Descr" />
                <asp:BoundField HeaderText="Qty" DataField="Qty" />
                <asp:BoundField HeaderText="Amount" DataField="Amt" DataFormatString="{0:c}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
            </Columns>
        </asp:GridView>
        <table class="totals">
            <tr><td>Rental</td><td class="num"><asp:Label ID="lblRent" runat="server" /></td></tr>
            <tr><td>Discount</td><td class="num"><asp:Label ID="lblDisc" runat="server" /></td></tr>
            <tr><td>Late fees</td><td class="num"><asp:Label ID="lblLate" runat="server" /></td></tr>
            <tr><td>Damage</td><td class="num"><asp:Label ID="lblDmg" runat="server" /></td></tr>
            <tr><td>Tax</td><td class="num"><asp:Label ID="lblTax" runat="server" /></td></tr>
            <tr><td><b>Total</b></td><td class="num"><asp:Label ID="lblTotal" runat="server" Font-Bold="true" /></td></tr>
        </table>
        <asp:Button ID="btnCreate" runat="server" Text="Create Invoice" />
        <a href="InvoiceCreate.aspx">Back to list</a>
    </asp:Panel>
</asp:Content>
