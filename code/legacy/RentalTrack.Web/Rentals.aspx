<%@ Page Title="Rentals" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="Rentals.aspx.vb" Inherits="RentalTrack.Rentals" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Rentals</h1>
    <div class="tabs">
        <asp:LinkButton ID="lnkTabRentals" runat="server" Text="Rentals" CommandArgument="R" />
        <asp:LinkButton ID="lnkTabCust" runat="server" Text="Customers" CommandArgument="C" />
        <asp:LinkButton ID="lnkTabInv" runat="server" Text="Invoices" CommandArgument="I" />
    </div>
    <div>
        Search: <asp:TextBox ID="txtSearch" runat="server" />
        <asp:DropDownList ID="ddlStatus" runat="server" DataSourceID="dsStatus" DataTextField="StatusDesc" DataValueField="StatusCd" AppendDataBoundItems="true" AutoPostBack="true">
            <asp:ListItem Text="All" Value="" />
        </asp:DropDownList>
        <asp:SqlDataSource ID="dsStatus" runat="server" ConnectionString="<%$ ConnectionStrings:RentalTrack %>" SelectCommand="SELECT StatusCd, StatusDesc FROM RentalStatus ORDER BY StatusDesc" />
        <asp:Button ID="btnSearch" runat="server" Text="Search" />
    </div>
    <br />
    <asp:Panel ID="pnlRentals" runat="server">
        <asp:GridView ID="gvRentals" runat="server" CssClass="grid" AutoGenerateColumns="false" AllowPaging="true" PageSize="20" DataKeyNames="RentalID" EmptyDataText="No rentals found.">
            <Columns>
                <asp:TemplateField HeaderText="Rental">
                    <ItemTemplate><asp:LinkButton ID="lnkRental" runat="server" CommandName="OpenRental" CommandArgument='<%# Eval("RentalID") %>' Text='<%# Eval("RentalNo") %>' /></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField HeaderText="Customer" DataField="CustName" />
                <asp:TemplateField HeaderText="Equipment">
                    <ItemTemplate><%# Eval("EquipDescr") %><%# IIf(Eval("ItemCount") > 1, " (+" & (Eval("ItemCount") - 1) & ")", "") %></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField HeaderText="Due" DataField="DueDate" DataFormatString="{0:MMM d}" />
            </Columns>
        </asp:GridView>
    </asp:Panel>
    <asp:Panel ID="pnlCust" runat="server" Visible="false">
        <asp:GridView ID="gvCust" runat="server" CssClass="grid" AutoGenerateColumns="false" AllowPaging="true" PageSize="20" EmptyDataText="No customers found.">
            <Columns>
                <asp:HyperLinkField HeaderText="Customer" DataTextField="CustName" DataNavigateUrlFields="CustomerID" DataNavigateUrlFormatString="CustomerEdit.aspx?id={0}" />
                <asp:BoundField HeaderText="Number" DataField="CustNo" />
                <asp:BoundField HeaderText="City" DataField="City" />
                <asp:BoundField HeaderText="Phone" DataField="Phone" />
                <asp:BoundField HeaderText="Status" DataField="StatusCd" />
            </Columns>
        </asp:GridView>
    </asp:Panel>
    <asp:Panel ID="pnlInv" runat="server" Visible="false">
        <asp:GridView ID="gvInv" runat="server" CssClass="grid" AutoGenerateColumns="false" AllowPaging="true" PageSize="20" EmptyDataText="No invoices found.">
            <Columns>
                <asp:HyperLinkField HeaderText="Invoice" DataTextField="InvoiceNo" DataNavigateUrlFields="InvoiceID" DataNavigateUrlFormatString="InvoiceView.aspx?id={0}" />
                <asp:BoundField HeaderText="Customer" DataField="CustName" />
                <asp:BoundField HeaderText="Rental" DataField="RentalNo" />
                <asp:BoundField HeaderText="Date" DataField="InvoiceDate" DataFormatString="{0:MM/dd/yyyy}" />
                <asp:BoundField HeaderText="Total" DataField="TotalAmt" DataFormatString="{0:c}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                <asp:BoundField HeaderText="Balance" DataField="Balance" DataFormatString="{0:c}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                <asp:BoundField HeaderText="Status" DataField="StatusCd" />
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>
