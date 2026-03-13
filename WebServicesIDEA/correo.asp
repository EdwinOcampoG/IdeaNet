

<%
set loCfg = CREATEOBJECT("CDO.Configuration")
set logMsg = CREATEOBJECT("CDO.Message")


WITH loCfg.Fields
	.Item("http://schemas.microsoft.com/cdo/configuration/smtpserver") = "outlook.office365.com"
	.Item("http://schemas.microsoft.com/cdo/configuration/smtpserverport") = 995
	.Item("http://schemas.microsoft.com/cdo/configuration/sendusing") = 2
	.Item("http://schemas.microsoft.com/cdo/configuration/smtpauthenticate") = 1
	'' o en = 1
	.Item("http://schemas.microsoft.com/cdo/configuration/smtpusessl") = 1
	.Item("http://schemas.microsoft.com/cdo/configuration/smtpconnectiontimeout") = 30
	.Item("http://schemas.microsoft.com/cdo/configuration/sendusername") = "hectorvs@idea.gov.co"
	.Item("http://schemas.microsoft.com/cdo/configuration/sendpassword") = "Cocacola30,ñ"

	.Update
END WITH




logMsg.Configuration = loCfg
logMsg.From = "hectorvs@idea.gov.co"
logMsg.To = "hectorvs@idea.gov.co"
logMsg.Subject = "BOLETA"
logMsg.TextBody = "BOLETA PRUEBA"
on error resume next
logMsg.Send()
Response.write err.Description

%>
<!--

outlook.office365.com:995
	.Item("http://schemas.microsoft.com/cdo/configuration/smtpserver") = "smtp.outlook.com"
	.Item("http://schemas.microsoft.com/cdo/configuration/smtpserverport") = 587

myMail.Configuration.Fields.Item ("http://schemas.microsoft.com/cdo/configuration/sendusing")=2
myMail.Configuration.Fields.Item ("http://schemas.microsoft.com/cdo/configuration/smtpserver")="smtp.office365.com"
myMail.Configuration.Fields.Item ("http://schemas.microsoft.com/cdo/configuration/smtpserverport")=587
myMail.Configuration.Fields.Item ("http://schemas.microsoft.com/cdo/configuration/smtpauthenticate") = 1
myMail.Configuration.Fields.Item ("http://schemas.microsoft.com/cdo/configuration/smtpusessl") = 1
myMail.Configuration.Fields.Item ("http://schemas.microsoft.com/cdo/configuration/smtpconnectiontimeout") = 20
myMail.Configuration.Fields.Item ("http://schemas.microsoft.com/cdo/configuration/sendusername") = "username"
myMail.Configuration.Fields.Item ("http://schemas.microsoft.com/cdo/configuration/sendpassword") = "password"

por powershell
 $msolcred = get-credential
Send-MailMessage -From "hectorvs@idea.gov.co" -To "hectorvs@idea.gov.co" -Subject "Test Email" -Body "Test SMTP Relay Service" -SmtpServer "smtp.outlook.com" -Credential $msolcred -UseSsl -Port 587
Send-MailMessage -From "hectorvs@idea.gov.co" -To "hectorvs@idea.gov.co" -Subject "Test Email" -Body "Test SMTP Relay Service" -SmtpServer "smtp.office365.com" -Credential $msolcred -UseSsl -Port 587
-->