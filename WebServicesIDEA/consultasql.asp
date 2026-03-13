<!DOCTYPE html>
<html lang="es" >
<meta http-equiv="Content-Type" content="text/html; charset=UTF-8">

<script type="text/javascript" src="/js/xlsx.full.min.js"></script>
    <script>

        function ExportToExcel(type, fn, dl) {
            var elt = document.getElementById('tabla');
            var wb = XLSX.utils.table_to_book(elt, { sheet: "sheet1" });
            return dl ?
                XLSX.write(wb, { bookType: type, bookSST: true, type: 'base64' }) :
                XLSX.writeFile(wb, fn || ('Resultado consulta SIIF.' + (type || 'xlsx')));
        }

    </script>
<%
set Con = Server.CreateObject("ADODB.Connection")
''strcon = "Provider=IBMDA400.DataSource.1;Password=cocacola3+4-;User ID=hectorvs;Data Source=10.60.1.27"
strcon = "Provider=IBMDA400.DataSource.1;Password=ODBCDBLINK;User ID=ODBCDBLINK;Data Source=10.60.1.27"
Con.open strcon
set rs=Server.CreateObject("ADODB.recordset")
str = "select  distinct a.nit_cliente, b.c40nom as nombre, a.cantidad from "
str = str & " (select c40nid as nit_cliente, count(c40nid) as cantidad from CLDPRD06.IDEINPROAS.siic40p"
str = str & " group by c40nid"
str = str & " having count(c40nid) > 1) a, CLDPRD06.IDEINPROAS.siic40p b"
str = str & " where a.nit_cliente = b.c40nid"
str = str & " order by nit_cliente"
''response.write str
''IDEINPROAS.siid20
''convenio:d20nce
'' nombre: d20dce
''select distinct a.nit_cliente, b.c40nom as nombre, a.cantidad from (select c40nid as nit_cliente, count(c40nid) as cantidad from CLDPRD06.IDEINPROAS.siic40p group by c40nid having count(c40nid) > 1) a, CLDPRD06.IDEINPROAS.siic40p b where a.nit_cliente = b.c40nid order by nit_cliente

''rs.Open str, Con,2 ,1
sql = request.form("sql")
'response.write sql
%>
select * from CLDPRD06.IDEINPROAS.<br>
Ingrese la consulta sql a ejecutar en el AS400<br>
<form action="consultasql.asp" method="post">
	<textarea name="sql" cols="100" rows="6"><%=sql%></textarea><BR>
	<input type="Submit" text"Enviar" class="detalle" style="z-index: 9; background-color: rgb(33, 113, 55); font-family: 'Google Sans', Arial, sans-serif; height: auto; width: auto; color: rgb(255, 255, 255); text-decoration: none; white-space: nowrap; min-height: 0px; min-width: 0px; max-height: none; max-width: none; text-align: left; line-height: 15px; letter-spacing: 0px; font-weight: 400; font-size: 12px; box-shadow: rgba(0, 0, 0, 0.15) 5px 7px 26px 0px; padding: 3px 20px; border-radius: 23px; backdrop-filter: none; filter: brightness(100%); transform-origin: 50% 50%; opacity: 1; transform: translate(0px, 0px); visibility: visible; border-width: 0px;">

<button onclick="ExportToExcel('xlsx')" class="detalle" style="z-index: 9; background-color: #217137; font-family: 'Google Sans', Arial, sans-serif; height: auto; width: auto; color: rgb(255, 255, 255); text-decoration: none; white-space: nowrap; min-height: 0px; min-width: 0px; max-height: none; max-width: none; text-align: left; line-height: 15px; letter-spacing: 0px; font-weight: 400; font-size: 12px; box-shadow: rgba(0, 0, 0, 0.15) 5px 7px 26px 0px; padding: 3px 20px; border-radius: 23px; backdrop-filter: none; filter: brightness(100%); transform-origin: 50% 50%; opacity: 1; transform: translate(0px, 0px); visibility: visible; border-width: 0px;">Exportar a Excel</button>
</form>
<br>
<table width="100%" border="1" cellspacing="0" id="tabla" name="tabla">
<%

if sql <> "" then
    inse = InStr(sql,"insert")
    dele = InStr(sql,"delete")
    upda = InStr(sql,"update")
    alte = InStr(sql,"alter")

	if inse = 0 and dele = 0 and upda = 0 and alte = 0 then
		on error resume next
		rs.Open sql, Con,2 ,1
		If Err.Number = 0 Then
			response.write "<tr>"
			for i = 0 to rs.fields.Count - 1
				response.write "<td bgcolor='#217137' style='color:#ffffff'>"
				response.write rs.fields(i).name
				response.write "</td>"

			next
			response.write "</tr>"
			do while not rs.eof
				response.write "<tr>"
				%>

				<%for i = 0 to rs.fields.Count - 1
					response.write "<td>"
					response.write Server.HTMLEncode(rs(i))
					response.write "</td>"
				next
				response.write "</tr>"
			rs.movenext
			loop

			rs.close
		else
			response.write "Ha ocurrido un error. La sentencia sql suministrada no se pudo ejecutar<br>"
			response.write err.Description
		end if
	else
		Response.write "LA instrucción " & SQL & " No esta permitida"
	end if
end if
response.write "</table>"
con.close
%>
</table>
<br>
</html>