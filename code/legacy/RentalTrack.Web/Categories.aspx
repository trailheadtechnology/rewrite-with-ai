<%@ Page Title="Categories" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Categories.aspx.vb" Inherits="RentalTrack.Categories" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Categories and Rates</h1>
    <asp:Label ID="lblMsg" runat="server" CssClass="err" EnableViewState="false" />
    <asp:GridView ID="gvCats" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="CategoryID">
        <Columns>
            <asp:BoundField HeaderText="Category" DataField="CatName" />
            <asp:BoundField HeaderText="Daily" DataField="DefDailyRate" DataFormatString="{0:0.00}" ApplyFormatInEditMode="true" />
            <asp:BoundField HeaderText="Weekly" DataField="DefWeeklyRate" DataFormatString="{0:0.00}" ApplyFormatInEditMode="true" />
            <asp:TemplateField HeaderText="Late Fee %">
                <ItemTemplate><%# CDec(Eval("LateFeePct") * 100).ToString("0.##") %></ItemTemplate>
                <EditItemTemplate><asp:TextBox ID="txtPct" runat="server" Width="50" Text='<%# CDec(Eval("LateFeePct") * 100).ToString("0.##") %>' /></EditItemTemplate>
            </asp:TemplateField>
            <asp:CommandField ShowEditButton="true" ShowDeleteButton="true" />
            <asp:ButtonField Text="Apply rates to equipment" CommandName="ApplyRates" />
        </Columns>
    </asp:GridView>
    <h2>Add category</h2>
    Name <asp:TextBox ID="txtName" runat="server" MaxLength="50" /> Daily <asp:TextBox ID="txtD" runat="server" Width="70" /> Weekly <asp:TextBox ID="txtW" runat="server" Width="70" /> Late fee % <asp:TextBox ID="txtL" runat="server" Width="50" Text="5" />
    <asp:Button ID="btnAdd" runat="server" Text="Add" />
</asp:Content>
