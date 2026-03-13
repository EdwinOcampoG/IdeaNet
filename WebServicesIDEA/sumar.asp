<%
num1 = request("num1")
num2 = request("num2")
response.write "num1="&num1 & " - " & num2 &"<br>"
url = "http://localhost/clientes.asmx/Sumar?num1=" & num1 & "&" & "num2=" & num2 


response.write url
Dim objRequest, objXMLDoc, objXmlNode

Set objRequest = Server.createobject("MSXML2.XMLHTTP")
With objRequest
	.open "GET", url, False
	'.setRequestHeader "Content-Type", "application/x-www-form-urlencoded"
	'.setRequestHeader "Content-Type", "text/xml"
	.setRequestHeader "SOAPAction", "http://microsoft.com/webservices/Sumar"
	.send
	'901465133
End With
Set objXMLDoc = Server.createobject("MSXML2.DOMDocument")
objXmlDoc.async = false
objXmlDoc.loadXML(objRequest.responseXML.xml)

Set lstElements = objXMLDoc.getElementsByTagName("*")
response.write("<table border ='1' cellspacing='0'>")
response.write("<tr>")

for j = 0 to (lstElements(0).childnodes.length) -1
	response.Write("<td>"&lstElements(0).childnodes(j).nodename& "</td>")
next
response.write("</tr>")
for each tmpElement in lstElements
	response.write("<tr>")
    for i= 0 to tmpElement.childnodes.length-1
		response.Write("<td>"&tmpElement.childnodes(i).text & "</td>")
		'response.Write(tmpElement.nodename)
	next
	response.write("</tr>")
next
response.write("<table>")

%>