<%@ Page Language="VB" AutoEventWireup="false" CodeBehind="Login.aspx.vb" Inherits="RentalTrack.Login" %>
<!DOCTYPE html>
<html>
<head runat="server">
    <title>RentalTrack - Sign in</title>
    <link href="Styles/site.css" rel="stylesheet" type="text/css" />
</head>
<body>
    <form id="form1" runat="server">
        <div id="hdr"><div class="title">RentalTrack</div></div>
        <div id="main">
            <h1>Sign in</h1>
            <asp:Label ID="lblMsg" runat="server" CssClass="err" />
            Employee code:
            <asp:TextBox ID="txtCode" runat="server" MaxLength="10" />
            <asp:Button ID="btnLogin" runat="server" Text="Sign in" />
        </div>
    </form>
</body>
</html>
