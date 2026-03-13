<%
set objMessage = createobject("cdo.message")
set objConfig = createobject("cdo.configuration")
Set Flds = objConfig.Fields

Flds.Item("http://schemas.microsoft.com/cdo/configuration/sendusing") = 2
Flds.Item("http://schemas.microsoft.com/cdo/configuration/smtpserver") ="smtp.outlook.com:587"

'' Passing SMTP authentication
''Flds.Item ("http://schemas.microsoft.com/cdo/configuration/smtpauthenticate") = 1 'basic (clear-text) authentication
Flds.Item ("http://schemas.microsoft.com/cdo/configuration/sendusername") ="soporte@idea.gov.co"
Flds.Item ("http://schemas.microsoft.com/cdo/configuration/sendpassword") ="Antioquia++--**"

Flds.update
Set objMessage.Configuration = objConfig
objMessage.To = "hectorvs@idea.gov.co"
objMessage.From = "soporte@idea.gov.co"
objMessage.Subject = "ASUNTO"
objMessage.fields.update
objMessage.HTMLBody = "Mensaje de prueba"
objMessage.Send


''server: smtp.outlook.com
''puerto: 587
''de: soporte@idea.gov.co
''clave: Antioquia++--**
%>