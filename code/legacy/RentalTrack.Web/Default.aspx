<%@ Page Title="Home" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Default.aspx.vb" Inherits="RentalTrack._Default" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Home</h1>
    <asp:Label ID="lblMsg" runat="server" CssClass="err" EnableViewState="false" />
    <asp:Literal ID="litBoxes" runat="server" />
    <div>
        Find rental or customer:
        <asp:TextBox ID="txtFind" runat="server" />
        <asp:Button ID="btnFind" runat="server" Text="Go" />
        &nbsp; Branch:
        <asp:DropDownList ID="ddlBranch" runat="server" AutoPostBack="true" />
    </div>
    <asp:GridView ID="gvFind" runat="server" CssClass="grid" AutoGenerateColumns="false" Visible="false" EmptyDataText="No rentals found. To look up a customer, use &lt;a href=&quot;CustomerSearch.aspx&quot;&gt;Customers&lt;/a&gt;.">
        <Columns>
            <asp:HyperLinkField HeaderText="Rental" DataTextField="RentalNo" DataNavigateUrlFields="RentalID" DataNavigateUrlFormatString="RentalView.aspx?id={0}" />
            <asp:BoundField HeaderText="Customer" DataField="CustName" />
            <asp:BoundField HeaderText="Due" DataField="DueDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Status" DataField="StatusCd" />
        </Columns>
    </asp:GridView>
    <h2>Due by tomorrow</h2>
    <asp:GridView ID="gvDue" runat="server" CssClass="grid" AutoGenerateColumns="false" EmptyDataText="Nothing due.">
        <Columns>
            <asp:HyperLinkField HeaderText="Rental" DataTextField="RentalNo" DataNavigateUrlFields="RentalID" DataNavigateUrlFormatString="RentalView.aspx?id={0}" />
            <asp:BoundField HeaderText="Customer" DataField="CustName" />
            <asp:BoundField HeaderText="Phone" DataField="Phone" />
            <asp:BoundField HeaderText="Due" DataField="DueDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Days Late" DataField="DaysLate" />
        </Columns>
    </asp:GridView>
    <h2>Recent activity</h2>
    <asp:Repeater ID="rptActivity" runat="server">
        <ItemTemplate><div><%# FmtDate(Eval("ActDate")) %> - <%# Eval("Msg") %></div></ItemTemplate>
    </asp:Repeater>
</asp:Content>
