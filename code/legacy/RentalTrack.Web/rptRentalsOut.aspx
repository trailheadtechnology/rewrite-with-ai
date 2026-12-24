<%@ Page Title="Rentals Out" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="rptRentalsOut.aspx.vb" Inherits="RentalTrack.rptRentalsOut" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Rentals Out</h1>
    Branch <asp:DropDownList ID="ddlBranch" runat="server" AutoPostBack="true" />
    <asp:Label ID="lblCount" runat="server" />
    <br /><br />
    <asp:GridView ID="gvRpt" runat="server" CssClass="grid" AutoGenerateColumns="false" ShowFooter="true">
        <Columns>
            <asp:HyperLinkField HeaderText="Rental" DataTextField="RentalNo" DataNavigateUrlFields="RentalID" DataNavigateUrlFormatString="RentalView.aspx?id={0}" />
            <asp:BoundField HeaderText="Customer" DataField="CustName" />
            <asp:BoundField HeaderText="Equipment" DataField="Descr" />
            <asp:BoundField HeaderText="Qty Out" DataField="QtyOut" />
            <asp:BoundField HeaderText="Start" DataField="StartDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Due" DataField="DueDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Amount" DataField="LineAmt" DataFormatString="{0:c}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" FooterStyle-CssClass="num" />
        </Columns>
    </asp:GridView>
</asp:Content>
