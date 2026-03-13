<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Prueba.aspx.cs" Inherits="WebServicesIDEA.Prueba" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
<meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
    <title></title>
</head>
<body>
    <form id="form1" runat="server">
        <div>

            ID Lote: <asp:TextBox ID="txtIdLote" runat="server">BT00016282</asp:TextBox><br />
           
            <asp:Button ID="btnDescargar" runat="server" Text="Descargar Comprobante"
                OnClick="btnDescargar_Click" />

        </div>
        <div>&nbsp;</div>
        <div>&nbsp;</div>
        <div>
            <asp:Button runat="server" Text="Enviar correo" ID="btnEnviarCorreo" OnClick="Unnamed1_Click"></asp:Button>&nbsp;
            <asp:Label ID="label" runat="server" Text="Label"></asp:Label>
        </div>
       
    </form>
</body>
</html>
