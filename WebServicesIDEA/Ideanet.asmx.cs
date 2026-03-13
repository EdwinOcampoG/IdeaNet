using System;
using System.Data.OleDb;
using System.Data;
using System.Web;
using System.Web.Services;
using System.Net.Mail;
using System.Net;
using System.Web.Mvc;
using System.Linq;
using System.Collections.Generic;
using System.Web.UI.WebControls;
using System.Globalization;
using System.Web.Helpers;
using System.Configuration;
using System.Data.SqlClient;
using System.Net.Http;
using System.Threading.Tasks;
using Org.BouncyCastle.Asn1.X509;
using iTextSharp.text.pdf.codec.wmf;
using System.Collections.Concurrent;




namespace WebServicesIDEA
{
    /// <summary>
    /// Descripción breve de WebService1
    /// </summary>

    ///   
    [WebService(Namespace = "http://tempuri.org/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]



    // Para permitir que se llame a este servicio web desde un script, usando ASP.NET AJAX, quite la marca de comentario de la línea siguiente. 
    // [System.Web.Script.Services.ScriptService]
    public class WebService1 : System.Web.Services.WebService
    {

        public OleDbConnection connidea = new OleDbConnection();
        private const string cadena_consql = "Provider=SQLOLEDB.1;Password=Fomento2024*;User ID=Ideanet;Initial Catalog=IDEANet;Data Source=AGLISTENERSQL";
        public OleDbConnection connideati = new OleDbConnection();
        private const string cadena_ideadirti = "Provider=SQLOLEDB.1;Password=usrti2023*;User ID=usrti;Initial Catalog=idea_dirti;Data Source=AGLISTENERSQL";
        public OleDbConnection connideabiprb = new OleDbConnection();
        private const string cadena_ideabiprb = "Provider=SQLOLEDB.1;Password=Reportes2022++;User ID=IDEABI;Initial Catalog=IDEABI_PRB;Data Source=AGLISTENERSQL";
        public OleDbConnection conn = new OleDbConnection();
        private const string cadena_Control = "Provider=SQLOLEDB.1;Password=Fomento2025*;User ID=EventosIngreso;Initial Catalog=ContinuumDB;Data Source=172.16.85.6\\IDEA";

        public OleDbConnection conn_IdeaComprobante = new OleDbConnection();
        private const string cadena_IdeaComprobante = "Provider=SQLOLEDB.1;Password=6q6$PH74Qb4#;User ID=usrideanew;Initial Catalog=IDEA;Data Source=AGLISTENERSQL";



        [WebMethod]
        public DataSet Modulos_Ideanet(string usuario, int nivel)
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "select tum.*,tm.nommodulo,tm.pagina,tm.codpadre,tm.icono,tmp.nommodulo nompadre, tmp.pagina pagina_padre";
            sql = sql + " from Tbl_usuario_modulo tum, tbl_modulos tm left outer join tbl_modulos tmp on tm.codpadre = tmp.idmodulo";
            sql = sql + " where tum.login ='" + usuario + "'";
            sql = sql + " and tm.codpadre = " + nivel;
            sql = sql + " and tum.idmodulo = tm.idmodulo";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }



        [WebMethod]
        public DataSet Lotes_mas_dos_dias()
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "WITH LotesFiltrados AS (SELECT LE.LoteR026CAR AS Lote, LE.Nombre_cliente AS Cliente, LEE.FechaCreacion, ROW_NUMBER() OVER(PARTITION BY LE.LoteR026CAR ORDER BY LEE.FechaCreacion DESC) AS rn FROM h2hLoteEncabezado LE JOIN h2hLoteEncabezadoEstado LEE ON LE.LoteR026CAR = LEE.LoteR026CAR WHERE Estado != 500 AND Condicion = 1 AND LEE.FechaCreacion < DATEADD(DAY, -2, GETDATE()) ) SELECT Lote, Cliente, FechaCreacion FROM LotesFiltrados WHERE rn = 1 ORDER BY FechaCreacion ASC";

            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }


        [WebMethod]
        public DataSet Cod_Padre_Modulo(string urlModulo)
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "SELECT codpadre FROM Tbl_modulos WHERE pagina = '" + urlModulo + "'";

            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet LotesNovedadesDash()
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "SELECT LD.EstadoActualH2h, LD.LoteR027CAR, LD.SecuenciaR027SEC, TD.Estado, TD.MensajeCliente FROM h2hLoteDetalle LD, h2hTipoEstadoLoteDetalle TD WHERE EstadoActualH2h IN (402, 51, 101) AND TD.IdEstadoLoteDetalle = LD.EstadoActualH2h";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet LotesEstadoDetallesDash()
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "SELECT LDE.IdLoteDetalleEstado AS Id, LDE.LoteR027CAR AS Lote, LDE.SecuenciaR027SEC AS Detalle, LDE.IdEstado AS IdEstado, LDE.Fecha AS Fecha, LDE.Usuario AS Usuario, CASE WHEN LDE.Observacion IS NULL OR LTRIM(RTRIM(LDE.Observacion)) = '' THEN 'Sin Información' ELSE LDE.Observacion END AS Observacion, TELD.Estado AS Estado, CASE WHEN TELD.MensajeCliente IS NULL OR LTRIM(RTRIM(TELD.MensajeCliente)) = '' THEN 'Sin Información' ELSE TELD.MensajeCliente END AS MensajeCliente FROM h2hLoteDetalleEstado LDE, h2hTipoEstadoLoteDetalle TELD WHERE TELD.IdEstadoLoteDetalle = LDE.IdEstado order by Fecha desc";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }


        [WebMethod]
        public DataSet Nombre_Modulo(int idModulo)
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "SELECT nommodulo FROM Tbl_modulos where idmodulo = " + idModulo;

            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet Consulta_Usuarios_SIIF()
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "SELECT X02COD AS CODIGO, X02USR AS USUAIO, X02NBR AS NOMBRE, X02CRG AS CARGO, X02CPE AS CODPERFIL, X02EST AS ESTADOUSUARIO FROM LINKDB2.CLDPRD06.IDEINPROAS.SIIS02 WHERE X02EST IN(1, 2) ORDER BY X02NBR ASC, X02COD ASC";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet Consulta_Perfil_SIIF_Por_Pefil(string perfil)
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "SELECT X03CPE AS IDPERFIL, X03CON AS COD, X03DES AS DESPERFIL, X03EST AS ESTPERFIL, X03NFU AS CODFUNCION, X03CLA AS CLASEPERFIL, F.X01DSF AS FUNCION FROM LINKDB2.CLDPRD06.IDEINPROAS.SIIS03 P LEFT JOIN LINKDB2.CLDPRD06.IDEINPROAS.SIIS01 F ON P.X03NFU = F.X01NMR WHERE X03CPE = '" + perfil + "' AND X03EST = 1 ORDER BY X03CLA DESC, X03CON ASC";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet Movimientos_Cuentas(string cuenta)
        {
            var sql = "";
            connidea.ConnectionString = cadena_ideadirti;

            sql = "SELECT A.[Fecha_Proceso],A.[Nit], RTRIM(B.Cliente) as Cliente,A.[Cuenta],RTRIM(A.[Tipo_Transaccion]) as Tipo_Transaccion,RTRIM(A.[Transaccion]) as Transaccion,A.[Valor_Movimiento],A.[Signo] FROM [IDEABI].[BI].[Mov_Cuentas_Captaciones] AS A, [IDEABI].[BI].[TasafijaBI] AS B WHERE B.Fecha_Proceso = (SELECT MAX(Fecha_Proceso) FROM [IDEABI].[BI].[TasafijaBI]) AND A.Cuenta=(SELECT DISTINCT(B.Cuenta)) AND A.Producto<50 AND A.Cuenta = '" + cuenta + "' ORDER BY Fecha_Proceso ASC";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_ideadirti);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet Consulta_Perfil_SIIF_All()
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "SELECT X03CPE AS IDPERFIL, X03CON AS COD, X03DES AS DESPERFIL, X03EST AS ESTPERFIL, X03NFU AS CODFUNCION, X03CLA AS CLASEPERFIL FROM LINKDB2.CLDPRD06.IDEINPROAS.SIIS03 WHERE X03EST = 1 ORDER BY X03CPE, X03CLA DESC, X03CON ASC";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        [ValidateInput(false)]

        public string Enviar_Correo(String para, String asunto, String cuerpo)

        {
            var firma = "<br><br><html><head><style>body{font-family:'Arial';font-size: 16;}</style></head><body><table><tr><td >Instituto para el Desarrollo de Antioquia - IDEA<br>Calle 42 Nº 52 – 259<br>PBX: +57(4) 354 77 00 - Fax: +57(4) 381 06 58<br>Línea gratuita: 01 8000 94 2002 <br>Medellín - Colombia<br></font></td><td><img src=\'http://ideanet/img/logofirma.png'></td></tr></table></body><html>";
            MailMessage oMail = new MailMessage();
            oMail.From = new MailAddress("soporte@idea.gov.co");
            oMail.To.Add(para);
            oMail.Subject = asunto;
            oMail.Body = cuerpo + firma;
            oMail.IsBodyHtml = true;
            oMail.Priority = MailPriority.Normal;

            SmtpClient oSMTPServer = new SmtpClient("smtp.office365.com");
            oSMTPServer.Host = "smtp.office365.com";
            oSMTPServer.Port = 587;
            oSMTPServer.Credentials = new System.Net.NetworkCredential("soporte@idea.gov.co", "Antioquia2021++--**", "idea.gov.co");
            oSMTPServer.EnableSsl = true;
            oSMTPServer.DeliveryMethod = SmtpDeliveryMethod.Network;
            //oSMTPServer.UseDefaultCredentials = true;
            //oSMTPServer.UseDefaultCredentials = false;
            oSMTPServer.Send(oMail);

            return "exito";
        }

        [WebMethod]

        public DataSet Consultar_listas(String idpersona, String nompersona, String quienconsulta)

        {
            var sql = "";
            var strins = "";
            //var strlis = "";
            DataTable table = new DataTable();
            DataRow dr = table.NewRow();
            connideati.ConnectionString = cadena_ideadirti;

            sql = "select '' Id_Persona,'' Nombre_Persona,convert(varchar,fechaonu) Onu,";
            sql += " Convert(varchar,fechaofac) Ofac_por_id,convert(varchar,fechaofac) Ofac,";
            sql += " convert(varchar,fechaterr) Terroristas_UE,convert(varchar,fechaue) Union_Europea from listas_fechas union";

            sql += " select '" + idpersona + "' Id_Persona,'" + nompersona + "' Nombre_Persona,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from Lista_ONU where nombre like '%" + nompersona + "%') Onu,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from Lista_ofac where idpersona like '%" + idpersona + "%') Ofac_por_id,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from Lista_ofac where nombre like '%" + nompersona + "%') Ofac,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from Lista_terr where nombre like '%" + nompersona + "%') Terroristas_UE,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from Lista_ue where nombre like '%" + nompersona + "%') Union_Europea";

            OleDbDataAdapter da = new OleDbDataAdapter(sql, connideati);
            DataSet ds = new DataSet();
            da.Fill(ds);

            strins = "";
            dr = ds.Tables[0].Rows[1];
            strins = "insert into tbl_loglistas values ('" + quienconsulta + "',getdate(),'" + idpersona + "','" + nompersona + "',";
            strins = strins + "'" + dr[2].ToString() + "',";
            strins = strins + "'" + dr[3].ToString() + "',";
            strins = strins + "'" + dr[4].ToString() + "',";
            strins = strins + "'" + dr[5].ToString() + "',";
            strins = strins + "'" + dr[6].ToString() + "')";

            OleDbDataAdapter dalog = new OleDbDataAdapter(strins, connideati);
            DataSet dslog = new DataSet();
            dalog.Fill(dslog);
            return ds;

        }


        [WebMethod]

        public DataSet Consultar_Saldo_Multicash(String cuenta, String fechaMovimiento)

        {
            var sql = "";
            //var strins = "";
            DataTable table = new DataTable();
            DataRow dr = table.NewRow();
            connideabiprb.ConnectionString = cadena_ideabiprb;

            sql = "SELECT CODIGO_BANCO, CUENTA_BANCARIA, FECHA_MOVIMIENTOS, SALDO_INICIAL, TOTAL_DEBITOS, TOTAL_CREDITOS, SALDO_FINAL";
            sql += " FROM TES_ENCABEZADO_MULTICASH";
            sql += " WHERE  (FECHA_MOVIMIENTOS = '" + fechaMovimiento + "') AND (CUENTA_BANCARIA = '" + cuenta + "')";

            OleDbDataAdapter da = new OleDbDataAdapter(sql, connideabiprb);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        [ValidateInput(false)]

        public string Cargar_tasa(String fechatasa, String tasa, String valortasa)

        {
            string resultado = "";
            string connectionString = ConfigurationManager.ConnectionStrings["MiConexionIdeaNet"].ConnectionString;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                Context.Response.AddHeader("Access-Control-Allow-Origin", "*");

                try
                {
                    string sql = "INSERT INTO flujoFuturoTasas VALUES('" + fechatasa + "', " + tasa + ", " + valortasa + ")";
                    connection.Open();
                    SqlCommand command = new SqlCommand(sql, connection);
                    SqlDataReader reader = command.ExecuteReader();
                    resultado = "Tasa registrada con Exito!!!";
                }
                catch (Exception ex)
                {
                    resultado = "Error: " + ex.Message;
                }
            }

            return resultado;
        }


        [WebMethod]
        [ValidateInput(false)]

        public string Cargar_Observaciones(String lote, String secuencia, String observacion, String fecha, String usuario, String estado)

        {
            string resultado = "";
            string connectionString = ConfigurationManager.ConnectionStrings["MiConexionIdeaNet"].ConnectionString;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                Context.Response.AddHeader("Access-Control-Allow-Origin", "*");

                try
                {
                    string sql = "INSERT INTO h2hObservaListas VALUES('" + lote + "', " + secuencia + ", '" + observacion + "', '" + fecha + "', '" + usuario + "', " + estado + ")";
                    connection.Open();
                    SqlCommand command = new SqlCommand(sql, connection);
                    SqlDataReader reader = command.ExecuteReader();
                    if (estado != "1")
                    {
                        string estadoDetalle;
                        if (estado == "2")
                        {
                            estadoDetalle = "50";
                        }
                        else
                        {
                            estadoDetalle = "101";
                        }

                        string resulInsert = InsertDetalleLoteEstado(lote, secuencia, estadoDetalle, fecha, observacion, usuario);
                    }
                    resultado = "Observación registrada con Exito!!!";
                }
                catch (Exception ex)
                {
                    resultado = "Error: " + ex.Message;
                }
            }

            return resultado;
        }

        [WebMethod]
        [ValidateInput(false)]

        public string InsertDetalleLoteEstado(String lote, String secuencia, String estado, string fecha, string observacion, string usuario)

        {
            string resultado = "";
            string connectionString = ConfigurationManager.ConnectionStrings["MiConexionIdeaNet"].ConnectionString;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                Context.Response.AddHeader("Access-Control-Allow-Origin", "*");

                try
                {
                    string sql = "INSERT INTO h2hLoteDetalleEstado VALUES('" + lote + "', " + secuencia + ", " + estado + ", '" + fecha + "', '" + usuario + "', '" + observacion + "'); UPDATE h2hLoteDetalle SET EstadoActualH2h = " + estado + " WHERE LoteR027CAR = '" + lote + "' AND SecuenciaR027SEC = " + secuencia + ";";

                    connection.Open();
                    SqlCommand command = new SqlCommand(sql, connection);
                    SqlDataReader reader = command.ExecuteReader();

                    if (estado == "50")
                    {

                        string urlDuplicado = "http://webservices/ideanet.asmx/Validarduplicados?lote=" + lote;

                    }

                    resultado = "Detalle actualizado con Exito!!!";
                }
                catch (Exception ex)
                {
                    resultado = "Error: " + ex.Message;
                }
            }

            return resultado;
        }

        [WebMethod]
        public DataSet EventosCalendario(string año, string mes)
        {
            String sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "SELECT evento, periodo, fecha_cumplimiento, isnull(fecha_revisoria, '') fecha_revisoria,";
            sql = sql + " isnull(fecha_tramite, '') fecha_tramite,isnull(fecha_pago, '') fecha_pago, ";
            sql = sql + " DATEDIFF(DAY, convert(date, GETDATE()), fecha_cumplimiento) dias,id_calendario,secuencia";
            sql = sql + " FROM ContCalendarios c, ContFechasCalendarios f";
            sql = sql + " where año = '" + año + "'";
            sql = sql + " and month(fecha_cumplimiento) = '" + mes + "'";
            sql = sql + " and c.id = f.id_calendario";
            sql = sql + " order by 3";

            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet EventosCalendarioCompleto(string año, string mes)
        {
            String sql = "";
            connidea.ConnectionString = cadena_consql;


            sql = "SELECT id,calendario,grupo,evento,sustento,nota,id_calendario,secuencia,año,periodo,fecha_cumplimiento,";
            sql = sql + " isnull(fecha_revisoria,''),isnull(fecha_tramite,''),isnull(fecha_pago,''),DATEDIFF(DAY, convert(date, GETDATE()), fecha_cumplimiento) dias";
            sql = sql + " FROM ContCalendarios c, ContFechasCalendarios f";
            sql = sql + " where c.id = f.id_calendario and año = '" + año + "'";
            sql = sql + " and month(fecha_cumplimiento) = '" + mes + "'";
            sql = sql + " order by 2";

            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }


        [WebMethod]
        public DataSet ObtenerListaControlIngresoHorasDias(string fechaIni, string fechafin, string funcionario)
        {
            string query = "";
            try
            {
                query = " WITH Movimientos AS(SELECT ae.ObjectIdLo, ae.TimeStamp, ae.PersonIdLo, p.FirstName + ' ' + p.LastName AS Funcionario, ";
                query += " CASE WHEN(ae.DoorIdHi = 1010834265 and ae.DoorIdLo = 1115691865) THEN 'ENTRADA' ";
                query += " WHEN(ae.DoorIdHi = 1010834265 and ae.DoorIdLo = 1115691872) THEN 'ENTRADA' ";
                query += "  WHEN(ae.DoorIdHi = 1010834265 and ae.DoorIdLo = 1115691867) THEN 'SALIDA' ";
                query += " WHEN(ae.DoorIdHi = 1010834265 and ae.DoorIdLo = 1115691868) THEN 'SALIDA' ";
                query += " WHEN(ae.DoorIdHi = 1010834272 and ae.DoorIdLo = 1115691865) THEN 'ENTRADA' ";
                query += " WHEN(ae.DoorIdHi = 1010834272 and ae.DoorIdLo = 1115691866) THEN 'SALIDA' ";
                query += " ELSE '' END AS PuertaNom ";
                query += " FROM dbo.AccessEvent ae INNER JOIN dbo.Personnel p ON p.ObjectIdLo = ae.PersonIdLo ";
                query += " WHERE (ae.TimeStamp >= CONVERT(DATETIME, '" + fechaIni + " 00:00:00', 102)) and (ae.TimeStamp <= CONVERT(DATETIME, '" + fechafin + " 23:59:00', 102)) AND ae.PersonIdLo = " + funcionario + " ";
                query += " AND((ae.DoorIdHi = 1010834265 and ae.DoorIdLo IN(1115691865, 1115691872, 1115691867, 1115691868))    OR(ae.DoorIdHi = 1010834272 and ae.DoorIdLo IN(1115691865, 1115691866)) ) ), ";
                query += " Emparejado AS(  SELECT  m.*, ";
                query += " LAG(m.PuertaNom) OVER(PARTITION BY m.PersonIdLo, CAST(m.TimeStamp AS DATE) ORDER BY m.TimeStamp) AS MovimientoAnterior, ";
                query += " LAG(m.TimeStamp) OVER(PARTITION BY m.PersonIdLo, CAST(m.TimeStamp AS DATE) ORDER BY m.TimeStamp) AS HoraAnterior ";
                query += " FROM Movimientos m ) , SumaIntervalos AS( ";
                query += " SELECT CAST(m.TimeStamp AS DATE) AS Fecha, m.PersonIdLo, m.Funcionario, ";
                query += " SUM(DATEDIFF(MINUTE, m.HoraAnterior, m.TimeStamp)) AS MinutosTrabajados ";
                query += " FROM Emparejado m WHERE m.MovimientoAnterior = 'ENTRADA' AND m.PuertaNom = 'SALIDA' ";
                query += " GROUP BY CAST(m.TimeStamp AS DATE), m.PersonIdLo, m.Funcionario ), RangoDia AS( ";
                query += " SELECT CAST(TimeStamp AS DATE) AS Fecha, PersonIdLo, ";
                query += " MIN(CASE WHEN PuertaNom = 'ENTRADA' THEN TimeStamp END) AS PrimeraEntrada, ";
                query += " MAX(CASE WHEN PuertaNom = 'SALIDA' THEN TimeStamp END) AS UltimaSalida  FROM Movimientos GROUP BY CAST(TimeStamp AS DATE), PersonIdLo) ";
                query += " SELECT  r.Fecha, s.PersonIdLo, s.Funcionario, ";
                query += " RIGHT('0' + CAST(DATEDIFF(MINUTE, r.PrimeraEntrada, r.UltimaSalida) / 60 AS VARCHAR), 2) + ':' + ";
                query += " RIGHT('0' + CAST(DATEDIFF(MINUTE, r.PrimeraEntrada, r.UltimaSalida) % 60 AS VARCHAR), 2) AS TiempoTotal_Rango, ";
                query += " RIGHT('0' + CAST(s.MinutosTrabajados / 60 AS VARCHAR), 2) + ':' +  RIGHT('0' + CAST(s.MinutosTrabajados % 60 AS VARCHAR), 2)  AS TiempoEfectivo, ";
                query += " RIGHT('0' + CAST((DATEDIFF(MINUTE, r.PrimeraEntrada, r.UltimaSalida) - s.MinutosTrabajados) / 60 AS VARCHAR), 2) + ':' + ";
                query += " RIGHT('0' + CAST((DATEDIFF(MINUTE, r.PrimeraEntrada, r.UltimaSalida) - s.MinutosTrabajados) % 60 AS VARCHAR), 2)   AS TiempoNoTrabajado ";
                query += " FROM RangoDia r INNER JOIN SumaIntervalos s  ON r.Fecha = s.Fecha AND r.PersonIdLo = s.PersonIdLo ORDER BY r.Fecha";

                conn.ConnectionString = cadena_Control;
                OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
                DataSet ds = new DataSet();
                da.Fill(ds);
                return ds;
            }
            catch (Exception exp)
            {
                throw exp;
            }

        }


        [WebMethod]
        public DataSet ObtenerListaControlIngreso(string fechaIni, string fechafin, string funcionario, string puertas)
        {
            string query = "";
            //  DataTable dtsiif = new DataTable();
            try
            {
                if (int.Parse(puertas.ToString()) == 0)
                {
                    query = "SELECT  ObjectIdLo, TimeStamp,  PersonIdLo, ";
                    query += " (SELECT FirstName + ' ' + LastName AS Expr1 FROM dbo.Personnel WHERE (ObjectIdLo = dbo.AccessEvent.PersonIdLo)) AS Funcionario,";
                    query += " (SELECT Department FROM dbo.Personnel AS Personnel_2 WHERE (ObjectIdLo = dbo.AccessEvent.PersonIdLo)) AS Dependencia, ";
                    query += " (SELECT JobTitle FROM dbo.Personnel AS Personnel_1 WHERE (ObjectIdLo = dbo.AccessEvent.PersonIdLo)) AS TipoFuncionario, ";
                    query += " (SELECT  uiName FROM dbo.Door WHERE (ObjectIdLo = dbo.AccessEvent.DoorIdLo) AND (ObjectIdHi = dbo.AccessEvent.DoorIdHi)) AS Puerta, ";
                    query += " CASE WHEN ( DoorIdHi=1010834265 and DoorIdLo=1115691865) THEN 'ENTRADA TN DERECHA' ";
                    query += " WHEN ( DoorIdHi=1010834265 and DoorIdLo=1115691872) THEN 'ENTRADA TN IZQUIERDA'";
                    query += " WHEN( DoorIdHi=1010834265 and DoorIdLo=1115691867) THEN 'SALIDA TN DERECHA'";
                    query += " WHEN( DoorIdHi=1010834265 and DoorIdLo=1115691868) THEN 'SALIDA TN IZQUIERDA'";
                    query += " WHEN( DoorIdHi=1010834272 and DoorIdLo=1115691865) THEN 'PARQUEADERO TN ENTRADA'";
                    query += " WHEN( DoorIdHi=1010834272 and DoorIdLo=1115691866) THEN 'PARQUEADERO TN SALIDA'";
                    query += " ELSE '' END AS PuertaNom";
                    query += " FROM dbo.AccessEvent";
                    query += " WHERE (TimeStamp >= CONVERT(DATETIME, '" + fechaIni + " 00:00:00', 102)) and (TimeStamp <= CONVERT(DATETIME, '" + fechafin + " 23:59:00', 102)) AND  PersonIdLo =" + funcionario + " AND ";
                    query += "  (( DoorIdHi=1010834265 and DoorIdLo=1115691865) OR";
                    query += "  ( DoorIdHi=1010834265 and DoorIdLo=1115691872) OR";
                    query += "  ( DoorIdHi=1010834265 and DoorIdLo=1115691867) OR";
                    query += "  ( DoorIdHi=1010834265 and DoorIdLo=1115691868) OR";
                    query += "  ( DoorIdHi=1010834272 and DoorIdLo=1115691865) OR";
                    query += "  ( DoorIdHi=1010834272 and DoorIdLo=1115691866) )";
                    query += "   order by TimeStamp";
                }
                else
                {
                    query = "SELECT  ObjectIdLo, TimeStamp,  PersonIdLo, ";
                    query += " (SELECT FirstName + ' ' + LastName AS Expr1 FROM dbo.Personnel WHERE (ObjectIdLo = dbo.AccessEvent.PersonIdLo)) AS Funcionario,";
                    query += " (SELECT Department FROM dbo.Personnel AS Personnel_2 WHERE (ObjectIdLo = dbo.AccessEvent.PersonIdLo)) AS Dependencia, ";
                    query += " (SELECT JobTitle FROM dbo.Personnel AS Personnel_1 WHERE (ObjectIdLo = dbo.AccessEvent.PersonIdLo)) AS TipoFuncionario, ";
                    query += " (SELECT  uiName FROM dbo.Door WHERE (ObjectIdLo = dbo.AccessEvent.DoorIdLo) AND (ObjectIdHi = dbo.AccessEvent.DoorIdHi)) AS Puerta, ";
                    query += " CASE WHEN ( DoorIdHi=1010834265 and DoorIdLo=1115691865) THEN 'ENTRADA TN DERECHA' ";
                    query += " WHEN ( DoorIdHi=1010834265 and DoorIdLo=1115691872) THEN 'ENTRADA TN IZQUIERDA'";
                    query += " WHEN( DoorIdHi=1010834265 and DoorIdLo=1115691867) THEN 'SALIDA TN DERECHA'";
                    query += " WHEN( DoorIdHi=1010834265 and DoorIdLo=1115691868) THEN 'SALIDA TN IZQUIERDA'";
                    query += " WHEN( DoorIdHi=1010834272 and DoorIdLo=1115691865) THEN 'PARQUEADERO TN ENTRADA'";
                    query += " WHEN( DoorIdHi=1010834272 and DoorIdLo=1115691866) THEN 'PARQUEADERO TN SALIDA'";
                    query += " ELSE '' END AS PuertaNom";
                    query += " FROM dbo.AccessEvent";
                    query += " WHERE (TimeStamp >= CONVERT(DATETIME, '" + fechaIni + " 00:00:00', 102)) and (TimeStamp <= CONVERT(DATETIME, '" + fechafin + " 23:59:00', 102)) AND  PersonIdLo =" + funcionario + " ";

                    query += "   order by TimeStamp";
                }

                conn.ConnectionString = cadena_Control;
                OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
                DataSet ds = new DataSet();
                da.Fill(ds);
                return ds;
            }
            catch (Exception exp)
            {
                throw exp;
            }

        }

        [WebMethod]
        public DataSet ObtenerListaControlIngresoFuncionarios()
        {
            string query;
            query = "SELECT distinct  (FirstName + ' ' + LastName) AS Funcionarios, ObjectIdLo  FROM dbo.Personnel where JobTitle = 'EMPLEADO'  and ObjectIdLo in (SELECT distinct PersonIdLo FROM dbo.AccessEvent WHERE (TimeStamp >= CONVERT(DATETIME, '2025-01-01 00:00:00', 102))) order by Funcionarios";

            conn.ConnectionString = cadena_Control;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);

            return ds;
        }


        [WebMethod]
        public DataSet ObtenerListaCorreoEnvioComprobante()
        {
            string query;
            query = "SELECT  S_Nit, S_Nombre, ISNULL(S_EnvioCorreo_Comprobante_Pago, ' ') S_EnvioCorreo_Comprobante_Pago, ISNULL(S_Correo1_Comprobante_Pago, ' ') S_Correo1_Comprobante_Pago, ISNULL(S_EnvioCorreo_EstadoCuenta, ' ') S_EnvioCorreo_EstadoCuenta, ISNULL(S_Correo1_EstadoCuenta, ' ') S_Correo1_EstadoCuenta, ISNULL(S_EnvioCorreo_Cartera, ' ') S_EnvioCorreo_Cartera, ISNULL(S_Correo1_Cartera, ' ') S_Correo1_Cartera FROM MULTICASH.ENVIO_CLIENTE";
            conn_IdeaComprobante.ConnectionString = cadena_IdeaComprobante;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn_IdeaComprobante);
            DataSet ds = new DataSet();
            da.Fill(ds);

            return ds;
        }

        [WebMethod]
        public DataSet ObtenerListaCorreoEnvioComprobanteLog(string nit)
        {
            string query;
            query = "SELECT Id_Historia, Id_Envio_Cliente, D_Fecha_inicio, D_fecha_fin, S_Evento, N_NroArchivos FROM MULTICASH.ENVIO_CLIENTE_HISTORIA WHERE (Id_Envio_Cliente = '" + nit + "')" +
                " ORDER BY D_fecha_fin DESC";
            conn_IdeaComprobante.ConnectionString = cadena_IdeaComprobante;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn_IdeaComprobante);
            DataSet ds = new DataSet();
            da.Fill(ds);

            return ds;
        }

        [WebMethod]
        public DataSet NotificacionUsuarioModulo(string usuario)
        {
            var sql = "";
            connidea.ConnectionString = cadena_consql;

            sql = "SELECT noti as Acceso FROM Tbl_usuario_modulo WHERE idmodulo = 5 AND login = '" + usuario + "'";

            //return sql;
            OleDbDataAdapter da = new OleDbDataAdapter(sql, cadena_consql);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;

        }


        public enum TipoComprobante
        {
            Cartera,
            EstadoCuenta,
            Comprobante_Pago
        }

        /// <summary>
        /// </summary>
        /// <param name="tipoComprobante">Tipo de comprobante a actualizar (Cartera, EstadoCuenta o Comprobante_Pago).</param>
        /// <returns>"ok" si la actualización fue exitosa, o un mensaje de error si ocurre una excepción.</returns>
        [WebMethod(Description = "Actualiza el correo de envío de comprobantes para un cliente.")]
        public string ActualizarCorreoEnvioComprobante(TipoComprobante tipoComprobante, string nit, string estado, string correo)
        {
            try
            {
                string campoEnvio = "";
                string campoCorreo = "";

                // Determinar los nombres de campo según el tipo de comprobante
                switch (tipoComprobante)
                {
                    case TipoComprobante.Cartera:
                        campoEnvio = "S_EnvioCorreo_Cartera";
                        campoCorreo = "S_Correo1_Cartera";
                        break;

                    case TipoComprobante.EstadoCuenta:
                        campoEnvio = "S_EnvioCorreo_EstadoCuenta";
                        campoCorreo = "S_Correo1_EstadoCuenta";
                        break;

                    case TipoComprobante.Comprobante_Pago:
                        campoEnvio = "S_EnvioCorreo_Comprobante_Pago";
                        campoCorreo = "S_Correo1_Comprobante_Pago";
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(tipoComprobante), "Tipo de comprobante no válido.");
                }


                string query = $@"
                UPDATE MULTICASH.ENVIO_CLIENTE 
                SET {campoEnvio} = @estado, {campoCorreo} = @correo 
                WHERE S_Nit = @nit";

                string cadena_IdeaComprobante2 = cadena_IdeaComprobante.Replace("Provider=SQLOLEDB.1;", "");
                int filasAfectadas;

                using (SqlConnection conn = new SqlConnection(cadena_IdeaComprobante2))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@estado", estado);
                    cmd.Parameters.AddWithValue("@correo", correo);
                    cmd.Parameters.AddWithValue("@nit", nit);

                    conn.Open();
                    filasAfectadas = cmd.ExecuteNonQuery();
                }

                if (filasAfectadas > 0)
                    return "ok";
                else
                    return "sin cambios"; // No se encontró el NIT o no se modificaron datos
            }
            catch (Exception ex)
            {
                return "error correo envio de comprobantes: " + ex.Message;
            }
        }

        public string EjecutarQuery(String querysql)
        {
            string mensa = "ok";

            SqlConnection connection = new SqlConnection(cadena_IdeaComprobante);
            connection.Open();
            SqlCommand command = connection.CreateCommand();
            SqlTransaction transaction;
            transaction = connection.BeginTransaction();
            command.Connection = connection;
            command.Transaction = transaction;
            command.CommandTimeout = 120;
            try
            {
                command.CommandText = querysql;
                mensa = command.ExecuteNonQuery().ToString();
                transaction.Commit();

            }
            catch (Exception ex)
            {
                transaction.Rollback();
                Enviar_Correo("hectorvs@idea.gov.co,BrufeliRL@idea.gov.co,EdwinOG@idea.gov.co", "Error ejecutar query IdeaNET", ex.Message + " -- " + querysql);
                mensa = ex.Message;
            }

            command.Dispose();
            connection.Close();
            transaction.Dispose();
            return mensa;

        }

        [WebMethod]
        public string PruebaTarea()
        {
            //Enviar_Correo("hectorvs@idea.gov.co", "prueba tarea", "Probando correo desde tarea");

            return "ok";
        }

    }
}