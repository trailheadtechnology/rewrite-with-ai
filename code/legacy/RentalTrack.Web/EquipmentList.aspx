<%@ Page Title="Equipment" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="EquipmentList.aspx.vb" Inherits="RentalTrack.EquipmentList" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Equipment</h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <asp:DropDownList ID="ddlCat" runat="server" />
    <asp:TextBox ID="txtFind" runat="server" />
    <asp:CheckBox ID="chkInactive" runat="server" Text="Show inactive" />
    <asp:Button ID="btnFind" runat="server" Text="Search" />
    &nbsp; <asp:PlaceHolder ID="phMgr" runat="server"><a href="EquipmentEdit.aspx?id=0">Add equipment</a> | <a href="Categories.aspx">Categories and rates</a> | <a href="InventoryAdjust.aspx">Adjust inventory</a></asp:PlaceHolder>
    <br /><br />
    <asp:GridView ID="gvEquip" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="EquipmentID" EmptyDataText="No equipment found.">
        <Columns>
            <asp:HyperLinkField HeaderText="Code" DataTextField="EquipCode" DataNavigateUrlFields="EquipmentID" DataNavigateUrlFormatString="EquipmentEdit.aspx?id={0}" />
            <asp:BoundField HeaderText="Description" DataField="Descr" />
            <asp:BoundField HeaderText="Category" DataField="CatName" />
            <asp:BoundField HeaderText="Daily" DataField="DailyRate" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Weekly" DataField="WeeklyRate" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Owned" DataField="Owned" />
            <asp:BoundField HeaderText="On Hand" DataField="OnHand" />
            <asp:ButtonField Text="Deactivate" CommandName="Deact" />
        </Columns>
    </asp:GridView>
</asp:Content>
