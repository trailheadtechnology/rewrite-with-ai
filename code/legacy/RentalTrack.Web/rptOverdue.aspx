<%@ Page Title="Overdue Rentals" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="rptOverdue.aspx.vb" Inherits="RentalTrack.rptOverdue" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Overdue Rentals</h1>
    Branch <asp:DropDownList ID="ddlBranch" runat="server" AutoPostBack="true" />
    <br /><br />
    <asp:GridView ID="gvRpt" runat="server" CssClass="grid" AutoGenerateColumns="false" ShowFooter="true" EmptyDataText="Nothing overdue.">
        <Columns>
            <asp:HyperLinkField HeaderText="Rental" DataTextField="RentalNo" DataNavigateUrlFields="RentalID" DataNavigateUrlFormatString="RentalView.aspx?id={0}" />
            <asp:BoundField HeaderText="Customer" DataField="CustName" />
            <asp:BoundField HeaderText="Phone" DataField="Phone" />
            <asp:BoundField HeaderText="Equipment" DataField="Descr" />
            <asp:BoundField HeaderText="Qty" DataField="QtyOut" />
            <asp:BoundField HeaderText="Due" DataField="DueDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Days Late" DataField="DaysLate" />
            <asp:BoundField HeaderText="Est. Late Fee" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" FooterStyle-CssClass="num" />
        </Columns>
    </asp:GridView>
</asp:Content>
