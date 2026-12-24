<%@ Page Title="Rental" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="RentalView.aspx.vb" Inherits="RentalTrack.RentalView" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Rental <asp:Label ID="lblNo" runat="server" /></h1>
    <asp:Label ID="lblOk" runat="server" CssClass="ok" EnableViewState="false" />
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <table class="frm">
        <tr><td class="lbl">Customer</td><td><asp:HyperLink ID="lnkCust" runat="server" /></td><td class="lbl">Status</td><td><asp:Label ID="lblStatus" runat="server" /></td></tr>
        <tr><td class="lbl">Branch</td><td><asp:Label ID="lblBranch" runat="server" /></td><td class="lbl">Written by</td><td><asp:Label ID="lblEmp" runat="server" /></td></tr>
        <tr><td class="lbl">Start</td><td><asp:Label ID="lblStart" runat="server" /></td><td class="lbl">Due</td><td><asp:Label ID="lblDue" runat="server" /></td></tr>
        <tr><td class="lbl">Returned</td><td><asp:Label ID="lblReturned" runat="server" /></td><td class="lbl">Invoice</td><td><asp:HyperLink ID="lnkInv" runat="server" /></td></tr>
        <tr><td class="lbl">Rental amount</td><td><asp:Label ID="lblAmt" runat="server" /></td><td class="lbl">Late fee</td><td><asp:Label ID="lblLate" runat="server" /></td></tr>
        <tr><td class="lbl">Damage</td><td><asp:Label ID="lblDamage" runat="server" /></td><td class="lbl">PO</td><td><asp:TextBox ID="txtPO" runat="server" MaxLength="30" /> <asp:Button ID="btnPO" runat="server" Text="Save PO" /></td></tr>
        <tr><td class="lbl">Notes</td><td colspan="3"><asp:TextBox ID="txtNotes" runat="server" TextMode="MultiLine" Rows="2" Columns="60" /> <asp:Button ID="btnNotes" runat="server" Text="Save Notes" /></td></tr>
    </table>
    <asp:Button ID="btnReturn" runat="server" Text="Return" />
    <asp:Button ID="btnExtend" runat="server" Text="Extend" />
    <asp:Button ID="btnDamage" runat="server" Text="Damage" />
    <asp:Button ID="btnInvoice" runat="server" Text="Invoice" />
    <asp:Button ID="btnWaive" runat="server" Text="Waive Late Fee" />
    <asp:Button ID="btnCancel" runat="server" Text="Cancel Rental" OnClientClick="return confirm('Cancel this rental?');" />
    <h2>Equipment</h2>
    <asp:GridView ID="gvItems" runat="server" CssClass="grid" AutoGenerateColumns="false">
        <Columns>
            <asp:BoundField HeaderText="Code" DataField="EquipCode" />
            <asp:BoundField HeaderText="Equipment" DataField="Descr" />
            <asp:BoundField HeaderText="Qty" DataField="Qty" />
            <asp:BoundField HeaderText="Returned" DataField="ReturnedQty" />
            <asp:BoundField HeaderText="Daily" DataField="DailyRate" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Weekly" DataField="WeeklyRate" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Amount" DataField="LineAmt" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Late Fee" DataField="LateFee" DataFormatString="{0:c}" />
        </Columns>
    </asp:GridView>
    <asp:Panel ID="pnlExt" runat="server">
        <h2>Extensions</h2>
        <asp:GridView ID="gvExt" runat="server" CssClass="grid" AutoGenerateColumns="false">
            <Columns>
                <asp:BoundField HeaderText="Date" DataField="ExtDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="From" DataField="OldDueDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="To" DataField="NewDueDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="By" DataField="EmpCode" />
                <asp:BoundField HeaderText="Reason" DataField="Reason" />
            </Columns>
        </asp:GridView>
    </asp:Panel>
    <asp:Panel ID="pnlDmg" runat="server">
        <h2>Damage</h2>
        <asp:GridView ID="gvDmg" runat="server" CssClass="grid" AutoGenerateColumns="false">
            <Columns>
                <asp:BoundField HeaderText="Equipment" DataField="Descr" />
                <asp:BoundField HeaderText="Damage" DataField="DamageDesc" />
                <asp:BoundField HeaderText="Charge" DataField="ChargeAmt" DataFormatString="{0:c}" />
                <asp:BoundField HeaderText="Notes" DataField="Notes" />
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>
