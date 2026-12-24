<%@ Page Title="New Rental" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="RentalNew.aspx.vb" Inherits="RentalTrack.RentalNew" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>New Rental - Customer and Dates</h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <table class="frm">
        <tr><td class="lbl">Customer</td><td><asp:DropDownList ID="ddlCustomer" runat="server" AutoPostBack="true" /> <asp:Label ID="lblCredit" runat="server" /></td></tr>
        <tr><td class="lbl">Branch</td><td><asp:DropDownList ID="ddlBranch" runat="server" /></td></tr>
        <tr><td class="lbl">Start date</td><td><asp:TextBox ID="txtStart" runat="server" TextMode="Date" /></td></tr>
        <tr><td class="lbl">Due date</td><td><asp:TextBox ID="txtDue" runat="server" TextMode="Date" /></td></tr>
        <tr><td class="lbl">PO number</td><td><asp:TextBox ID="txtPO" runat="server" MaxLength="30" /></td></tr>
        <tr><td class="lbl">Notes</td><td><asp:TextBox ID="txtNotes" runat="server" TextMode="MultiLine" Rows="3" Columns="50" /></td></tr>
    </table>
    <asp:Button ID="btnNext" runat="server" Text="Next &gt;" />
</asp:Content>
