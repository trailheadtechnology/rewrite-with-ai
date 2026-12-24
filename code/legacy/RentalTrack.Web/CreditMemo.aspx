<%@ Page Title="Credit Memo" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="CreditMemo.aspx.vb" Inherits="RentalTrack.CreditMemo" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Credit Memo for <asp:Label ID="lblInv" runat="server" /></h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <table class="frm">
        <tr><td class="lbl">Balance</td><td><asp:Label ID="lblBal" runat="server" /></td></tr>
        <tr><td class="lbl">Credit amount</td><td><asp:TextBox ID="txtAmt" runat="server" /></td></tr>
        <tr><td class="lbl">Reason</td><td><asp:TextBox ID="txtReason" runat="server" Width="300" MaxLength="200" /></td></tr>
    </table>
    <asp:Button ID="btnSave" runat="server" Text="Issue Credit" /> <a href="InvoiceView.aspx">Back</a>
</asp:Content>
