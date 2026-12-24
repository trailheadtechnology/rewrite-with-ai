<%@ Page Title="Equipment" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="EquipmentEdit.aspx.vb" Inherits="RentalTrack.EquipmentEdit" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1><asp:Label ID="lblTitle" runat="server" Text="Add Equipment" /></h1>
    <asp:Label ID="lblMsg" runat="server" CssClass="ok" EnableViewState="false" />
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <table class="frm">
        <tr><td class="lbl">Code</td><td><asp:TextBox ID="txtCode" runat="server" MaxLength="15" /></td></tr>
        <tr><td class="lbl">Description</td><td><asp:TextBox ID="txtDescr" runat="server" Width="250" MaxLength="80" /></td></tr>
        <tr><td class="lbl">Category</td><td><asp:DropDownList ID="ddlCat" runat="server" AutoPostBack="true" /></td></tr>
        <tr><td class="lbl">Daily rate</td><td><asp:TextBox ID="txtDaily" runat="server" /></td></tr>
        <tr><td class="lbl">Weekly rate</td><td><asp:TextBox ID="txtWeekly" runat="server" /></td></tr>
        <tr><td class="lbl">Replacement value</td><td><asp:TextBox ID="txtRepl" runat="server" /></td></tr>
    </table>
    <asp:Button ID="btnSave" runat="server" Text="Save" />
    <asp:Panel ID="pnlInfo" runat="server" Visible="false">
        <h2>Stock</h2>
        <asp:GridView ID="gvStock" runat="server" CssClass="grid" AutoGenerateColumns="false">
            <Columns>
                <asp:BoundField HeaderText="Branch" DataField="BranchName" />
                <asp:BoundField HeaderText="Owned" DataField="QtyOwned" />
                <asp:BoundField HeaderText="On Hand" DataField="QtyOnHand" />
            </Columns>
        </asp:GridView>
        <h2>Shop history</h2>
        <asp:GridView ID="gvMaint" runat="server" CssClass="grid" AutoGenerateColumns="false" EmptyDataText="None.">
            <Columns>
                <asp:BoundField HeaderText="Opened" DataField="OpenDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="Closed" DataField="CloseDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="Work" DataField="Descr" />
                <asp:BoundField HeaderText="Cost" DataField="Cost" DataFormatString="{0:c}" />
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>
