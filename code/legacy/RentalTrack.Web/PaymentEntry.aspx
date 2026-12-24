<%@ Page Title="Payments" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="PaymentEntry.aspx.vb" Inherits="RentalTrack.PaymentEntry" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Enter Payment</h1>
    <asp:Label ID="lblOk" runat="server" CssClass="ok" EnableViewState="false" />
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    Customer <asp:DropDownList ID="ddlCust" runat="server" AutoPostBack="true" />
    <h2>Open invoices</h2>
    <asp:GridView ID="gvOpen" runat="server" CssClass="grid" AutoGenerateColumns="false" DataKeyNames="InvoiceID" EmptyDataText="No open invoices.">
        <Columns>
            <asp:HyperLinkField HeaderText="Invoice" DataTextField="InvoiceNo" DataNavigateUrlFields="InvoiceID" DataNavigateUrlFormatString="InvoiceView.aspx?id={0}" />
            <asp:BoundField HeaderText="Due" DataField="DueDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:BoundField HeaderText="Total" DataField="TotalAmt" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Balance" DataField="Balance" DataFormatString="{0:c}" />
            <asp:TemplateField HeaderText="Pay"><ItemTemplate><asp:TextBox ID="txtAmt" runat="server" Width="80" /></ItemTemplate></asp:TemplateField>
        </Columns>
    </asp:GridView>
    <p>
        Method <asp:DropDownList ID="ddlMethod" runat="server"><asp:ListItem>Check</asp:ListItem><asp:ListItem>Card</asp:ListItem><asp:ListItem>Cash</asp:ListItem><asp:ListItem>ACH</asp:ListItem></asp:DropDownList>
        Ref <asp:TextBox ID="txtRef" runat="server" MaxLength="30" />
        <asp:Button ID="btnPost" runat="server" Text="Post Payment" />
    </p>
    <h2>Recent payments</h2>
    <asp:GridView ID="gvRecent" runat="server" CssClass="grid" AutoGenerateColumns="false" EmptyDataText="None.">
        <Columns>
            <asp:BoundField HeaderText="Date" DataField="PayDate" DataFormatString="{0:MM/dd/yyyy}" />
            <asp:HyperLinkField HeaderText="Invoice" DataTextField="InvoiceNo" DataNavigateUrlFields="InvoiceID" DataNavigateUrlFormatString="InvoiceView.aspx?id={0}" />
            <asp:BoundField HeaderText="Amount" DataField="Amt" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Method" DataField="PayMethod" />
            <asp:BoundField HeaderText="Ref" DataField="RefNo" />
        </Columns>
    </asp:GridView>
</asp:Content>
