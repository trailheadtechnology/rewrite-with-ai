<%@ Page Title="Customers" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="CustomerSearch.aspx.vb" Inherits="RentalTrack.CustomerSearch" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Customers</h1>
    Name <asp:TextBox ID="txtName" runat="server" />
    City <asp:TextBox ID="txtCity" runat="server" />
    <asp:DropDownList ID="ddlStat" runat="server">
        <asp:ListItem Text="All" Value="" /><asp:ListItem Text="Active" Value="A" /><asp:ListItem Text="On hold" Value="H" />
    </asp:DropDownList>
    <asp:Button ID="btnGo" runat="server" Text="Search" />
    <asp:Button ID="btnNew" runat="server" Text="New Customer" />
    <br /><br />
    <asp:GridView ID="GridView1" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="CustomerID" EmptyDataText="No matches.">
        <Columns>
            <asp:BoundField HeaderText="Number" DataField="CustNo" />
            <asp:HyperLinkField HeaderText="Name" DataTextField="CustName" DataNavigateUrlFields="CustomerID" DataNavigateUrlFormatString="CustomerEdit.aspx?id={0}" />
            <asp:BoundField HeaderText="City" DataField="City" />
            <asp:BoundField HeaderText="State" DataField="State" />
            <asp:BoundField HeaderText="Phone" DataField="Phone" />
            <asp:BoundField HeaderText="Credit Limit" DataField="CreditLimit" DataFormatString="{0:c0}" />
            <asp:BoundField HeaderText="Status" DataField="StatusCd" />
            <asp:ButtonField Text="New rental" CommandName="Rent" />
        </Columns>
    </asp:GridView>
</asp:Content>
