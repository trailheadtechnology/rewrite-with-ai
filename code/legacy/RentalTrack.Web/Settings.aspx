<%@ Page Title="Settings" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Settings.aspx.vb" Inherits="RentalTrack.Settings" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Settings</h1>
    <asp:Label ID="lblMsg" runat="server" CssClass="ok" EnableViewState="false" />
    <asp:GridView ID="gvSet" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="SettingKey">
        <Columns>
            <asp:BoundField HeaderText="Setting" DataField="SettingKey" ReadOnly="true" />
            <asp:BoundField HeaderText="Value" DataField="SettingValue" />
            <asp:CommandField ShowEditButton="true" />
        </Columns>
    </asp:GridView>
</asp:Content>
