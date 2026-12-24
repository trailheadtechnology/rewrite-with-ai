<%@ Page Title="Revenue" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="rptRevenue.aspx.vb" Inherits="RentalTrack.rptRevenue" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Revenue</h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    From <asp:TextBox ID="txtFrom" runat="server" TextMode="Date" /> to <asp:TextBox ID="txtTo" runat="server" TextMode="Date" />
    Branch <asp:DropDownList ID="ddlBranch" runat="server" />
    <asp:Button ID="btnRun" runat="server" Text="Run" />
    <br /><br />
    <asp:Literal ID="litReport" runat="server" />
</asp:Content>
