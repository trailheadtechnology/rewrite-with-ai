<%@ Page Title="Shop" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Maintenance.aspx.vb" Inherits="RentalTrack.Maintenance" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Shop</h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <asp:RadioButtonList ID="rblStatus" runat="server" RepeatDirection="Horizontal" AutoPostBack="true">
        <asp:ListItem Text="Open" Value="O" Selected="True" /><asp:ListItem Text="Closed" Value="C" />
    </asp:RadioButtonList>
    <asp:GridView ID="gvMaint" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="MaintID" EmptyDataText="None.">
        <Columns>
            <asp:BoundField HeaderText="Opened" DataField="OpenDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Equipment" DataField="EquipDescr" />
            <asp:BoundField HeaderText="Branch" DataField="BranchName" />
            <asp:BoundField HeaderText="Qty" DataField="Qty" />
            <asp:BoundField HeaderText="Work" DataField="Descr" />
            <asp:BoundField HeaderText="Cost" DataField="Cost" DataFormatString="{0:c}" />
            <asp:ButtonField Text="Close" CommandName="CloseIt" />
        </Columns>
    </asp:GridView>
    <asp:Panel ID="pnlClose" runat="server" Visible="false">
        <h2>Close order: <asp:Label ID="lblClosing" runat="server" /></h2>
        Cost <asp:TextBox ID="txtCost" runat="server" /> <asp:Button ID="btnClose" runat="server" Text="Close Order" />
    </asp:Panel>
    <h2>Send to shop</h2>
    <asp:DropDownList ID="ddlEquip" runat="server" DataSourceID="dsEquip" DataTextField="Descr" DataValueField="EquipmentID" />
    <asp:SqlDataSource ID="dsEquip" runat="server" ConnectionString="<%$ ConnectionStrings:RentalTrack %>" SelectCommand="SELECT EquipmentID, Descr FROM Equipment WHERE IsActive = 1 ORDER BY Descr" />
    <asp:DropDownList ID="ddlBranch" runat="server" />
    Qty <asp:TextBox ID="txtQty" runat="server" Width="40" Text="1" /> Work <asp:TextBox ID="txtWork" runat="server" Width="250" MaxLength="200" />
    <asp:Button ID="btnOpen" runat="server" Text="Open Order" />
</asp:Content>
