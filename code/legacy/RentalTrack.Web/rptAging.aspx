<%@ Page Title="A/R Aging" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="rptAging.aspx.vb" Inherits="RentalTrack.rptAging" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>A/R Aging</h1>
    <asp:Label ID="lblErr" runat="server" CssClass="err" EnableViewState="false" />
    As of <asp:TextBox ID="txtAsOf" runat="server" TextMode="Date" /> <asp:Button ID="btnRun" runat="server" Text="Run" />
    <br /><br />
    <asp:Panel ID="pnlDetail" runat="server" Visible="false">
        <h2><asp:Label ID="lblDetail" runat="server" /></h2>
        <asp:GridView ID="gvDetail" runat="server" CssClass="grid" AutoGenerateColumns="false">
            <Columns>
                <asp:HyperLinkField HeaderText="Invoice" DataTextField="InvoiceNo" DataNavigateUrlFields="InvoiceID" DataNavigateUrlFormatString="InvoiceView.aspx?id={0}" />
                <asp:BoundField HeaderText="Date" DataField="InvoiceDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="Due" DataField="DueDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="Days Past Due" DataField="DaysPast" />
                <asp:BoundField HeaderText="Balance" DataField="Balance" DataFormatString="{0:c}" />
            </Columns>
        </asp:GridView>
    </asp:Panel>
    <br />
    <asp:GridView ID="gvAging" runat="server" CssClass="grid" AutoGenerateColumns="false" ShowFooter="true" DataKeyNames="CustomerID">
        <Columns>
            <asp:ButtonField HeaderText="Customer" DataTextField="CustName" CommandName="Detail" />
            <asp:BoundField HeaderText="Current" DataField="CurrentAmt" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="1-30" DataField="D30" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="31-60" DataField="D60" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Over 60" DataField="D90" DataFormatString="{0:c}" />
            <asp:BoundField HeaderText="Total" DataField="TotalDue" DataFormatString="{0:c}" />
        </Columns>
    </asp:GridView>
</asp:Content>
