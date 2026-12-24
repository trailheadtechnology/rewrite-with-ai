<%@ Page Title="Adjust Inventory" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="InventoryAdjust.aspx.vb" Inherits="RentalTrack.InventoryAdjust" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Adjust Inventory</h1>
    <asp:Label ID="lblOk" runat="server" CssClass="ok" EnableViewState="false" />
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    Equipment <asp:DropDownList ID="ddlEquip" runat="server" AutoPostBack="true" />
    <asp:GridView ID="gvStock" runat="server" CssClass="grid" AutoGenerateColumns="false">
        <Columns>
            <asp:BoundField HeaderText="Branch" DataField="BranchName" />
            <asp:BoundField HeaderText="Owned" DataField="QtyOwned" />
            <asp:BoundField HeaderText="On Hand" DataField="QtyOnHand" />
        </Columns>
    </asp:GridView>
    <h2>Adjust</h2>
    Branch <asp:DropDownList ID="ddlBranch" runat="server" /> Change (+/-) <asp:TextBox ID="txtChg" runat="server" Width="50" /> Reason <asp:TextBox ID="txtReason" runat="server" MaxLength="100" />
    <asp:Button ID="btnAdjust" runat="server" Text="Adjust" />
    <h2>Transfer</h2>
    <asp:Panel runat="server" DefaultButton="btnXfer">From <asp:DropDownList ID="ddlFrom" runat="server" /> to <asp:DropDownList ID="ddlTo" runat="server" /> Qty <asp:TextBox ID="txtXfer" runat="server" Width="50" />
    <asp:Button ID="btnXfer" runat="server" Text="Transfer" /></asp:Panel>
    <h2>Recent changes</h2>
    <asp:GridView ID="gvLog" runat="server" CssClass="grid" AutoGenerateColumns="false" EmptyDataText="None.">
        <Columns>
            <asp:BoundField HeaderText="Date" DataField="LogDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Branch" DataField="BranchName" />
            <asp:BoundField HeaderText="Change" DataField="QtyChange" />
            <asp:BoundField HeaderText="Reason" DataField="Reason" />
            <asp:BoundField HeaderText="Rental" DataField="RentalNo" />
        </Columns>
    </asp:GridView>
</asp:Content>
