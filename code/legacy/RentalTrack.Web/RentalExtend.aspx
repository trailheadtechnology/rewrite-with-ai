<%@ Page Title="Extend Rental" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="RentalExtend.aspx.vb" Inherits="RentalTrack.RentalExtend" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Extend <asp:Label ID="lblNo" runat="server" /></h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <table class="frm">
        <tr><td class="lbl">Customer</td><td><asp:Label ID="lblCust" runat="server" /></td></tr>
        <tr><td class="lbl">Current due date</td><td><asp:Label ID="lblDue" runat="server" /></td></tr>
        <tr><td class="lbl">New due date</td><td><asp:TextBox ID="txtNewDue" runat="server" TextMode="Date" /></td></tr>
        <tr><td class="lbl">Reason</td><td><asp:TextBox ID="txtReason" runat="server" Width="300" MaxLength="200" /></td></tr>
    </table>
    <asp:Button ID="btnSave" runat="server" Text="Save" /> <a href="RentalView.aspx">Back</a>
</asp:Content>
