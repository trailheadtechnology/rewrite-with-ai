<%@ Page Title="Return" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="RentalReturn.aspx.vb" Inherits="RentalTrack.RentalReturn" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Return <asp:Label ID="lblNo" runat="server" /></h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <asp:Label ID="lblInfo" runat="server" />
    <asp:Panel ID="pnlEntry" runat="server">
        <p>Return date: <asp:TextBox ID="txtRetDate" runat="server" TextMode="Date" /> <asp:Button ID="btnCalc" runat="server" Text="Recalculate" /></p>
        <asp:GridView ID="gvReturn" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="RentalItemID" ShowFooter="true">
            <Columns>
                <asp:TemplateField HeaderText="Back">
                    <ItemTemplate><asp:CheckBox ID="chkBack" runat="server" Checked="true" /></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField HeaderText="Equipment" DataField="Descr" />
                <asp:BoundField HeaderText="Out" DataField="QtyOut" />
                <asp:TemplateField HeaderText="Returning">
                    <ItemTemplate><asp:TextBox ID="txtRetQty" runat="server" Width="40" Text='<%# Eval("QtyOut") %>' /></ItemTemplate>
                </asp:TemplateField>
                <asp:TemplateField HeaderText="Late Fee">
                    <ItemTemplate><asp:Label ID="lblFee" runat="server" /></ItemTemplate>
                    <FooterTemplate><asp:Label ID="lblFeeTot" runat="server" Font-Bold="true" /></FooterTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
        <br />
        <asp:Button ID="btnReturn" runat="server" Text="Complete Return" />
    </asp:Panel>
    <asp:Panel ID="pnlDone" runat="server" Visible="false">
        <asp:Label ID="lblDone" runat="server" CssClass="ok" />
        <asp:GridView ID="gvFees" runat="server" CssClass="grid" AutoGenerateColumns="false" EmptyDataText="No late fees.">
            <Columns>
                <asp:BoundField HeaderText="Equipment" DataField="Descr" />
                <asp:BoundField HeaderText="Qty" DataField="ReturnedQty" />
                <asp:BoundField HeaderText="Late Fee" DataField="LateFee" DataFormatString="{0:c}" />
            </Columns>
        </asp:GridView>
        <p>
            <a href="DamageCharge.aspx">Add damage</a> |
            <a href="RentalView.aspx">Back to rental</a> |
            <asp:HyperLink ID="lnkInvoice" runat="server" Text="Invoice now" />
        </p>
    </asp:Panel>
</asp:Content>
