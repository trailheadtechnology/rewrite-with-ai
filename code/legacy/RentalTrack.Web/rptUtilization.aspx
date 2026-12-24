<%@ Page Title="Utilization" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="false" CodeBehind="rptUtilization.aspx.vb" Inherits="RentalTrack.rptUtilization" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Utilization</h1>
    <p>As of <%= FmtDate(BizDate()) %></p>
    <asp:GridView ID="gvUtil" runat="server" CssClass="grid" AutoGenerateColumns="false" DataSourceID="dsUtil">
        <Columns>
            <asp:BoundField HeaderText="Category" DataField="CatName" />
            <asp:BoundField HeaderText="Equipment" DataField="Descr" />
            <asp:BoundField HeaderText="Owned" DataField="Owned" />
            <asp:BoundField HeaderText="On Hand" DataField="OnHand" />
            <asp:TemplateField HeaderText="Out or in Shop"><ItemTemplate><%# Eval("Owned") - Eval("OnHand") %></ItemTemplate></asp:TemplateField>
            <asp:TemplateField HeaderText="Utilization"><ItemTemplate><%# IIf(Eval("Owned") = 0, "", FormatPercent((Eval("Owned") - Eval("OnHand")) / IIf(Eval("Owned") = 0, 1, Eval("Owned")), 1)) %></ItemTemplate></asp:TemplateField>
            <asp:BoundField HeaderText="Rentals, 90 days" DataField="Cnt90" />
        </Columns>
    </asp:GridView>
    <asp:SqlDataSource ID="dsUtil" runat="server" ConnectionString="<%$ ConnectionStrings:RentalTrack %>"
        SelectCommand="SELECT c.CatName, e.Descr, SUM(s.QtyOwned) AS Owned, SUM(s.QtyOnHand) AS OnHand,
            (SELECT COUNT(*) FROM RentalItems i WITH (NOLOCK) INNER JOIN Rentals r WITH (NOLOCK) ON r.RentalID = i.RentalID
              WHERE i.EquipmentID = e.EquipmentID AND r.StatusCd &lt;&gt; 'C' AND r.StartDate &gt;= DATEADD(day, -90, dbo.fnBizDate())) AS Cnt90
            FROM Equipment e INNER JOIN EquipmentCategories c ON c.CategoryID = e.CategoryID
            INNER JOIN InventoryStock s WITH (NOLOCK) ON s.EquipmentID = e.EquipmentID
            WHERE e.IsActive = 1 GROUP BY c.CatName, e.Descr, e.EquipmentID ORDER BY c.CatName, e.Descr" />
</asp:Content>
