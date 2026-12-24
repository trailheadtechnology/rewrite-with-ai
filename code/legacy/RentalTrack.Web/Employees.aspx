<%@ Page Title="Employees" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Employees.aspx.vb" Inherits="RentalTrack.Employees" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Employees</h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <asp:GridView ID="gvEmp" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="EmpID">
        <Columns>
            <asp:ButtonField HeaderText="Code" DataTextField="EmpCode" CommandName="EditEmp" />
            <asp:TemplateField HeaderText="Name"><ItemTemplate><%# Eval("LastName") & ", " & Eval("FirstName") %></ItemTemplate></asp:TemplateField>
            <asp:BoundField HeaderText="Branch" DataField="BranchName" />
            <asp:TemplateField HeaderText="Role"><ItemTemplate><%# IIf(Eval("RoleCd") = "A", "Admin", IIf(Eval("RoleCd") = "M", "Manager", "Counter")) %></ItemTemplate></asp:TemplateField>
            <asp:CheckBoxField HeaderText="Active" DataField="Active" />
        </Columns>
    </asp:GridView>
    <h2><asp:Label ID="lblMode" runat="server" Text="Add employee" /></h2>
    Code <asp:TextBox ID="txtCode" runat="server" Width="70" MaxLength="10" /> First <asp:TextBox ID="txtFirst" runat="server" MaxLength="40" /> Last <asp:TextBox ID="txtLast" runat="server" MaxLength="40" />
    <asp:DropDownList ID="ddlBranch" runat="server" />
    <asp:DropDownList ID="ddlRole" runat="server"><asp:ListItem Text="Counter" Value="C" /><asp:ListItem Text="Manager" Value="M" /><asp:ListItem Text="Admin" Value="A" /></asp:DropDownList>
    <asp:CheckBox ID="chkActive" runat="server" Text="Active" Checked="true" />
    <asp:Button ID="btnSave" runat="server" Text="Save" />
</asp:Content>
