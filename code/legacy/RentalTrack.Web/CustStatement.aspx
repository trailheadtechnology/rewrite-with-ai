<%@ Page Title="Statement" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="CustStatement.aspx.vb" Inherits="RentalTrack.CustStatement" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Statement - <asp:Label ID="lblCust" runat="server" /></h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    From <asp:TextBox ID="txtFrom" runat="server" TextMode="Date" /> to <asp:TextBox ID="txtTo" runat="server" TextMode="Date" /> <asp:Button ID="btnRun" runat="server" Text="Run" />
    <br /><br />
    <asp:Literal ID="litStmt" runat="server" />
</asp:Content>
