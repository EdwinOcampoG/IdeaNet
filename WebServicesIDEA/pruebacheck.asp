<%
opcion = request.form("solo")
response.write("opcion esta en "&opcion)
if opcion = "on" then
	response.write "chuleado"
end if
%>
<form action="pruebacheck.asp" method="post">
opcion: <input type="checkbox" name="solo" <%if opcion = "on" then response.write "Checked" end if%>><br>
<input type="Submit">
</form>