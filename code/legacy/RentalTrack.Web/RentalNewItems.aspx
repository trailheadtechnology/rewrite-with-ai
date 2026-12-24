<%@ Page Title="New Rental" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="RentalNewItems.aspx.vb" Inherits="RentalTrack.RentalNewItems" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>New Rental - Equipment</h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <asp:Label ID="lblHead" runat="server" />
    <h2>Add equipment</h2>
    <asp:DropDownList ID="ddlCat" runat="server" AutoPostBack="true" />
    <asp:DropDownList ID="ddlEquip" runat="server" />
    Qty <asp:TextBox ID="txtQty" runat="server" Text="1" Width="40" />
    <asp:Button ID="btnAdd" runat="server" Text="Add" />
    <h2>On this rental</h2>
    <asp:GridView ID="gvItems" runat="server" CssClass="grid" AutoGenerateColumns="false" ShowFooter="true" EmptyDataText="No equipment added yet.">
        <Columns>
            <asp:BoundField HeaderText="Equipment" DataField="Descr" />
            <asp:BoundField HeaderText="Qty" DataField="Qty" />
            <asp:BoundField HeaderText="Daily" DataField="DailyRate" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Weekly" DataField="WeeklyRate" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Amount" DataField="Amt" DataFormatString="{0:c}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" FooterStyle-CssClass="num" />
            <asp:ButtonField Text="Remove" CommandName="RemoveItem" />
        </Columns>
    </asp:GridView>
    <br />
    <asp:Button ID="btnBack" runat="server" Text="&lt; Back" />
    <asp:Button ID="btnNext" runat="server" Text="Next &gt;" />
</asp:Content>
