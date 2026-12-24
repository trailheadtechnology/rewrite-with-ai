<%@ Page Title="Customer" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="CustomerEdit.aspx.vb" Inherits="RentalTrack.CustomerEdit" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1><asp:Label ID="lblTitle" runat="server" /></h1>
    <asp:Label ID="lblMsg" runat="server" CssClass="ok" EnableViewState="false" />
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    <table class="frm">
        <tr><td class="lbl">Name</td><td><asp:TextBox ID="txtName" runat="server" Width="250" MaxLength="80" /> <asp:RequiredFieldValidator ID="rfvName" runat="server" ControlToValidate="txtName" ErrorMessage="Required" ValidationGroup="cust" /></td></tr>
        <tr><td class="lbl">Address</td><td><asp:TextBox ID="txtAddr" runat="server" Width="250" MaxLength="100" /></td></tr>
        <tr><td class="lbl">City / State / Zip</td><td><asp:TextBox ID="txtCity" runat="server" MaxLength="50" /> <asp:TextBox ID="txtState" runat="server" Width="30" MaxLength="2" /> <asp:TextBox ID="txtZip" runat="server" Width="70" MaxLength="10" /></td></tr>
        <tr><td class="lbl">Phone</td><td><asp:TextBox ID="txtPhone" runat="server" MaxLength="20" /></td></tr>
        <tr><td class="lbl">Email</td><td><asp:TextBox ID="txtEmail" runat="server" Width="250" MaxLength="100" /></td></tr>
        <tr><td class="lbl">Credit limit</td><td><asp:TextBox ID="txtLimit" runat="server" Text="5000.00" /></td></tr>
        <tr><td class="lbl">Discount %</td><td><asp:TextBox ID="txtDisc" runat="server" Width="50" Text="0" /></td></tr>
        <tr><td class="lbl">Tax exempt</td><td><asp:CheckBox ID="chkExempt" runat="server" /></td></tr>
    </table>
    <asp:Button ID="btnSave" runat="server" Text="Save" ValidationGroup="cust" />
    <asp:Button ID="btnHold" runat="server" Text="Hold" />
    <asp:Panel ID="pnlMore" runat="server">
        <p>Balance <asp:Label ID="lblBal" runat="server" Font-Bold="true" /> <asp:Label ID="lblPast" runat="server" ForeColor="Red" /> <a href="CustStatement.aspx">Statement</a></p>
        <h2>Contacts</h2>
        <asp:GridView ID="gvContacts" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="ContactID" EmptyDataText="None.">
            <Columns>
                <asp:BoundField HeaderText="Name" DataField="ContactName" />
                <asp:BoundField HeaderText="Phone" DataField="Phone" />
                <asp:BoundField HeaderText="Email" DataField="Email" />
                <asp:CheckBoxField HeaderText="Primary" DataField="IsPrimary" />
                <asp:CommandField ShowDeleteButton="true" />
            </Columns>
        </asp:GridView>
        <asp:Panel runat="server" DefaultButton="btnAddContact">Name <asp:TextBox ID="txtCName" runat="server" MaxLength="80" /> Phone <asp:TextBox ID="txtCPhone" runat="server" MaxLength="20" /> Email <asp:TextBox ID="txtCEmail" runat="server" MaxLength="100" />
        <asp:CheckBox ID="chkCPrimary" runat="server" Text="Primary" /> <asp:Button ID="btnAddContact" runat="server" Text="Add Contact" /></asp:Panel>
        <h2>Notes</h2>
        <asp:Repeater ID="rptNotes" runat="server">
            <ItemTemplate><div><%# FmtDate(Eval("EnteredDate")) %> <%# Eval("EmpCode") %>: <%# Server.HtmlEncode(Eval("NoteText")) %></div></ItemTemplate>
        </asp:Repeater>
        <asp:Panel runat="server" DefaultButton="btnAddNote"><asp:TextBox ID="txtNote" runat="server" Width="400" MaxLength="1000" /> <asp:Button ID="btnAddNote" runat="server" Text="Add Note" /></asp:Panel>
        <h2>Recent rentals</h2>
        <asp:GridView ID="gvHist" runat="server" CssClass="grid" AutoGenerateColumns="false" EmptyDataText="None.">
            <Columns>
                <asp:HyperLinkField HeaderText="Rental" DataTextField="RentalNo" DataNavigateUrlFields="RentalID" DataNavigateUrlFormatString="RentalView.aspx?id={0}" />
                <asp:BoundField HeaderText="Start" DataField="StartDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="Due" DataField="DueDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="Status" DataField="StatusDesc" />
                <asp:TemplateField HeaderText="Total"><ItemTemplate><%# FmtMoney(Eval("RentalAmt") + Eval("LateFee") + Eval("DamageTotal")) %></ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>
