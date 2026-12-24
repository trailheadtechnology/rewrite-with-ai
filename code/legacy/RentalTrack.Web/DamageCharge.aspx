<%@ Page Title="Damage" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="DamageCharge.aspx.vb" Inherits="RentalTrack.DamageCharge" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Damage on <asp:Label ID="lblNo" runat="server" /></h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <table class="frm">
        <tr><td class="lbl">Equipment</td><td><asp:DropDownList ID="ddlItem" runat="server" /></td></tr>
        <tr><td class="lbl">Type</td><td><asp:DropDownList ID="ddlType" runat="server" AutoPostBack="true" /></td></tr>
        <tr><td class="lbl">Repair cost</td><td><asp:TextBox ID="txtCost" runat="server" /> <asp:Button ID="btnCalc" runat="server" Text="Calculate" /> <asp:Label ID="lblCharge" runat="server" /></td></tr>
        <tr><td class="lbl">Notes</td><td><asp:TextBox ID="txtNotes" runat="server" Width="350" MaxLength="300" /></td></tr>
    </table>
    <asp:Button ID="btnAdd" runat="server" Text="Add Charge" />
    <h2>Charges</h2>
    <asp:GridView ID="gvDamage" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="DamageID" EmptyDataText="None.">
        <Columns>
            <asp:BoundField HeaderText="Equipment" DataField="Descr" />
            <asp:BoundField HeaderText="Type" DataField="DamageDesc" />
            <asp:BoundField HeaderText="Repair Cost" DataField="RepairCost" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Charge" DataField="ChargeAmt" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Notes" DataField="Notes" />
            <asp:CommandField ShowDeleteButton="true" />
        </Columns>
    </asp:GridView>
    <p><a href="RentalView.aspx">Back to rental</a></p>
</asp:Content>
