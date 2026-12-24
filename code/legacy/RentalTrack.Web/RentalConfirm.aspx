<%@ Page Title="New Rental" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="RentalConfirm.aspx.vb" Inherits="RentalTrack.RentalConfirm" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>New Rental - Confirm</h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <asp:Literal ID="litSummary" runat="server" />
    <br />
    <asp:Button ID="btnBack" runat="server" Text="&lt; Back" />
    <asp:Button ID="btnSave" runat="server" Text="Create Rental" />
</asp:Content>
