using iTextSharp.text.pdf.codec.wmf;
using Newtonsoft.Json;
using Org.BouncyCastle.Asn1.X509;
using Renci.SshNet;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Mail;
using System.Net.Mime;
using System.Reflection.Emit;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Script.Services;
using System.Web.Services;
using System.Web.UI.WebControls;



namespace WebServicesIDEA
{
    /// <summary>
    /// Descripción breve de H2H
    /// </summary>
    ///[WebService(Namespace = "http://tempuri.org/")]
    [WebService(Namespace = "http://microsoft.com/")]

    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    // Para permitir que se llame a este servicio web desde un script, usando ASP.NET AJAX, quite la marca de comentario de la línea siguiente. 
    //[System.Web.Script.Services.ScriptService]

    public class H2H : System.Web.Services.WebService
    {
        public OleDbConnection conn = new OleDbConnection();
        private const string cadena_consql = "Provider=SQLOLEDB.1;Password=Ideanetpru*;User ID=IdeanetPRU;Initial Catalog=IdeanetPRU;Data Source=AGLISTENERSQL";
        private const string cadena_consql1 = "Password=Ideanetpru*;User ID=IdeanetPRU;Initial Catalog=IDEANetPRU;Data Source=AGLISTENERSQL";
        //string cadena = "Password=Fomento2024*;User ID=Ideanet;Initial Catalog=IDEANet;Data Source=174.16.3.7";
        //public OleDbConnection connideabiprb = new OleDbConnection();
        private const string cadena_ideabiprb = "Provider=SQLOLEDB.1;Password=Reportes2022++;User ID=IDEABI;Initial Catalog=IDEABI_PRB;Data Source=AGLISTENERSQL";
        private const string cadena_as400 = "Provider=IBMDA400.DataSource.1;Password=ODBCDBLINK;User ID=ODBCDBLINK;Data Source=10.60.1.27;";

        //string coneSQL = ConfigurationManager.ConnectionStrings["ConeSQL"].ConnectionString;


        //public class ArchivoParaEnviar
        //{
        //    public string Origen { get; set; }
        //    public string Destino { get; set; }
        //    public string Canal { get; set; }
        //    public string Lote { get; set; }
        //    public string Secuencia { get; set; }
        //    public string Host { get; set; }
        //    public int Puerto { get; set; }
        //    public string Usuario { get; set; }
        //    public string Password { get; set; }
        //    public string Entrega { get; set; }
        //}


        [WebMethod]
        public string InsertarEstadoDetalle(String lote, String secuencia, string estado, String usuario, string nota)
        {
            try
            {
                string query = "";
                query = "insert into h2hLoteDetalleEstado (LoteR027CAR, SecuenciaR027SEC, IdEstado, Fecha, Usuario, Observacion)";
                query += " values ('" + lote + "'," + secuencia + ",'";
                query += estado + "',getdate(),'" + usuario + "','" + nota + "');";
                EjecutarQuery(query);
                //query = "update h2hLoteDetalle set estadoactualH2h = '" + estado + "'";
                //query += " where LoteR027CAR = '" + lote + "' and SecuenciaR027SEC = '" + secuencia + "'";
                //EjecutarQuery(query);
                return "ok";
            }
            catch (Exception ex)
            {
                return "error Insertar Lote detalle: " + ex.Message;
            }
        }

        [WebMethod]
        public string InsertarEstadoDetallesinsec(String lote, string estado, String usuario, string nota)
        {
            try
            {
                string query = "";
                query = "insert into h2hLoteDetalleEstado(LoteR027CAR, SecuenciaR027SEC, IdEstado, Fecha, Usuario, Observacion)";
                query += " values('" + lote + "', (select min(SecuenciaR027SEC) FROM h2hLoteDetalle  ";
                query += " where LoteR027CAR = '" + lote + "'),'" + estado + "',getdate(),'" + usuario + "','" + nota + "')";

                EjecutarQuery(query);
                return "ok";
            }
            catch (Exception ex)
            {
                return "error Insertar Lote detalle sin secuencia: " + ex.Message;
            }
        }

        public string EjecutarQuery(String querysql)
        {
            string mensa = "ok";

            SqlConnection connection = new SqlConnection(cadena_consql1);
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
                Enviar_Correo("hectorvs@idea.gov.co,BrufeliRL@idea.gov.co,EdwinOG@idea.gov.co", "error ejecutar query H2H", ex.Message + " -- " + querysql);
                mensa = ex.Message;
            }

            command.Dispose();
            connection.Close();
            transaction.Dispose();
            return mensa;

        }

        [WebMethod]
        public string prueba()
        {
            string sql = "select top 1 * from h2hLoteDetalle";
            string resp = EjecutarQuery(sql);
            return resp;

        }
        public string ActualizarEstadoEncabezado(String lote, string estado)
        {
            string query;

            try
            {
                query = "update h2hLoteEncabezado set estado = '" + estado + "' ";
                query += " where LoteR026CAR = '" + lote + "';";
                EjecutarQuery(query);
                ActualizarEstadoLoteEncabezado(lote, Convert.ToInt32(estado));

                return "ok";
            }
            catch (Exception ex)
            {
                return "error ActualizarEstadoEncabezado:" + ex.Message;
            }
        }

        [WebMethod]
        public string Actualizarsaldofondeo(string canal, string valor, string usuario, string fuente)
        {
            try
            {
                string query = "";
                query = "update  h2hCanalDePago set saldocuenta = saldocuenta    - " + valor + " where IdCanalDePago = " + canal;
                EjecutarQuery(query);

                //int valorNumero = (int.Parse(valor) * -1);
                long valorNumero = (long)Convert.ToDouble(valor);

                string queryFondeo = "INSERT INTO h2hFondeo (IdCanalDePago, Valor, Usuario, Fuente) VALUES(" + canal + ", " + valorNumero + ", '" + usuario + "', '" + fuente + "')";
                EjecutarQuery(queryFondeo);
                return "ok";

            }
            catch (Exception ex)
            {
                return "Error Actualizarsaldofondeo: " + ex.Message;
            }
        }

        [WebMethod]
        public string Enviar_Correo(String para, String asunto, String cuerpo)

        {
            try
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
                oSMTPServer.Send(oMail);
                return "exito";
            }
            catch (Exception ex)
            {

                return ("error " + ex.Message + " - " + ex.ToString());
            }
        }

        [WebMethod]
        public string Enviar_CorreoAnexo(String para, String asunto, String cuerpo, string anexo)
        {
            var firma = "<br><br><html><head><style>body{font-family:'Arial';font-size: 16;}</style></head><body><table><tr><td >Instituto para el Desarrollo de Antioquia - IDEA<br>Calle 42 Nº 52 – 259<br>PBX: +57(4) 354 77 00 - Fax: +57(4) 381 06 58<br>Línea gratuita: 01 8000 94 2002 <br>Medellín - Colombia<br></font></td><td><img src=\'http://ideanet/img/logofirma.png'></td></tr></table></body><html>";

            try
            {
                MailMessage oMail = new MailMessage();
                //Attachment data = new Attachment(@"e:\H2H\Comprobantes\"+anexo, MediaTypeNames.Application.Octet);
                Attachment data = new Attachment(anexo, MediaTypeNames.Application.Octet);
                oMail.From = new MailAddress("soporte@idea.gov.co");
                oMail.To.Add(para);
                oMail.Subject = asunto;
                oMail.Body = cuerpo + firma;
                oMail.IsBodyHtml = true;
                oMail.Attachments.Add(data);
                oMail.Priority = MailPriority.Normal;
                SmtpClient oSMTPServer = new SmtpClient("smtp.office365.com");
                oSMTPServer.Host = "smtp.office365.com";
                oSMTPServer.Port = 587;
                oSMTPServer.Credentials = new System.Net.NetworkCredential("soporte@idea.gov.co", "Antioquia2021++--**", "idea.gov.co");
                oSMTPServer.EnableSsl = true;
                oSMTPServer.DeliveryMethod = SmtpDeliveryMethod.Network;
                oSMTPServer.Send(oMail);
                return "exito";
            }
            catch (Exception ex)
            {
                return "error Enviar_CorreoAnexo: " + ex.Message;
            }
        }

        public string ObtenerValorDS(DataSet dsconsulta, int tabla, int fila, int posicion)
        {
            try
            {

                DataTable table = new DataTable();
                DataRow dr = table.NewRow();
                dr = dsconsulta.Tables[tabla].Rows[fila];
                return dr[posicion].ToString();
            }
            catch
            {
                return "Null";
            }
        }

        [WebMethod]
        public String CrearLotes(String lote)
        {
            string query;
            string querydet;
            string queryestado;
            string strexiste;
            ActualizarEstadoLoteEncabezado(lote, 0);
            conn.ConnectionString = cadena_consql;
            DataTable tablee = new DataTable();
            DataRow dre = tablee.NewRow();
            strexiste = "select count(1) from h2hLoteEncabezado where LoteR026CAR = '" + lote + "' ";
            OleDbDataAdapter dae = new OleDbDataAdapter(strexiste, conn);
            DataSet dse = new DataSet();
            dae.Fill(dse);
            dre = dse.Tables[0].Rows[0];

            if (dre[0].ToString() != "0")
            {
                return "Lote ya cargado";
            }
            else
            {
                //query = "insert into h2hLoteEncabezado ";
                //query += " select top 1 R026CAR,R026TID,R026NID,isnull(C40DIG,0),R026FEC ,R026EST,R026CTD,R026VTO,R026TCG,R026UCG,";
                //query += " R026UAP,R026CNT,R026GRP,R026TAP,R026SAP,R026ERR,1,isnull(C40NOM,'')";
                //query += " from linkdb2.CLDPRD06.IDEINPROAS.SIIR026 LEFT OUTER JOIN linkdb2.CLDPRD06.IDEINPROAS.siic40p";
                //query += " ON R026DIG = C40DIG and R026NID = C40NID";
                //query += " WHERE R026CAR = '" + lote + "' and  (R026EST = '3' or R026EST = '7')";
                query = "insert into h2hLoteEncabezado ";
                query += " select top 1 R026CAR,R026TID,R026NID,isnull(C40DIG, 0),R026FEC ,R026EST,R026CTD,R026VTO,R026TCG,R026UCG,";
                query += " R026UAP,R026CNT,R026GRP,R026TAP,R026SAP,R026ERR,1,isnull(C40NOM, '')";
                query += " from openquery(linkdb2, 'select * from CLDPRD06.IDEINPROAS.SIIR026 LEFT OUTER JOIN CLDPRD06.IDEINPROAS.siic40p ON R026DIG = C40DIG ";
                query += " and R026NID = C40NID WHERE R026CAR = ''" + lote + "'' and(R026EST = ''3'' or R026EST = ''7'')')";

                querydet = "insert into h2hLoteDetalle";
                querydet += " SELECT distinct (CASE WHEN G25CPG = '51' THEN 1 ELSE 500 END) ,";
                querydet += " ISNULL(G25CPG,0),R027CAR,R027SEC,R027OPE,R027TPO,R027POR,R027BDE,R027TPD,";
                querydet += " iif(R027BDE = '107' or R027BDE = '283',SUBSTRING(R027PDE,len(R027PDE)-10,len(R027PDE)),iif(R027BDE = '101' or R027BDE = '114'  or R027BDE = '292' or R027BDE = '106' ,";
                querydet += " SUBSTRING(R027PDE,len(R027PDE)-8,len(R027PDE)),";
                querydet += "convert(varchar,convert(numeric(17),R027PDE)))) R027PDE";
                querydet += " ,round(R027VAL,0,2) R027VAL,R027RF1,R027RF2,";
                //quitar tabulador y salto de linea al nombre
                querydet += " replace(replace(R027NOM,char(9),' '),char(13),' ') R027NOM,";
                querydet += "R027TIT,R027IDT,";

                querydet += " R027DGT,R027COD,R027NUT,R027MEN,R027EST,R027VEN,0,getdate()";
                querydet += " from openquery(linkdb2,'Select * from CLDPRD06.IDEINPROAS.SIIR027,";
                querydet += " CLDPRD06.IDEINPROAS.siin23 left outer join CLDPRD06.IDEINPROAS.SIIG25 on N23NCH = G25SEC";
                querydet += " WHERE R027CAR = ''" + lote + "'' AND R027CAR = N23RF1 AND R027SEC = N23RF2 and R027EST = ''1'' ORDER BY 4')";

                queryestado = "insert into h2hLoteDetalleEstado (LoteR027CAR, SecuenciaR027SEC, IdEstado, Fecha, Usuario, Observacion)";
                queryestado += "SELECT top 1 LoteR027CAR,(select min(SecuenciaR027SEC) FROM h2hLoteDetalle  where LoteR027CAR = '" + lote + "'),1,getdate(),'Monitor','Cración lote OK'";
                queryestado += "FROM h2hLoteDetalle  where LoteR027CAR = '" + lote + "'";

                try
                {
                    EjecutarQuery(query);
                    EjecutarQuery(querydet);
                    EjecutarQuery(queryestado);
                    dae.Dispose();
                    return ListasLoteBD(lote);



                }
                catch (Exception ex)
                {
                    dae.Dispose();
                    return "Error crear lote: " + ex.Message;
                }

            }


        }

        [WebMethod]
        public String ListasLoteBD(string lote)
        {
            //nom = nom.Replace("&", "%26").Replace("%", "%25").Replace("#", "%23").Replace("|", "%7C").Replace("<", "%3C").Replace(">", "%3E").Replace("?", "%3F");
            string query = "";
            string sql = "";
            string sqlcons;
            string sqllis;
            int bandera = 0;
            int cuantos = 0;
            sqllis = "insert into h2hListaRestrictivas";
            sql += " select LoteR027CAR,SecuenciaR027SEC, getdate() fecha,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from IDEA_DirTI.dbo.Lista_ONU where nombre like ''+NomTerceroR027NOM+'%') Onu,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from IDEA_DirTI.dbo.Lista_ofac where nombre like ''+NomTerceroR027NOM+'%') Ofac,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from IDEA_DirTI.dbo.Lista_ofac where idpersona like ''+NroIdentTerceroR027IDT+'%') Ofac_por_id,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from IDEA_DirTI.dbo.Lista_terr where nombre like ''+NomTerceroR027NOM+'%') Terroristas_UE,";
            sql += " (select case count(1) when 0 then 'No' Else 'Si' end from IDEA_DirTI.dbo.Lista_ue where nombre like ''+NomTerceroR027NOM+'%') Union_Europea,";
            sql += " (SELECT fechaactualonu FROM [IDEA_DirTI].[dbo].[Listas_fechas]),";
            sql += " (SELECT fechaactualofac FROM [IDEA_DirTI].[dbo].[Listas_fechas]),";
            sql += " (SELECT fechaactualterr FROM [IDEA_DirTI].[dbo].[Listas_fechas]),";
            sql += " (SELECT fechaactualue FROM [IDEA_DirTI].[dbo].[Listas_fechas]),";

            sql += " (SELECT fechaonu FROM [IDEA_DirTI].[dbo].[Listas_fechas]),";
            sql += " (SELECT fechaofac FROM [IDEA_DirTI].[dbo].[Listas_fechas]),";
            sql += " (SELECT fechaterr FROM [IDEA_DirTI].[dbo].[Listas_fechas]),";
            sql += " (SELECT fechaue FROM [IDEA_DirTI].[dbo].[Listas_fechas])";

            sql += " from h2hLoteDetalle where LoteR027CAR  = '" + lote + "'";
            sql += " and EstadoActualH2h  = '1'";
            sqllis += sql;

            EjecutarQuery(sqllis);

            query = "update h2hLoteDetalle set estadoactualH2h = '50' ";
            query += " where LoteR027CAR = '" + lote + "' and estadoactualH2h = '1'";
            EjecutarQuery(query);

            sqlcons = " SELECT * FROM h2hListaRestrictivas  where idlote = '" + lote + "'";
            sqlcons += " and (resulonu = 'Si' or resulofac = 'Si' or resulofacid = 'Si' or resulterr = 'Si' or resulue = 'Si') ";
            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(sqlcons, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            foreach (DataRow x in ds.Tables[0].Rows)
            {

                query = "update h2hLoteDetalle set estadoactualH2h = '51'";
                query += " where LoteR027CAR = '" + lote + "' and SecuenciaR027SEC = '" + x[1].ToString() + "'";
                EjecutarQuery(query);
                query = "insert into h2hLoteDetalleEstado (LoteR027CAR, SecuenciaR027SEC, IdEstado, Fecha, Usuario, Observacion)";
                query += " values ('" + lote + "','" + x[1].ToString() + "','51',getdate(),'Proceso','Validacion Listas Fallido')";
                EjecutarQuery(query);
                bandera = 1;
                cuantos++;

            }
            if (bandera == 1)
            {



                ActualizarEstadoEncabezado(lote, "2");
                InsertarEstadoDetallesinsec(lote, "51", "Proceso", "Se encontró una coincidencia en lista ok");
                Enviar_Correo("juansm@idea.gov.co,LilianaRM@idea.gov.co,DianaOV@idea.gov.co,YuvenDL@idea.gov.co,IsabelVZ@idea.gov.co,MauricioGH@idea.gov.co", "Validación Listas H2H", "<img src='http://ideanet/img/alerta.gif' width='60' height='60'><br>El Lote " + lote + " presenta novedad en listas.  Por favor revisar ");
            }
            else
            {
                InsertarEstadoDetallesinsec(lote, "50", "Proceso", "Validacion listas del lote ok");
            }

            sqlcons = " SELECT count(1) FROM h2hListaRestrictivas  where idlote = '" + lote + "'";
            sqlcons += " and (resulonu = 'No' and resulofac = 'No' and resulofacid = 'No' and resulterr = 'No' and resulue = 'No') ";
            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter daok = new OleDbDataAdapter(sqlcons, conn);
            DataSet dsok = new DataSet();
            daok.Fill(dsok);
            cuantos = Int32.Parse(ObtenerValorDS(dsok, 0, 0, 0).ToString());


            if (cuantos > 0)
            {
                da.Dispose();
                daok.Dispose();
                dsok.Dispose();
                return "listas: " + ValidarSaldos(lote);
            }
            else
            {
                da.Dispose();
                daok.Dispose();
                dsok.Dispose();
                return "Listas: Sin datos para continuar";
            }

        }

        //public string ValidarduplicadosNOSEIMPLEMENTA(String lote)

        //{
        //    string sec;
        //    string idpersona;
        //    string loteduplicado;
        //    string lotes = "";
        //    string query ;
        //    string querydup;
        //    //querydup = "insert into h2hLoteDetalleEstado(LoteR027CAR, SecuenciaR027SEC, IdEstado, Fecha, Usuario, Observacion)";
        //    //querydup += " select LoteR027CAR, SecuenciaR027SEC, '60', getdate(), Usuario,'Validacion Duplicados OK'";
        //    //querydup += " from h2hLoteDetalleEstado where LoteR027CAR = '" + lote + "' and IdEstado = 50";
        //    //EjecutarQuery(querydup);
        //    querydup = "";
        //    query = "select LoteR026CAR,d.SecuenciaR027SEC, NroIdentTerceroR027IDT,fecha";
        //    query += " from h2hLoteEncabezado E,h2hLoteDetalle d, h2hLoteDetalleEstado est";
        //    query += " where e.LoteR026CAR = d.LoteR027CAR";
        //    query += " and d.LoteR027CAR = est.LoteR027CAR";
        //    query += " and d.SecuenciaR027SEC = est.SecuenciaR027SEC";
        //    query += " and est.IdEstado = 50";
        //    query += " and e.LoteR026CAR <> '" + lote + "'";
        //    query += " and d.NroIdentTerceroR027IDT in (";
        //    query += " select NroIdentTerceroR027IDT";
        //    query += " from h2hLoteEncabezado E2, h2hLoteDetalle d2, h2hLoteDetalleEstado est2";
        //    query += " where e2.LoteR026CAR = '" + lote + "'";
        //    //query += " and d.EstadoActualH2h = 50";
        //    query += " and e2.LoteR026CAR = d2.LoteR027CAR";
        //    query += " and d2.LoteR027CAR = est2.LoteR027CAR";
        //    query += " and d2.SecuenciaR027SEC = est2.SecuenciaR027SEC";
        //    query += " and d2.ValorR027VAL = d.ValorR027VAL";
        //    query += " and est2.Fecha <= est.fecha + 0.00694444444444444)";

        //    conn.ConnectionString = cadena_consql;

        //    OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
        //    DataSet ds = new DataSet();
        //    da.Fill(ds);

        //    if (ds.Tables[0].Rows.Count > 0)
        //    {
        //        foreach (DataRow x in ds.Tables[0].Rows)
        //        {
        //            idpersona = x["NroIdentTerceroR027IDT"].ToString();
        //            sec = x["SecuenciaR027SEC"].ToString();
        //            loteduplicado = x["LoteR026CAR"].ToString();
        //            lotes += loteduplicado;
        //            if (loteduplicado != "")
        //            {
        //                //InsertarEstadoDetalle(lote, sec, "61", "Proceso", "El cliente con id = " + idpersona + " aparece con el mismo monto en otro lote " + loteduplicado + " cliente " + idpersona + " ingresado hace menos de 10 minutos");

        //                querydup += "insert into h2hLoteDetalleEstado (LoteR027CAR, SecuenciaR027SEC, IdEstado, Fecha, Usuario, Observacion)";
        //                querydup += " values ('" + lote + "','" + sec + "','61',getdate(),'Proceso','El cliente con id = " + idpersona + " aparece con el mismo monto en otro lote " + loteduplicado + " cliente " + idpersona + " ingresado hace menos de 10 minutos');";

        //                querydup += "update h2hLoteDetalle set estadoactualH2h = '61'";
        //                querydup += " where LoteR027CAR = '" + lote + "' and SecuenciaR027SEC = '" + sec + "' and estado = 50";
        //            }

        //        }

        //    }
        //    if (lotes != "")
        //    {
        //        ActualizarEstadoEncabezado(lote, "3");
        //        EjecutarQuery(querydup);
        //        Enviar_Correo("hectorvs@idea.gov.co,BrufeliRL@idea.gov.co,EdwinOG@idea.gov.co", "Validación Duplicados H2H", "<img src='http://ideanet/img/alerta.gif' width='60' height='60'><br>El lote " + lote + " aparece con registros iguales que otro lote (" + lotes + ") ingresado hace menos de 10 minutos.  Por favor revisar ");
        //        conn.Close();
        //        return "error validando saldos";
        //    }
        //    else
        //    {
        //        ActualizarEstadoEncabezado(lote, "1");
        //        InsertarEstadoDetalle(lote, "1", "60", "Proceso", "Validacion duplicados del lote ok");
        //        querydup = "update h2hLoteDetalle set estadoactualH2h = '60'";
        //        querydup += " where LoteR027CAR = '" + lote + "' and estadoactualH2h= 50";
        //        EjecutarQuery(querydup);
        //        return "saldos: " + ValidarSaldos(lote);
        //    }
        //    //  return "exito";
        //}


        [WebMethod]
        public string ValidarSaldos(String lote)
        {
            string haysaldo = "0";
            string query = "";
            string querysal = "";
            string idcanal = "";
            int i = 0;
            int cuantos = 0;
            string valor;
            long total = 0;
            string resul = "";


            query = "select distinct LoteR027CAR,IdCanalPago ,sum(ValorR027VAL) suma,  iif(sum(ValorR027VAL) <= saldocuenta, 1, 0) cupo";
            query += " from h2hLoteDetalle d, h2hCanalDePago cp";
            query += " where LoteR027CAR = '" + lote + "'";
            query += " and (d.EstadoActualH2h = 50)";
            query += " and d.IdCanalPago = cp.IdCanalDePago";
            query += " group by LoteR027CAR,IdCanalPago,saldocuenta";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            querysal = "";
            cuantos = ds.Tables[0].Rows.Count;

            if (cuantos > 0)
            {

                foreach (DataRow x in ds.Tables[0].Rows)
                {
                    //secuencia = ds.Tables[0].Rows[i][1].ToString();
                    idcanal = ds.Tables[0].Rows[i][1].ToString();
                    valor = ds.Tables[0].Rows[i][2].ToString();
                    haysaldo = ds.Tables[0].Rows[i][3].ToString();
                    if (haysaldo == "1")
                    {
                        querysal += "update h2hLoteDetalle set estadoactualH2h = '70'";
                        querysal += " where LoteR027CAR = '" + lote + "' and IdCanalPago = '" + idcanal + "'";
                        querysal += " and EstadoActualH2h = 50";
                        EjecutarQuery(querysal);
                        total += (long)Convert.ToDouble(valor);
                        Actualizarsaldofondeo(idcanal.ToString(), total.ToString(), "Proceso", "H2H - Lote: " + lote);
                        ActualizarEstadoEncabezado(lote, "1");
                        InsertarEstadoDetallesinsec(lote, "70", "Proceso", "Validacion saldos del lote ok " + lote);
                        OleDbDataAdapter daCanales = new OleDbDataAdapter(query, conn);
                        DataSet dsCanales = new DataSet();
                        daCanales.Fill(dsCanales);
                        conn.Close();
                        resul += EscribirArchivoLoteBO(lote, idcanal);
                        if (resul.Contains("Error"))
                        {
                            daCanales.Dispose();
                            da.Dispose();
                            InsertarEstadoDetallesinsec(lote, "71", "Proceso", "Falló Validacion saldos del lote " + lote);
                            resul += "Error ValidarSaldos - lote " + lote;
                        }
                        else
                        {
                            da.Dispose();
                            daCanales.Dispose();
                            resul += "ok saldos " + resul.ToString();
                        }
                    }
                    else
                    {
                        querysal += "insert into h2hLoteDetalleEstado (LoteR027CAR, SecuenciaR027SEC, IdEstado, Fecha, Usuario, Observacion)";
                        querysal += " values ('" + lote + "',(select min(SecuenciaR027SEC) FROM h2hLoteDetalle  where LoteR027CAR = '" + lote + "'),'71',getdate(),'Proceso','El Lote " + lote + " canal de pago  " + idcanal;
                        querysal += " no tiene saldo disponible en banco');";
                        querysal += "update h2hLoteDetalle set estadoactualH2h = '71',fechaestado = getdate()";
                        querysal += " where LoteR027CAR = '" + lote + "' ";
                        querysal += " and IdCanalPago = '" + idcanal + "' and EstadoActualH2h = '50'";
                        EjecutarQuery(querysal);
                        ActualizarEstadoEncabezado(lote, "5");
                        Enviar_Correo("LuisaFCC@idea.gov.co,JhonRM@idea.gov.co,DianaTL@idea.gov.co", "Validación Saldos H2H", "<img src='http://ideanet/img/alerta.gif' width='60' height='60'><br>El Lote " + lote + " canal de pago  " + idcanal + " no tiene saldo disponible en banco.  Por favor revisar ");
                        da.Dispose();
                        resul += "error saldos";
                    }
                    i++;
                }
            }
            return resul;

        }

        [WebMethod]
        public string EscribirArchivoLoteBO(string lote, string canal)
        {
            string respuesta = "";
            string destino = "";
            string año = DateTime.Now.ToString("yy");
            string mes = DateTime.Now.Month.ToString("d2");
            string dia = DateTime.Now.Day.ToString("d2");
            string inputFile = "";
            string nomarch = "";
            string outputFile = "";
            if (canal == "51" | canal == "56" | canal == "48")
            {
                string query;
                string sqltran;
                int sec = 0;
                string sectran;
                sqltran = "select isnull(max(id),0) from h2hTransaccion where lote = '" + lote + "' and CanalPago = '" + canal + "';";

                conn.ConnectionString = cadena_consql;
                OleDbDataAdapter datran = new OleDbDataAdapter(sqltran, conn);
                DataSet dstran = new DataSet();
                datran.Fill(dstran);

                string sqlsec = "Select secuenciaplano from h2hCanalDePago where idcanaldepago = '" + canal + "' and fechasecuencia = '" + DateTime.Today.ToString("yyyy-MM-dd") + "'";
                OleDbDataAdapter dasec = new OleDbDataAdapter(sqlsec, conn);
                DataSet dssec = new DataSet();
                dasec.Fill(dssec);
                string q1;
                if (dssec.Tables[0].Rows.Count > 0)
                {
                    sec = Convert.ToInt32(dssec.Tables[0].Rows[0][0].ToString()) + 1;
                    q1 = "update h2hCanalDePago set secuenciaplano = " + sec + " where idcanaldepago = '" + canal + "' and fechasecuencia = '" + DateTime.Today.ToString("yyyy-MM-dd") + "'";
                    EjecutarQuery(q1);
                }
                else
                {
                    sec = 1;
                    q1 = "update h2hCanalDePago set secuenciaplano = " + sec + ",fechasecuencia = '" + DateTime.Today.ToString("yyyy-MM-dd") + "' where idcanaldepago = '" + canal + "'";
                    EjecutarQuery(q1);
                }
                //Convert.ToInt32(

                sectran = (Convert.ToInt32(dstran.Tables[0].Rows[0][0]) + 1).ToString();


                if (canal == "51")
                {
                    destino = lote + "-" + canal + "-" + sectran + ".txt.pgp";
                    inputFile = "f:/lotes/" + lote + "-" + canal + "-" + sectran + ".txt";
                    nomarch = lote + "-" + canal + "-" + sectran + ".txt";
                    outputFile = "f:/lotesEncript/" + lote + "-" + canal + "-" + sectran + ".txt.pgp";
                }
                else
                {
                    if (canal == "56")
                    {
                        string sectext = "";
                        if (sec > 99)
                        {
                            sectext = sec.ToString();
                        }
                        else
                        {
                            if (sec > 9 & sec < 100)
                            {
                                sectext = "0" + sec.ToString();
                            }
                            else
                            {
                                sectext = "00" + sec.ToString();
                            }
                        }
                        destino = "Pagos_8909801792_" + mes + dia + año + "_" + sectext + ".txt.pgp";
                        inputFile = "f:/lotes/Pagos_8909801792_" + mes + dia + año + "_" + sectext + ".txt";
                        nomarch = "Pagos_8909801792_" + mes + dia + año + "_" + sectext + ".txt";
                        outputFile = "f:/lotesEncript/Pagos_8909801792_" + mes + dia + año + "_" + sectext + ".txt.pgp";

                    }
                    else
                    {
                        if (canal == "48")
                        {   //falta configurar DAVIVIENDA
                            destino = lote + "-" + canal + "-" + sectran + ".txt.pgp";
                            inputFile = "f:/lotes/" + lote + "-" + canal + "-" + sectran + ".txt";
                            nomarch = lote + "-" + canal + "-" + sectran + ".txt";
                            outputFile = "f:/lotesEncript/" + lote + "-" + canal + "-" + sectran + ".txt.pgp";
                        }
                    }

                }

                query = "insert into h2hTransaccion (Lote,CanalPago,Id,NombreArchivo,FechaEnvio,Estado)";
                query += " Values ('" + lote + "','" + canal + "','" + sectran + "','" + nomarch + "',getdate(),1)";

                EjecutarQuery(query);

                query = "SELECT 1";

                conn.ConnectionString = cadena_consql;
                query = "select * from h2hLoteDetalle where LoteR027CAR = '" + lote + "' and estadoactualh2h = '70'";
                OleDbDataAdapter dacont = new OleDbDataAdapter(query, conn);
                DataSet dscont = new DataSet();
                dacont.Fill(dscont);
                if (dscont.Tables[0].Rows.Count > 0)
                {

                    query = "SELECT 1";

                    //BANCOLOMBIA
                    if (canal == "51")
                    {   // don digito '000008909801792'
                        query = "select distinct '1' + '000000890980179' + 'I' + REPLICATE(' ', 15) + '220' + 'TRANSFEREN'";
                        query += "+ CONVERT(varchar(4), year(getdate())) +";
                        query += "(select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), month(getdate())))))";
                        query += "+ CONVERT(varchar(2), month(getdate())))+";
                        query += "(select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), day(getdate())))))";
                        query += "+ CONVERT(varchar(2), day(getdate())))";
                        query += "+ (select REPLICATE('0', 2 - LEN(CONVERT(varchar(2), " + sec + ")))) ";
                        query += "+ convert(varchar(2), " + sec + ")";
                        query += " + CONVERT(varchar(4), year(getdate())) +";
                        query += " (select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), month(getdate())))))";
                        query += " + CONVERT(varchar(2), month(getdate())))+";
                        query += "  (select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), day(getdate())))))";
                        query += "  + CONVERT(varchar(2), day(getdate())))";
                        query += "  + (select REPLICATE('0', 6 - LEN(CONVERT(VARCHAR(6), (select COUNT(1) from h2hLoteDetalle ";
                        query += "  where LoteR027CAR = '" + lote + "' and IdCanalPago = 51 and EstadoActualH2h = 70))))) ";
                        query += " + CONVERT(VARCHAR(6), (select COUNT(1) from h2hLoteDetalle where LoteR027CAR = '" + lote + "' ";
                        query += " and IdCanalPago = 51 and EstadoActualH2h = 70))";
                        query += " + REPLICATE('0', 17)";
                        query += " + (select REPLICATE('0', 15 - LEN(CONVERT(varchar(15), (select sum(ValorR027VAL) from h2hLoteDetalle ";
                        query += " where LoteR027CAR = '" + lote + "' and IdCanalPago = 51 and EstadoActualH2h = 70))))";
                        query += "  + CONVERT(varchar(15), (select sum(ValorR027VAL) from h2hLoteDetalle  ";
                        query += "    where LoteR027CAR = '" + lote + "' and IdCanalPago = 51 and EstadoActualH2h = 70))) +'00' +NroCuenta + 'S' + REPLICATE(' ', 149)";
                        query += "  from h2hLoteEncabezado, h2hLoteDetalle, h2hCanalDePago";
                        query += "  where LoteR026CAR = '" + lote + "'";
                        query += "  and LoteR027CAR = LoteR026CAR";
                        query += "  and IdCanalDePago = idcanalpago";
                        query += "  AND IdCanalPago = '" + canal + "'";

                        query += " union ";

                        query += " select '6'";
                        query += " + SUBSTRING(NroIdentTerceroR027IDT, 1, 16)";
                        query += " + (select REPLICATE(' ', 15 - LEN(SUBSTRING(NroIdentTerceroR027IDT, 1, 15))))";
                        query += " + TRIM(SUBSTRING(NomTerceroR027NOM, 1, 30))";
                        query += " + (select REPLICATE(' ', 30 - LEN(TRIM(SUBSTRING(NomTerceroR027NOM, 1, 30)))))";
                        query += " + (REPLICATE('0', 9 - LEN(CodigoBancolombia))) + CodigoBancolombia";
                        query += " + CtaDEstinoR027PDE";
                        query += " + (select REPLICATE(' ', 17 - LEN(SUBSTRING(CtaDEstinoR027PDE, 1, 17))))";
                        query += " + ' ' + iif(TipoProdDestinoR027TPD = 1, '27', '37')";
                        query += " + (select REPLICATE('0', 15 - LEN(CONVERT(varchar(15), ValorR027VAL))))";
                        query += " + CONVERT(varchar(15), ValorR027VAL)+'00'";
                        query += " + CONVERT(varchar(4), year(getdate())) ";
                        query += " + (select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), month(getdate())))))";
                        query += " + CONVERT(varchar(2), month(getdate())))";
                        query += " + (select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), day(getdate())))))";
                        query += " + CONVERT(varchar(2), day(getdate())))";
                        // cambiamos referencia en blanco por la SecuenciaR027SEC de lotedetalle
                        //query += " + replicate(' ', 21)";
                        query += " + replicate(' ',21-len(CONVERT(varchar,SecuenciaR027SEC))) + convert(varchar,SecuenciaR027SEC)";
                        //fin cambio
                        query += " + ' ' + replicate('0', 5) + replicate(' ', 15) + replicate(' ', 80) + replicate(' ', 15) + replicate(' ', 27)";
                        query += " from h2hLoteEncabezado, h2hLoteDetalle, h2hCanalDePago<, h2hTipoBanco>";
                        query += " where LoteR026CAR = '" + lote + "'";
                        query += " and LoteR027CAR = LoteR026CAR";
                        query += " and IdCanalDePago = idcanalpago";
                        query += " and BancoDestinoR027BDE = IdBancoS26CBC";
                        query += " AND IdCanalPago = '" + canal + "'";
                        query += " AND EstadoActualH2h = '70'";
                    }
                    //ITAU
                    else
                    {
                        if (canal == "56")
                        {
                            query = "select '1' + ";
                            query += " REPLICATE('0',5-LEN(RTRIM(CONVERT(varchar(5),ROW_NUMBER() OVER (ORDER BY SecuenciaR027SEC)))))";
                            query += " + CONVERT(varchar(5), ROW_NUMBER() OVER(ORDER BY SecuenciaR027SEC))";
                            query += " + (REPLICATE('0', 2 - LEN(CONVERT(varchar(2), month(getdate()))))";
                            query += " + CONVERT(varchar(2), month(getdate())))";
                            query += " + (REPLICATE('0', 2 - LEN(CONVERT(varchar(2), day(getdate()))))";
                            query += " + CONVERT(varchar(2), day(getdate())))";
                            query += " + CONVERT(varchar(2), RIGHT(YEAR(GETDATE()), 2))";
                            query += " + iif(TipoIdentTerceroR027TIT = 3, '03', '01')";
                            query += " + CONVERT(varchar(15), NroIdentTerceroR027IDT)";
                            query += " + (REPLICATE(' ', 15 - LEN(RTRIM(CONVERT(varchar(15), NroIdentTerceroR027IDT))))) ";
                            query += " + SUBSTRING(trim(NomTerceroR027NOM), 0, 21) ";
                            query += " + (replicate(' ', 22 - len(SUBSTRING(trim(NomTerceroR027NOM), 0, 21))))";
                            query += " + 'N'";
                            query += " + '   '";
                            query += " + isnull((REPLICATE('0', 3 - LEN(substring(h2hTipoBanco.Codigo, 1, 3)))), '') ";
                            query += " + substring(h2hTipoBanco.Codigo, 1, 3)";
                            query += " + Iif(TipoProdDestinoR027TPD = 1, 'CTE', 'AHO')";
                            query += " + TRIM(CtaDEstinoR027PDE)";
                            query += " + (REPLICATE(' ', 17 - LEN(SUBSTRING(TRIM(CtaDEstinoR027PDE), 0, 16))))";
                            query += " + 'CR'";
                            query += " + (REPLICATE('0', 12 - LEN(CONVERT(varchar(12), ValorR027VAL))))";
                            query += " + CONVERT(varchar(12), ValorR027VAL) + '00'";
                            query += " + LoteR027CAR + '-' + convert(varchar(2), SecuenciaR027SEC) ";
                            query += " + REPLICATE(' ', 9 - LEN(convert(varchar(2), SecuenciaR027SEC)))";
                            query += " + Referencia2R027RF2 + REPLICATE(' ', 80 - LEN(convert(varchar(80), Referencia2R027RF2)))";
                            query += " + '1'+replicate(' ', 99)";
                            query += " + replicate(' ', 28)";
                            query += " + replicate('0', 14)";
                            query += " + replicate(' ', 53)";
                            query += " + '03' + '8909801792     ' + 'AHO'";
                            query += " + CONVERT(varchar(17), NroCuenta)";
                            query += " + REPLICATE(' ', 17 - LEN(RTRIM(CONVERT(varchar(17), NroCuenta))))";
                            query += " from h2hLoteEncabezado, h2hLoteDetalle, h2hCanalDePago, h2hTipoBanco";
                            query += " where LoteR026CAR = '" + lote + "'";
                            query += " and LoteR027CAR = LoteR026CAR";
                            query += " and IdCanalDePago = idcanalpago";
                            query += " and BancoDestinoR027BDE = IdBancoS26CBC";
                            query += " AND IdCanalPago = '" + canal + "'";
                            query += " AND EstadoActualH2h = '70'";
                        }
                        else
                        {
                            if (canal == "48")
                            {   //prueba con BT00012597
                                //validar la siguiente linea, cual es la cuenta del  IDEA
                                //query = "select 'RC0000008909801792PROHPROH0550037800039283CA000051' +";
                                query = "select 'RC0000008909801792PROHPROH0000266000002888CA000051' +";
                                query += " REPLICATE('0', 16 - LEN(CONVERT(varchar(16), (select sum(ValorR027VAL) from h2hLoteDetalle";
                                query += " where LoteR027CAR = '" + lote + "' and IdCanalPago =  '" + canal + "' and EstadoActualH2h = 70))))+";
                                query += " CONVERT(varchar(16), (select sum(ValorR027VAL) from h2hLoteDetalle";
                                query += " where LoteR027CAR = '" + lote + "' and IdCanalPago =  '" + canal + "' and EstadoActualH2h = 70))+'00' +";
                                query += " REPLICATE('0', 6 - LEN(CONVERT(VARCHAR(6), (select COUNT(1) from h2hLoteDetalle";
                                query += " where LoteR027CAR = '" + lote + "' and IdCanalPago = '" + canal + "' and EstadoActualH2h = 70)))) ";
                                query += " + CONVERT(VARCHAR(6), (select COUNT(1) from h2hLoteDetalle where LoteR027CAR = '" + lote + "'";
                                query += " and IdCanalPago = '" + canal + "' and EstadoActualH2h = 70))";
                                query += " + CONVERT(varchar(4), year(getdate())) +";
                                query += " (select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), month(getdate())))))";
                                query += " + CONVERT(varchar(2), month(getdate())))+";
                                query += " (select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), day(getdate())))))";
                                query += " + CONVERT(varchar(2), day(getdate())))";
                                query += " + REPLICATE('0', 2 - LEN(CONVERT(varchar(2), DATENAME(HOUR, GETDATE())))) + DATENAME(HOUR, GETDATE()) +";
                                query += " REPLICATE('0', 2 - LEN(CONVERT(varchar(2), DATENAME(MINUTE, GETDATE())))) + DATENAME(MINUTE, GETDATE()) +";
                                query += " REPLICATE('0', 2 - LEN(CONVERT(varchar(2), DATENAME(SECOND, GETDATE())))) + DATENAME(SECOND, GETDATE()) +";
                                query += " '00009999000000000000000001' + replicate('0', 56)";
                                //+ replicate(' ', 80)";
                                query += " from h2hLoteEncabezado, h2hLoteDetalle";
                                query += " where LoteR026CAR = '" + lote + "'";
                                query += " and LoteR027CAR = LoteR026CAR";
                                query += " AND IdCanalPago = '" + canal + "'";

                                query += " union";

                                query += "  select 'TR' ";
                                query += " + (select REPLICATE('0', 16 - LEN(SUBSTRING(NroIdentTerceroR027IDT, 1, 16))))+SUBSTRING(NroIdentTerceroR027IDT, 1, 16)";
                                query += " + replicate('0', 16 - len(CONVERT(varchar, SecuenciaR027SEC))) + convert(varchar, SecuenciaR027SEC)";
                                query += " + replicate('0', 16 - len(CtaDEstinoR027PDE))";
                                query += " + CtaDEstinoR027PDE";
                                query += " + iif(TipoProdDestinoR027TPD = 3, 'CA', 'CC') + ";
                                //cambiar por banco destino
                                query += "REPLICATE('0',6 - LEN(CODIGO)) + CODIGO +";
                                // cmambiar el 00051
                                query += " replicate('0', 16 - len(convert(varchar, ValorR027VAL)))";
                                query += " + convert(varchar, ValorR027VAL) + '00' + '000000' + iif(TipoIdentTerceroR027TIT = 3, '01', '02') + '1' + '9999' + replicate('0', 81)";
                                query += " from h2hLoteEncabezado, h2hLoteDetalle, h2hTipoBanco";
                                query += " where LoteR026CAR = '" + lote + "'";
                                query += " and LoteR027CAR = LoteR026CAR and BancoDestinoR027BDE = IdBancoS26CBC";
                                query += " AND IdCanalPago = '" + canal + "'";
                                query += " AND EstadoActualH2h = '70'";


                            }
                            else
                            {
                                //BANCO DE OCCIDENTE
                                if (canal == "55")
                                {
                                    query = "select distinct '10000' + CONVERT(varchar(4), year(getdate())) +";
                                    query += " (select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), month(getdate())))))";
                                    query += " + CONVERT(varchar(2), month(getdate())))+";
                                    query += " (select REPLICATE('0', 2 - LEN(RTRIM(CONVERT(varchar(2), day(getdate())))))";
                                    query += " + CONVERT(varchar(2), day(getdate())))+";
                                    query += " (select REPLICATE('0', 4 - LEN(RTRIM(CONVERT(varchar(4), CantTransaccionesR026CTD))))";
                                    query += " + CONVERT(varchar(4), CantTransaccionesR026CTD))+";
                                    query += " (select REPLICATE('0', 16 - LEN(RTRIM(CONVERT(varchar(16), sum(ValorR027VAL)))))";
                                    query += " + CONVERT(varchar(16), sum(ValorR027VAL)) + '00'";
                                    query += " from h2hLoteDetalle where LoteR027CAR = LoteR026CAR and idcanalpago = idcanalpago)+";
                                    query += " (select REPLICATE('0', 16 - LEN(RTRIM(CONVERT(varchar(16), NroCuenta))))";
                                    query += " + CONVERT(varchar(16), NroCuenta)";
                                    query += " from h2hCanalDePago where IdCanalDePago = idcanalpago)+REPLICATE('0', 148)";
                                    query += " from h2hLoteEncabezado, h2hLoteDetalle";
                                    query += " where LoteR026CAR = '" + lote + "'";
                                    query += " and LoteR027CAR = LoteR026CAR and IdCanalPago = '" + canal + "' AND EstadoActualH2h = '70'";
                                    query += "  union";
                                    query += " select '2' + (select REPLICATE('0', 4 - LEN(RTRIM(CONVERT(varchar(4), SecuenciaR027SEC))))";
                                    query += " + CONVERT(varchar(4), SecuenciaR027SEC))+";
                                    query += " (select REPLICATE('0', 16 - LEN(RTRIM(CONVERT(varchar(16), NroCuenta)))) + CONVERT(varchar(16), NroCuenta)";
                                    query += " from h2hCanalDePago where IdCanalDePago = idcanalpago)";
                                    query += " + SUBSTRING(NomTerceroR027NOM, 1, 30) + (replicate(' ', 30 - len(SUBSTRING(NomTerceroR027NOM, 1, 30))))";
                                    query += " + (select REPLICATE('0', 10 - LEN(RTRIM(CONVERT(varchar(10), NroIdentTerceroR027IDT))))) ";
                                    query += " + CONVERT(varchar(10), NroIdentTerceroR027IDT) + CONVERT(varchar(1), DigChequeoTerceroR027DGT) + (REPLICATE('0', 4 - LEN(Codigo))) + Codigo";
                                    query += " + CONVERT(varchar(4), year(getdate())) +";
                                    query += " (select REPLICATE('0', 2 - LEN(CONVERT(varchar(2), month(getdate()))))";
                                    query += " + CONVERT(varchar(2), month(getdate())))+";
                                    query += " (select REPLICATE('0', 2 - LEN(CONVERT(varchar(2), day(getdate()))))";
                                    query += " + CONVERT(varchar(2), day(getdate())))+'2'";
                                    query += " + (select REPLICATE('0', 13 - LEN((CONVERT(varchar(13), ValorR027VAL))))) ";
                                    query += " + CONVERT(varchar(13), ValorR027VAL) + '00' +";
                                    query += " + convert(varchar(16), CONVERT(numeric(16, 0), CtaDEstinoR027PDE))";
                                    query += " + (select REPLICATE(' ', 16 - LEN((CONVERT(varchar(16), CONVERT(numeric(16, 0), CtaDEstinoR027PDE))))))";
                                    // aqui se pasaba la ctaorigen como comprobante, se cambia por ls secuencia
                                    //query += " + (select REPLICATE(' ', 12 - LEN((CONVERT(varchar(12), CONVERT(numeric(16, 0), CtaOrigenR027POR))))))";
                                    //query += " + convert(varchar(12), CONVERT(numeric(16, 0), CtaOrigenR027POR))";

                                    query += " + (select REPLICATE('0', 12 - LEN(RTRIM(CONVERT(varchar(4), SecuenciaR027SEC))))";
                                    query += " + CONVERT(varchar(4), SecuenciaR027SEC))";

                                    //query += " + convert(varchar(1), TipoProdDestinoR027TPD)";
                                    query += " + (case TipoProdDestinoR027TPD when '1' then 'C' else 'A' end)";
                                    query += " + Referencia2R027RF2 + (replicate(' ', 80 - len(Referencia2R027RF2)))";
                                    query += " from h2hLoteDetalle, h2hLoteEncabezado,h2hTipoBanco";
                                    query += " where LoteR026CAR = '" + lote + "'";
                                    query += " and LoteR027CAR = LoteR026CAR and IdCanalPago = '" + canal + "'";
                                    query += " and BancoDestinoR027BDE = IdBancoS26CBC AND EstadoActualH2h = '70'";
                                    query += " union";
                                    query += " select '39999'";
                                    query += " + replicate('0', 4 - LEN(RTRIM(CONVERT(varchar(4), (select count(1) from h2hLoteDetalle where LoteR027CAR = '" + lote + "')))))";
                                    query += " + (CONVERT(varchar(4), (select count(1) from h2hLoteDetalle where LoteR027CAR = '" + lote + "')))+";
                                    query += " (select REPLICATE('0', 16 - LEN(RTRIM(CONVERT(varchar(16), sum(ValorR027VAL)))))";
                                    query += " + CONVERT(varchar(16), sum(ValorR027VAL)) + '00')";
                                    query += " + replicate(0, 172)";
                                    query += " from h2hLoteDetalle where LoteR027CAR = '" + lote + "' and IdCanalPago = '" + canal + "' AND EstadoActualH2h = '70';";
                                }

                            }
                        }
                    }
                    OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
                    DataSet ds = new DataSet();
                    da.Fill(ds);
                    //Escribir_log(query);
                    if (ds.Tables[0].Rows.Count > 0)
                    {
                        using (StreamWriter writer = new StreamWriter(inputFile))
                            foreach (DataRow x in ds.Tables[0].Rows)
                            {
                                //texto = x[0].ToString();
                                writer.WriteLine(x[0].ToString());
                                //Escribir_log(x[0].ToString());

                            }
                        conn.Close();
                        // asi estaba antes
                        // no funcionó
                        // Pgp.EncryptFile(pathenc, inputFile, "E:/LLAVES/publicKey" + canal + ".asc", true, true);
                        try
                        {
                            CifradoPGP.EncryptFile(inputFile, outputFile, "f:/LLAVES/publicKey" + canal + ".asc", "f:/llaves/IDEA-sec.asc", "L&!8KGBBu071");
                        }
                        catch (Exception ex)
                        {
                            Enviar_Correo("hectorvs@idea.gov.co", "error encripcion pruebas", "error" + ex.Message + " - " + ex.ToString());
                        }

                        query = "update h2hLoteDetalle set EstadoActualH2h = '80',fechaestado = getdate(), idtransaccion =  '" + sectran + "'";
                        query += " where LoteR027CAR = '" + lote + "' and IdCanalPago = '" + canal + "' AND EstadoActualH2h = '70'";
                        EjecutarQuery(query);
                        query = "update h2hTransaccion set Estado = '2' where Lote = '" + lote + "' and CanalPago = '" + canal + "' AND id = '" + sectran + "'";
                        EjecutarQuery(query);
                        query = "update h2hLoteEncabezado set estado = '8' where LoteR026CAR = '" + lote + "';";
                        EjecutarQuery(query);
                        InsertarEstadoDetallesinsec(lote, "80", "Proceso", "Se genera archivo plano, idtransaccion = " + sectran);
                        ds.Dispose();
                        if (canal == "51")
                        {
                            return "no envia";
                            //respuesta = EnviarArchivoBanco(outputFile, destino, canal, lote, sectran);
                        }
                        if (canal == "56" || canal == "48")
                        {
                            respuesta = EnviarArchivoBancoDirecto(outputFile, destino, canal, lote, sectran);
                        }
                        //respuesta = outputFile + " - " + destino + " - " + canal + " - " + lote + " - " + sectran;
                    }
                }
                else
                {
                    respuesta = "Sin datos para generar plano";
                }
                dacont.Dispose();
                datran.Dispose();
                dssec.Dispose();
            }
            return respuesta;
        }


        [WebMethod]
        public string EnviarArchivoBancoDirecto(string origen, string destino, string canal, string lote, string sectran)
        {
            string query = "Select IdCanalDePago,Host,Puerto,Usuario,Clave,RutaBase,RutaEntrega,RutaRespuesta,RutaAcuce,Cifrado,";
            query += " LlavePublica,LlavePrivada,SecuenciaPlano from h2hCanalDePago where idcanaldepago = '" + canal + "';";
            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            string SftpHost = ds.Tables[0].Rows[0][1].ToString();
            int SftpPort = Convert.ToInt32(ds.Tables[0].Rows[0][2].ToString());
            string SftpUser = ds.Tables[0].Rows[0][3].ToString();
            string SftpPassword = ds.Tables[0].Rows[0][4].ToString();
            string entrega = "/" + ds.Tables[0].Rows[0][6].ToString() + "/";

            string LocalFilePath = origen;
            string RemoteFilePath = entrega + destino;
            //Escribir_log("archivo encriptado " + LocalFilePath);

            string resp = "";
            //return "origen " + origen + " destino " + destino + " SftpHost " + SftpHost + " SftpPort " + SftpPort.ToString() + " SftpUser " + SftpUser + " SftpPassword " + SftpPassword + " entrega " + entrega;

            if (!System.IO.File.Exists(LocalFilePath))
                return "Archivo no encontrado.";

            using (var sftp = new SftpClient(SftpHost, SftpPort, SftpUser, SftpPassword))
            {
                try
                {
                    sftp.Connect();
                    using (var fileStream = System.IO.File.OpenRead(LocalFilePath))
                    {
                        sftp.UploadFile(fileStream, RemoteFilePath, (o) =>
                        {
                            resp = o.ToString();
                        });

                    }

                    sftp.Disconnect();
                    query = "update h2hlotedetalle set estadoactualh2h = '90', fechaestado = getdate(),idtransaccion =  '" + sectran + "'";
                    query += " where loter027car = '" + lote + "' and idcanalpago = '" + canal + "' and estadoactualh2h = '80'";
                    EjecutarQuery(query);
                    InsertarEstadoDetalle(lote, "1", "90", "proceso", "se envia plano al banco, idtransaccion = " + sectran);
                    query = "update h2hTransaccion set Estado = '3' ";
                    query += " where Lote = '" + lote + "' and CanalPago = '";
                    query += canal + "' AND id = '" + sectran + "'";
                    EjecutarQuery(query);

                    return "ok envio banco";
                }
                catch (Exception ex)
                {
                    return "Error enviar archivo banco: " + ex.Message + " - " + ex.ToString() + " ************" + resp;
                }
            }

        }


        [WebMethod]
        public string EnviarArchivoBanco(string origen, string destino, string canal, string lote, string sectran)
        {
            return "NO entra a enviar archivo";

            //string query = "Select IdCanalDePago,Host,Puerto,Usuario,Clave,RutaBase,RutaEntrega,RutaRespuesta,RutaAcuce,Cifrado,";
            //query += " LlavePublica,LlavePrivada,SecuenciaPlano from h2hCanalDePago where idcanaldepago = '" + canal + "';";
            //conn.ConnectionString = cadena_consql;
            //OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            //DataSet ds = new DataSet();
            //da.Fill(ds);
            //string SftpHost = ds.Tables[0].Rows[0][1].ToString();
            //int SftpPort = Convert.ToInt32(ds.Tables[0].Rows[0][2].ToString());
            //string SftpUser = ds.Tables[0].Rows[0][3].ToString();
            //string SftpPassword = ds.Tables[0].Rows[0][4].ToString();
            //string entrega = "/" + ds.Tables[0].Rows[0][6].ToString() + "/";

            ////ftp pruebas en IDEA
            ////string SftpHost = "172.16.0.18";
            ////int SftpPort = 22;
            ////string SftpUser = "sftp.Pruebah2h";
            ////string SftpPassword = "Fomento2025*";

            //// DATOS FTP PRUEBAS OCCIDENTE
            ////string SftpHost = "certsftp.allianceenterprise.com";
            ////int SftpPort = 991;
            ////string SftpUser = "IDEACOBB_OCCICOBC";
            ////string SftpPassword = "esxLZs3:";
            //string LocalFilePath = origen;
            //string RemoteFilePath = entrega + destino;
            //string resp = "";
            ////return "origen " + origen + " destino " + destino + " SftpHost " + SftpHost + " SftpPort " + SftpPort.ToString() + " SftpUser " + SftpUser + " SftpPassword " + SftpPassword + " entrega " + entrega;

            //if (!System.IO.File.Exists(LocalFilePath))
            //    return "Archivo no encontrado.";

            //var archivo = new
            //{
            //    Origen = LocalFilePath,
            //    Destino = destino,
            //    Canal = canal,
            //    Lote = lote,
            //    Secuencia = sectran,
            //    Host = SftpHost,
            //    Puerto = SftpPort,
            //    Usuario = SftpUser,
            //    Password = SftpPassword,
            //    Entrega = entrega
            //};

            //var json = Newtonsoft.Json.JsonConvert.SerializeObject(archivo);
            //var content = new StringContent(json, Encoding.UTF8, "application/json");
            //using (var httpClient = new HttpClient())
            //{
            //    try
            //    {
            //        var resultado = httpClient
            //            .PostAsync("http://ideanet:5140/api/filetransfer/enqueue", content)
            //            .Result;

            //        if (resultado.IsSuccessStatusCode)
            //        {

            //            query = "update h2hLoteDetalle set EstadoActualH2h = '89', fechaestado = getdate(),idtransaccion =  '" + sectran + "'";
            //            query += " where LoteR027CAR = '" + lote + "' and IdCanalPago = '" + canal + "' AND EstadoActualH2h = '80'";
            //            EjecutarQuery(query);
            //            InsertarEstadoDetallesinsec(lote, "89", "Proceso", "Plano Encolado, pendiente envio, idtransaccion = " + sectran);



            //            da.Dispose();
            //            return "Enviado a la cola correctamente";
            //        }
            //        else
            //        {
            //            //return $"Error al enviar: {resultado.StatusCode}";
            //            da.Dispose();
            //            return $"Error al enviar: {resultado.StatusCode}";
            //        }
            //    }
            //    catch (Exception ex)
            //    {
            //        da.Dispose();
            //        return "Error enviar archivo banco: " + ex.Message + " - " + ex.ToString() + " ************" + resp;
            //    }

            //}


        }

        [WebMethod]
        public DataSet InformeDiarioLotes(string fechadesde, string fechahasta)

        {
            string query;

            query = " select distinct LoteR026CAR lote,NroIdentR026NID IdCliente,DigChequeoR026DIG digito,UPPER(Nombre_cliente) NombreCliente,ee.estado EstadoLote,";
            query += " CantTransaccionesR026CTD CantidadTransacciones, ValorTotalR026VTO ValorTotalLote, convert(numeric(18,0), tr.MontoTotal) AS MontoTransaccion, FechaCargueR026FEC FechaCargue, tr.IdTransaccion AS Transaccion,";
            query += " d.SecuenciaR027SEC Secuencia, d.IdTransaccion CodTransa, d.BancoDestinoR027BDE CodBancoDestino, cp.NombreCanal, cp.NroCuenta, cp.cuentaDebito, cp.cuentaCredito, cp.IdCanalDePago AS Codigo_Banco, cp.banco ,";
            query += " convert(numeric(18,0),d.CtaOrigenR027POR) CuentaOrigen,";
            query += " convert(numeric(18,0),d.CtaDEstinoR027PDE) CuentaDestino,NroIdentTerceroR027IDT IdTercero,";
            query += " DigChequeoTerceroR027DGT DigitoTercero,  NomTerceroR027NOM NombreTercero,";
            query += " d.ValorR027VAL, d.EstadoActualH2h, te.Estado, CASE WHEN TipoIdentR026TID = 3 THEN 'NIT' ";
            query += " WHEN TipoIdentR026TID = 1 THEN 'Cédula' ELSE 'Otro' END AS 'Tipo_Cliente',fecha fechaestado";
            query += " from h2hLoteEncabezado E,h2hLoteDetalle d, h2hEstadosEncabezado ee,h2hCanalDePago cp, ";
            query += " h2hTipoEstadoLoteDetalle te, h2hTransaccion tr,h2hLoteDetalleEstado lde";
            query += " where e.LoteR026CAR = d.LoteR027CAR";
            query += " and e.Estado = ee.id";
            query += " and d.idcanalpago = cp.idcanaldepago";
            query += " and d.LoteR027CAR = lde.LoteR027CAR and lde.IdEstado = 1";
            query += " and fecha >= convert(date,'" + fechadesde + "', 103)";
            query += " and fecha  <= convert(varchar(8), '" + fechahasta + "', 103) + ' 23:59:59'";
            query += " and d.EstadoActualH2h = te.IdEstadoLoteDetalle";
            query += " and tr.Lote = e.LoteR026CAR";
            query += " and tr.Id = d.IdTransaccion";
            query += " order by fechaestado desc, lote, FechaCargue,IdCliente";
            conn.ConnectionString = cadena_consql;

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
            //  return "exito";
        }

        [WebMethod]
        public DataSet InformeListas(string fechadesde, string fechahasta)

        {
            string query;
            query = " select 'H2h' proceso,ld.NroIdentTerceroR027IDT,ld.DigChequeoTerceroR027DGT,ld.NomTerceroR027NOM,ld.LoteR027CAR,ld.SecuenciaR027SEC,";
            query += " fechaactualonu,fechaactualofac,fechaactualterr,fechaactualue,isnull(fechaonu, ' ') fechaonu,isnull(fechaofac, '') fechaofac,";
            query += " isnull(fechaterr, '') fechaterr,isnull(fechaue, '') fechaue, ";
            query += " lr.Fecha, lr.resulonu, lr.resulofac, lr.resulofacid, lr.resulterr, lr.resulue";
            query += " from h2hListaRestrictivas lr, h2hLoteDetalle ld";
            query += " where lr.IdLote = ld.LoteR027CAR";
            query += " and lr.IdLoteDetalle = ld.SecuenciaR027SEC";
            query += " and fecha >= convert(date, '" + fechadesde + "', 103)";
            query += " and fecha <= convert(datetime, '" + fechahasta + "' + ' 23:59:59', 103)";
            query += " order by fecha,idlote,idlotedetalle";
            conn.ConnectionString = cadena_consql;

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
            //  return "exito";
        }

        [WebMethod]
        public string DesencriptarBancoOccidente(string rutaarchivoentrada, string rutasalida)
        {


            DirectoryInfo folderInfo = new DirectoryInfo(rutasalida);
            Directory.SetCurrentDirectory(rutasalida);
            string passphrase = "L&!8KGBBu071";
            char[] passphraseChar = passphrase.ToCharArray();

            //string inputFileLocation = "D:/H2H/lotesEncript/ACK.07 Febrero Promotora Ferrocarril BOBT00012627N9009889111H133840.txt.pgp";
            string privateKeyLocation = "e:/H2H/Banco de Occidente/PrivateKey55.asc";
            //string privateKeyPassword = "L&!8KGBBu071";
            //string outputFile = "D:/H2H/decript/ACK.07 Febrero Promotora Ferrocarril BOBT00012627N9009889111H133840.txt";

            //PgpCore.PGP.Instance.decry
            //("D:/H2H/lotesEncript/prueba.pgp", "D:/H2H/lotesEncript/prueba.txt");
            try
            {

                Pgp.DecryptFile(rutaarchivoentrada, privateKeyLocation, passphraseChar, "");
                return "ok";
            }
            catch (Exception ex)
            {
                return "Error desencriptar occidente: " + ex.Message + " Error " + ex.ToString();
            }
        }

        [WebMethod]
        public string DesencriptarBancolombia(string rutaarchivoentrada, string rutasalida)
        {

            DirectoryInfo folderInfo = new DirectoryInfo(rutasalida);
            Directory.SetCurrentDirectory(rutasalida);
            string passphrase = "L&!8KGBBu071";
            char[] passphraseChar = passphrase.ToCharArray();
            string privateKeyLocation = "e:/h2h/bancolombia/IDEAQA_privada.asc";
            try
            {
                Pgp.DecryptFile(rutaarchivoentrada, privateKeyLocation, passphraseChar, rutasalida);
                return "ok";
            }
            catch (Exception ex)
            {
                return "Error desencriptar bancolombia: " + ex.Message + " Error " + ex.ToString();
            }
        }

        [WebMethod]
        public string DesencriptarBanco(string rutaarchivoentrada, string rutasalida)
        {

            DirectoryInfo folderInfo = new DirectoryInfo(rutasalida);
            Directory.SetCurrentDirectory(rutasalida);
            string passphrase = "L&!8KGBBu071";
            char[] passphraseChar = passphrase.ToCharArray();
            string privateKeyLocation = "f:/H2H/Bancolombia/IDEAQA_privada.asc";

            try
            {
                Pgp.DecryptFile(rutaarchivoentrada, privateKeyLocation, passphraseChar, rutasalida);
                return "ok ";
            }
            catch (Exception ex)
            {
                Enviar_Correo("hectorvs@idea.gov.co", "error desencriptar banco", "Error desencriptar: " + ex.Message + " Error " + ex.ToString());
                return "Error desencriptar: " + ex.Message + " Error " + ex.ToString();
            }
        }

        [WebMethod]
        public string ActualizarSaldosMulticash()
        {
            string query;
            int canalpago;
            string nrocuenta;
            double valor;
            DateTime fechamovimiento;
            int bandera = 0;


            DataTable table = new DataTable();
            DataRow dr = table.NewRow();
            conn.ConnectionString = cadena_consql;

            query = "select * from h2hCanalDePago where  (Estado = 1)";

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);

            if (ds.Tables[0].Rows.Count > 0)
            {
                foreach (DataRow x in ds.Tables[0].Rows)
                {
                    canalpago = int.Parse(x["IdCanalDePago"].ToString());
                    nrocuenta = x["NroCuenta"].ToString();
                    DataTable table2 = new DataTable();
                    DataRow dr2 = table2.NewRow();
                    conn.ConnectionString = cadena_ideabiprb;

                    query = "select TOP(1) Id, CUENTA_BANCARIA, FECHA_MOVIMIENTOS, SALDO_FINAL";
                    query += " from TES_ENCABEZADO_MULTICASH";
                    query += " where CUENTA_BANCARIA = '" + nrocuenta + "' order by ID desc";


                    OleDbDataAdapter da2 = new OleDbDataAdapter(query, conn);
                    DataSet ds2 = new DataSet();
                    da2.Fill(ds2);

                    if (ds2.Tables[0].Rows.Count > 0)
                    {
                        foreach (DataRow y in ds2.Tables[0].Rows)
                        {
                            valor = Math.Truncate(double.Parse(y["SALDO_FINAL"].ToString(), CultureInfo.InvariantCulture));
                            fechamovimiento = DateTime.ParseExact(y["FECHA_MOVIMIENTOS"].ToString(), "dd.MM.yy", CultureInfo.InvariantCulture);
                            string fechamovimientoFort = fechamovimiento.ToString("yyyy-MM-dd");

                            query = "update h2hCanalDePago";
                            query += " set SaldoCuenta = " + valor;
                            query += ", FechaMovimiento = '" + fechamovimientoFort;
                            query += "', FechaActualizacion = '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                            query += "' where IdCanalDePago =" + canalpago;

                            EjecutarQuery(query);

                            bandera = 1;
                        }
                    }
                }

            }
            if (bandera == 1)
            {
                da.Dispose();
                return "Saldos Actualizados";
            }
            else
            {
                da.Dispose();
                return "Error Actualizar saldo muticash";
            }

        }

        [WebMethod]
        [ValidateInput(false)]

        public string Cargar_Observaciones(String lote, String secuencia, String observacion, String fecha, String usuario, String estado)

        {
            string resultado = "";

            Context.Response.AddHeader("Access-Control-Allow-Origin", "*");

            try
            {
                string sql = "INSERT INTO h2hObservaListas VALUES('" + lote + "', " + secuencia + ", '" + observacion + "', '" + fecha + "', '" + usuario + "', " + estado + ")";
                EjecutarQuery(sql);

                if (estado != "1")
                {
                    string resulInsert = "";
                    string estadoDetalle;
                    if (estado == "2")
                    {
                        estadoDetalle = "50";
                        resulInsert = InsertDetalleLoteEstado(lote, secuencia, estadoDetalle, fecha, observacion, usuario);
                    }
                    else if (estado == "4")
                    {
                        estadoDetalle = "200";
                        resulInsert = ProcesadoOperaciones(lote, secuencia, estadoDetalle, fecha, observacion, usuario);
                    }
                    else
                    {
                        estadoDetalle = "101";
                        resulInsert = InsertDetalleLoteEstado(lote, secuencia, estadoDetalle, fecha, observacion, usuario);
                    }

                }
                resultado = "Observación registrada con Exito!!!";


            }
            catch (Exception ex)
            {
                resultado = "Error: " + ex.Message;
            }


            return resultado;
        }


        [WebMethod]
        [ValidateInput(false)]

        public string ProcesadoOperaciones(String lote, String secuencia, String estado, string fecha, string observacion, string usuario)
        // public string InsertDetalleLoteEstado(String lote, String secuencia, String estado, string fecha, string observacion, string usuario)
        {
            string resultado = "";
            string connectionString = ConfigurationManager.ConnectionStrings["MiConexionIdeaNet"].ConnectionString;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                Context.Response.AddHeader("Access-Control-Allow-Origin", "*");

                try
                {
                    string sql = "SELECT EstadoActualH2h FROM h2hLoteDetalle WHERE LoteR027CAR = '" + lote + "' AND SecuenciaR027SEC = " + secuencia;
                    connection.Open();
                    SqlCommand command = new SqlCommand(sql, connection);
                    SqlDataReader reader = command.ExecuteReader();

                    if (reader.Read()) // Verifica si hay resultados
                    {
                        resultado = reader["EstadoActualH2h"].ToString();
                        string sqlDos = "";
                        string sqlTres = "";
                        if (resultado == "402")
                        {
                            // -> Insertamos el LOG de estado del detalle procesado por Operaciones y actualizamos a estado 403 finalizado este detalle ya que fue rechazado por el Banco
                            sqlDos = "INSERT INTO h2hLoteDetalleEstado VALUES('" + lote + "', " + secuencia + ", " + estado + ", '" + fecha + "', '" + usuario + "', '" + observacion + "')";
                            sqlTres = "UPDATE h2hLoteDetalle SET EstadoActualH2h = 403,fechaestado = getdate() WHERE LoteR027CAR = '" + lote + "' AND SecuenciaR027SEC = " + secuencia + ";";
                        }
                        else
                        {
                            // -> Insertamos el LOG de estado del detalle procesado por Operaciones y actualizamos a estado 413 finalizado este detalle ya que fue rechazado por la Gerencia de Riesgos por ser verdadero positivo en listas restrictvas
                            sqlDos = "INSERT INTO h2hLoteDetalleEstado VALUES('" + lote + "', " + secuencia + ", " + estado + ", '" + fecha + "', '" + usuario + "', '" + observacion + "')";
                            sqlTres = "UPDATE h2hLoteDetalle SET EstadoActualH2h = 413,fechaestado = getdate() WHERE LoteR027CAR = '" + lote + "' AND SecuenciaR027SEC = " + secuencia + ";";
                        }

                        //return sqlDos;
                        EjecutarQuery(sqlDos);
                        EjecutarQuery(sqlTres);
                        //connection.Close();

                        //connection.Open();
                        //SqlCommand commandDos = new SqlCommand(sqlDos, connection);
                        //SqlDataReader readerDos = commandDos.ExecuteReader();
                        // -> Se invocá la función que valida si el lote completo está listo para enviar el comprobante al cliente

                        resultado = ValidarYActualzarEstadoFinalLote(lote, 51, 1); //acá se debe pasar por parametro el valor del canal y del Id de la transacción

                    }
                    else
                    {
                        resultado = "No se encontraron resultados.";
                    }
                    connection.Close();
                    //resultado = sql;


                }
                catch (Exception ex)
                {
                    connection.Close();
                    resultado = "Error es: " + ex.Message;
                }
            }

            return resultado;
        }

        [WebMethod]
        [ValidateInput(false)]

        public string InsertDetalleLoteEstado(String lote, String secuencia, String estado, string fecha, string observacion, string usuario)

        {
            string resultado = "";

            Context.Response.AddHeader("Access-Control-Allow-Origin", "*");

            try
            {
                string sql = "INSERT INTO h2hLoteDetalleEstado VALUES('" + lote + "', " + secuencia + ", " + estado + ", '" + fecha + "', '" + usuario + "', '" + observacion + "')";
                string sqlDos = "UPDATE h2hLoteDetalle SET EstadoActualH2h = " + estado + ",fechaestado = getdate() WHERE LoteR027CAR = '" + lote + "' AND SecuenciaR027SEC = " + secuencia + ";";

                EjecutarQuery(sql);
                EjecutarQuery(sqlDos);


                if (estado == "50")
                {
                    //string urlDuplicado = "http://webservices/ideanet.asmx/Validarduplicados?lote=" + lote;
                    resultado = ValidarSaldos(lote);
                }

                if (estado == "200")
                {
                    sqlDos = "UPDATE h2hLoteDetalle SET EstadoActualH2h = 403,fechaestado = getdate() WHERE LoteR027CAR = '" + lote + "' AND SecuenciaR027SEC = " + secuencia;
                    EjecutarQuery(sqlDos);
                    resultado = RespuestaSabanaBancolombiaRTAL(lote, 51, 1); //acá se debe pasar por parametro el valor del canal y del Id de la transacción
                }
                if (estado == "101")
                {
                    Enviar_Correo("IsabelVZ@idea.gov.co,MauricioGH@idea.gov.co,YanethTG@idea.gov.co", "Novedad en Lote H2H", "<img src='http://ideanet/img/alerta.gif' width='60' height='60'><br>El Lote " + lote + " presenta novedad en listas.  Por favor revisar ");
                }

                resultado = "Detalle actualizado con Exito!!!";
            }
            catch (Exception ex)
            {
                resultado = "Error Insrtar lote detalle: " + ex.Message;
            }



            return resultado;
        }

        [WebMethod]

        public DataSet Correoslote(string lote)
        {
            string query;
            //string correos = "";

            query = "select distinct C40NOM cliente,upper(X07NBR) || '<' || trim(X07EMA) || '@' || trim(X07EM1) || '.' || trim(X07EM2) || ";
            query += " (case trim(X07EM3) when '' then '' else '.' || trim(X07EM3) end)|| '>' correo";
            query += " from CLDPRD06.IDEINPROAS.siir026 lotes, CLDPRD06.IDEINPROAS.siis07 correos, CLDPRD06.IDEINPROAS.siic40p";
            query += " where R026CAR = '" + lote + "'";
            query += " and R026NID = X07NEM and R026NID = c40nid and X07EST = 1";

            conn.ConnectionString = cadena_as400;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);

            //if (ds.Tables[0].Rows.Count > 0)
            //{
            //    correos += ds.Tables[0].Rows[0][0];
            //    foreach (DataRow x in ds.Tables[0].Rows)
            //        {
            //            correos += x[0]+";";
            //        }
            //}
            da.Dispose();
            return ds;
        }


        [WebMethod]

        public DataSet ListaLotesFondeo()
        {
            string query;
            //string correos = "";

            query = "SELECT distinct(h2hLoteDetalle.LoteR027CAR) AS Lote, h2hLoteDetalle.SecuenciaR027SEC AS Secuencia, h2hLoteDetalle.IdCanalPago AS Canal, h2hCanalDePago.Banco AS Banco, h2hCanalDePago.SaldoCuenta AS Saldo, RTRIM(h2hLoteDetalle.NomTerceroR027NOM) AS Tercero, h2hLoteDetalle.NroIdentTerceroR027IDT AS NITTercero, h2hLoteDetalle.DigChequeoTerceroR027DGT AS DigitoVerificacionTercero, h2hLoteDetalle.ValorR027VAL AS ValorDetalle, RTRIM(h2hLoteEncabezado.Nombre_cliente) AS Cliente, h2hLoteEncabezado.NroIdentR026NID AS NITCliente, h2hLoteEncabezado.DigChequeoR026DIG as DigitoVerificacionCliente, h2hLoteEncabezado.ValorTotalR026VTO as ValorLote, h2hLoteEncabezado.FechaCargueR026FEC AS FechaCargue, h2hLoteEncabezado.CantTransaccionesR026CTD AS Transacciones";
            query += " FROM h2hLoteDetalle, h2hLoteEncabezado, h2hCanalDePago";
            query += " WHERE h2hLoteEncabezado.LoteR026CAR = h2hLoteDetalle.LoteR027CAR";
            query += " AND h2hCanalDePago.IdCanalDePago = h2hLoteDetalle.IdCanalPago";
            query += " AND h2hLoteDetalle.EstadoActualH2h = 71";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
        }

        [WebMethod]

        public DataSet CanalesDePago()
        {
            string query = "SELECT TOP (1000) IdCanalDePago, Banco, NroCuenta, SaldoCuenta, FechaMovimiento, FechaActualizacion, Estado FROM h2hCanalDePago";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
        }

        [WebMethod]

        public DataSet Tipo_Bancos()
        {
            string query = "SELECT IdBancoS26CBC, Banco, Codigo, CodigoBancolombia, Estado FROM h2hTipoBanco";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
        }


        [WebMethod]
        public string CambiarEstadoLoteDetalle(string lote, string secuencia, string usuario)
        {

            string query = "INSERT INTO dbo.h2hLoteDetalleEstado (LoteR027CAR, SecuenciaR027SEC, IdEstado, Fecha, Usuario, Observacion)  VALUES('" + lote + "', " + secuencia + ", 50, getdate(), '" + usuario + "', 'Fondeo desde H2H')";

            EjecutarQuery(query);

            query = "UPDATE h2hLoteDetalle SET EstadoActualH2h = 50, fechaestado = getdate() WHERE LoteR027CAR = '" + lote + "' AND SecuenciaR027SEC = " + secuencia + " AND EstadoActualH2h = 71";

            EjecutarQuery(query);
            return "ok";
        }


        [WebMethod]
        public string RespuestaAcuseEnvio(string lote, int canal, int Id)
        {
            if (canal == 55 || canal == 51)
            {
                string processedPath;
                string filePath;
                string filePathNack;
                string filePathAck;
                string filePathMover;
                string tipoRespuesta;
                string estado;

                string sqlCanalPago = "SELECT IdCanalDePago, RutaBase, RutaEntrega, RutaRespuesta, RutaAcuce FROM h2hCanalDePago where  Estado = 1 and IdCanalDePago = " + canal;
                conn.ConnectionString = cadena_consql;
                OleDbDataAdapter daCanalPago = new OleDbDataAdapter(sqlCanalPago, conn);
                DataSet dsCanalPago = new DataSet();
                daCanalPago.Fill(dsCanalPago);

                if (dsCanalPago.Tables[0].Rows.Count > 0)
                {
                    processedPath = @"" + (dsCanalPago.Tables[0].Rows[0][1]).ToString() + (dsCanalPago.Tables[0].Rows[0][4]).ToString() + @"\\procesados\\";
                    filePath = @"" + (dsCanalPago.Tables[0].Rows[0][1]).ToString() + (dsCanalPago.Tables[0].Rows[0][4]).ToString() + @"\\";

                    if (!Directory.Exists(processedPath))
                    {
                        Directory.CreateDirectory(processedPath);
                    }
                }
                else
                {
                    daCanalPago.Dispose();
                    return "Problemas rutas del Canal de pago.";
                }

                string query;
                string[] lines;

                string sqltran = "select IdTransaccion, NombreArchivo from h2hTransaccion where  Estado = 2 and lote = '" + lote + "' and CanalPago = " + canal + " and Id =" + Id + " ";

                conn.ConnectionString = cadena_consql;
                OleDbDataAdapter datran = new OleDbDataAdapter(sqltran, conn);
                DataSet dstran = new DataSet();
                datran.Fill(dstran);

                if (dstran.Tables[0].Rows.Count > 0)
                {
                    filePathAck = filePath + "ACK." + (dstran.Tables[0].Rows[0][1]).ToString();
                    filePathNack = filePath + "NACK." + (dstran.Tables[0].Rows[0][1]).ToString();

                    try
                    {
                        if (System.IO.File.Exists(filePathAck))
                        {
                            lines = System.IO.File.ReadAllLines(filePathAck);
                            tipoRespuesta = "ACK";
                            filePathMover = filePath + "ACK." + (dstran.Tables[0].Rows[0][1]).ToString();
                            estado = "3";
                        }
                        else
                        if (System.IO.File.Exists(filePathNack))
                        {
                            lines = System.IO.File.ReadAllLines(filePathNack);
                            tipoRespuesta = "NACK";
                            filePathMover = filePath + "NACK." + (dstran.Tables[0].Rows[0][1]).ToString();
                            estado = "4";
                        }
                        else
                        {
                            return "El archivo no existe.";
                        }

                        foreach (var line in lines)
                        {
                            string[] values = line.Split('|');

                            if (values.Length >= 7) // Verificamos que tenga los datos esperados
                            {
                                query = "UPDATE h2hTransaccion SET  ";
                                query += " Estado='" + estado + "' , ";
                                query += " AckNack='" + tipoRespuesta + "' , ";
                                query += " MontoTotal= '" + values[0] + "',";
                                query += " NumeroRegistros= '" + Convert.ToInt32(values[1]) + "',";
                                query += " FechaCargue= '" + values[2] + "',";
                                query += " CuentaPagadora= '" + values[3] + "',";
                                query += " NombreArchivoPagos= '" + values[4] + "',";
                                query += " NumeroControl= '" + values[5] + "',";
                                query += " EstadoPago= '" + values[6] + "',";
                                query += " Causal= '" + values[7] + "' ";
                                query += " WHERE IdTransaccion= " + (dstran.Tables[0].Rows[0][0]).ToString();

                                EjecutarQuery(query);

                                if (tipoRespuesta == "ACK")
                                {
                                    ActualizarEstadoEncabezado(lote, "300");
                                }
                                else
                                {
                                    ActualizarEstadoEncabezado(lote, "301");
                                }
                                string newFilePath = Path.Combine(processedPath, Path.GetFileName(filePathMover));
                                System.IO.File.Move(filePathMover, newFilePath);
                                //System.IO.File.Move(filePathMover+".pgp", newFilePath);
                            }
                        }
                        daCanalPago.Dispose();
                        datran.Dispose();
                        return "Archivo procesado con éxito.";
                    }
                    catch (Exception ex)
                    {
                        daCanalPago.Dispose();
                        datran.Dispose();
                        return "Error al procesar el archivo: " + ex.Message;
                    }
                }
                else
                {
                    daCanalPago.Dispose();
                    datran.Dispose();
                    return "No hay archivos disponibles para procesar para el lote.";
                }
            }
            return "No hay canal de pago activo";
        }

        [WebMethod]
        public string RespuestaSabana(string lote, int canal, int Id)
        {
            if (canal == 55 || canal == 51)
            {
                string processedPath;
                string filePath;

                string filePathSabana;
                string filePathMover;

                string estado;
                string idsabana = "";

                string sqlCanalPago = "SELECT IdCanalDePago, RutaBase, RutaEntrega, RutaRespuesta, RutaAcuce FROM h2hCanalDePago where  Estado = 1 and IdCanalDePago = " + canal;
                conn.ConnectionString = cadena_consql;
                OleDbDataAdapter daCanalPago = new OleDbDataAdapter(sqlCanalPago, conn);
                DataSet dsCanalPago = new DataSet();
                daCanalPago.Fill(dsCanalPago);

                if (dsCanalPago.Tables[0].Rows.Count > 0)
                {
                    processedPath = @"" + (dsCanalPago.Tables[0].Rows[0][1]).ToString() + (dsCanalPago.Tables[0].Rows[0][3]).ToString() + @"\\procesados\\";
                    filePath = @"" + (dsCanalPago.Tables[0].Rows[0][1]).ToString() + (dsCanalPago.Tables[0].Rows[0][3]).ToString() + @"\\";

                    if (!Directory.Exists(processedPath))
                    {
                        Directory.CreateDirectory(processedPath);
                    }
                }
                else
                {
                    daCanalPago.Dispose();
                    return "No esta creado el Canal de pago.";
                }

                string querySabanaCab = "SELECT 1";
                string querySabanaDet = "SELECT 1";
                string queryCambioEstado = "SELECT 1";
                string[] lines;

                string sqltran = "select IdTransaccion, NombreArchivo from h2hTransaccion where  Estado = 3 and lote = '" + lote + "' and CanalPago = " + canal + " and Id =" + Id + " ";

                conn.ConnectionString = cadena_consql;
                OleDbDataAdapter datran = new OleDbDataAdapter(sqltran, conn);
                DataSet dstran = new DataSet();
                datran.Fill(dstran);

                if (dstran.Tables[0].Rows.Count > 0)
                {
                    filePathSabana = filePath + (dstran.Tables[0].Rows[0][1]).ToString();

                    try
                    {
                        if (System.IO.File.Exists(filePathSabana))
                        {
                            lines = System.IO.File.ReadAllLines(filePathSabana);

                            filePathMover = filePath + (dstran.Tables[0].Rows[0][1]).ToString();
                            estado = "5";
                        }
                        else
                        {
                            daCanalPago.Dispose();
                            datran.Dispose();
                            return "El archivo no existe.";
                        }

                        foreach (var line in lines)
                        {
                            string[] values = line.Split('|');

                            if (values[0] == "1")
                            {
                                querySabanaCab = "INSERT INTO h2hSabana (IdTransaccion, IdCabecera, Fecha, Hora, CantidadRegistros) ";
                                querySabanaCab += "VALUES ('" + (dstran.Tables[0].Rows[0][0]).ToString() + "', " + values[0] + ", " + values[1] + ", '" + values[2] + "', '" + values[3] + "')";

                                EjecutarQuery(querySabanaCab);

                                string sqlIdSabana = "SELECT IDENT_CURRENT('h2hSabana')";

                                conn.ConnectionString = cadena_consql;
                                OleDbDataAdapter daIdSabana = new OleDbDataAdapter(sqlIdSabana, conn);
                                DataSet dsIdSabana = new DataSet();
                                daIdSabana.Fill(dsIdSabana);

                                if (dsIdSabana.Tables[0].Rows.Count > 0)
                                {
                                    idsabana = (dsIdSabana.Tables[0].Rows[0][0]).ToString();
                                }
                            }
                            else
                            {
                                querySabanaDet = "INSERT INTO h2hSabanaDetalle (IdSabana, IdentificadorDetalle1, NombreArchivo7, NombreBeneficiario16, NumeroIdentificacion17, TipoIdentificacion18, NumeroProductoDestino19, TipoProductoDestino20, CodigoEnFinancieraDestino21, ValorTransaccion26, FechaTransaccion27, DescripcionFormaPago30, EstadoPago32, CodigodeRechazo33, CausaldeRechazo34, NoComprobante35, Todo) ";
                                querySabanaDet += "VALUES (" + idsabana + ", '" + values[0] + "', '" + values[6] + "', '" + values[15] + "', '" + values[16] + "', '" + values[17] + "', '" + values[18] + "', '" + values[19] + "', '" + values[20] + "', '" + values[25] + "', '" + values[26] + "', '" + values[29] + "', '" + values[31] + "', '" + values[32] + "', '" + values[33] + "', '" + values[34] + "', '" + line + "')";

                                EjecutarQuery(querySabanaDet);

                                // return lote + ' ' +  values[31] + ' ' + values[34];

                                string estadoPago = values[31].ToString();
                                string querydup = "";


                                switch (estadoPago)
                                {
                                    case "A":
                                        InsertarEstadoDetalle(lote, values[34], "400", "Proceso", "Aprobado");
                                        querydup = "update h2hLoteDetalle set estadoactualH2h = '400',fechaestado = getdate()  where LoteR027CAR = '" + lote + "' and SecuenciaR027SEC = '" + values[34] + "'";
                                        break;
                                    case "D":
                                        InsertarEstadoDetalle(lote, values[34], "401", "Proceso", "Devuelto");
                                        querydup = "update h2hLoteDetalle set estadoactualH2h = '401',fechaestado = getdate()  where LoteR027CAR = '" + lote + "' and SecuenciaR027SEC = '" + values[34] + "'";
                                        break;
                                    case "E":
                                        InsertarEstadoDetalle(lote, values[34], "401", "Proceso", "En proceso");
                                        querydup = "update h2hLoteDetalle set estadoactualH2h = '401',fechaestado = getdate()  where LoteR027CAR = '" + lote + "' and SecuenciaR027SEC = '" + values[34] + "'";
                                        break;
                                    case "R":
                                        InsertarEstadoDetalle(lote, values[34], "402", "Proceso", "Rechazado");
                                        querydup = "update h2hLoteDetalle set estadoactualH2h = '402',fechaestado = getdate()  where LoteR027CAR = '" + lote + "' and SecuenciaR027SEC = '" + values[34] + "'";
                                        break;
                                    case "V":
                                        InsertarEstadoDetalle(lote, values[34], "401", "Proceso", "Validado");
                                        querydup = "update h2hLoteDetalle set estadoactualH2h = '401',fechaestado = getdate()  where LoteR027CAR = '" + lote + "' and SecuenciaR027SEC = '" + values[34] + "'";
                                        break;
                                    case "X":
                                        InsertarEstadoDetalle(lote, values[34], "402", "Proceso", "Anulado");
                                        querydup = "update h2hLoteDetalle set estadoactualH2h = '402',fechaestado = getdate()  where LoteR027CAR = '" + lote + "' and SecuenciaR027SEC = '" + values[34] + "'";
                                        break;
                                }

                                EjecutarQuery(querydup);

                            }

                        }

                        queryCambioEstado = "UPDATE h2hTransaccion SET  ";
                        queryCambioEstado += " Estado='" + estado + "' ";
                        queryCambioEstado += " WHERE IdTransaccion= " + (dstran.Tables[0].Rows[0][0]).ToString();

                        EjecutarQuery(queryCambioEstado);

                        string newFilePath = Path.Combine(processedPath, Path.GetFileName(filePathMover));
                        System.IO.File.Move(filePathMover, newFilePath);
                        //System.IO.File.Move(filePathMover + ".pgp", newFilePath); 
                        daCanalPago.Dispose();
                        datran.Dispose();
                        return "Archivo procesado con éxito.";
                    }
                    catch (Exception ex)
                    {
                        daCanalPago.Dispose();
                        datran.Dispose();
                        return "Error al procesar el archivo: " + ex.Message;
                    }
                }
                else
                {
                    daCanalPago.Dispose();
                    datran.Dispose();
                    return "No hay archivos disponibles para procesar para el lote.";
                }
            }
            return "No hay canal de pago activo";
        }

        [WebMethod]
        public string RespuestaAcuseOccidente(string lote, int canal, int Id)
        {
            var procesador = new RespuestaArchivosOccidente();
            return procesador.ProcesarAcuce(lote, canal, Id);
        }

        [WebMethod]
        public string RespuestSabanaOccidenteRTA(string lote, int canal, int Id)
        {
            var procesador = new RespuestaArchivosOccidente();
            return procesador.ProcesarArchivoRTA(lote, canal, Id);
        }

        [WebMethod]
        public string RespuestaAcuseEnvioBancolomia(string lote, int canal, int Id)
        {
            // Canal 51 Bancolobia

            if (canal == 51)
            {
                string PendientePath;
                string ProcesadoPath;
                string tipoRespuesta;
                string Estado;

                string sqlCanalPago = "SELECT IdCanalDePago, RutaBase, RutaEntrega, RutaRespuesta, RutaAcuce FROM h2hCanalDePago where  Estado = 1 and IdCanalDePago = " + canal;
                conn.ConnectionString = cadena_consql;
                OleDbDataAdapter daCanalPago = new OleDbDataAdapter(sqlCanalPago, conn);
                DataSet dsCanalPago = new DataSet();
                daCanalPago.Fill(dsCanalPago);

                if (dsCanalPago.Tables[0].Rows.Count > 0)
                {
                    PendientePath = @"" + (dsCanalPago.Tables[0].Rows[0][1]).ToString() + @"Pendientes\";
                    ProcesadoPath = @"" + (dsCanalPago.Tables[0].Rows[0][1]).ToString() + @"Procesados\";

                    if (!Directory.Exists(PendientePath))
                    {
                        Directory.CreateDirectory(PendientePath);
                    }
                }
                else
                {
                    daCanalPago.Dispose();
                    return "Problemas rutas del Canal de pago.";
                }

                string query;
                string[] lines;

                string sqltran = "select IdTransaccion, NombreArchivo from h2hTransaccion where  Estado = 3 and lote = '" + lote + "' and CanalPago = " + canal + " and Id =" + Id + " ";

                conn.ConnectionString = cadena_consql;
                OleDbDataAdapter datran = new OleDbDataAdapter(sqltran, conn);
                DataSet dstran = new DataSet();
                datran.Fill(dstran);

                if (dstran.Tables[0].Rows.Count > 0)
                {
                    string parteNombre = @"ACUS_" + lote.ToString() + "-" + canal.ToString() + "-" + Id.ToString();
                    var archivos = Directory.GetFiles(PendientePath, $"{parteNombre}*.txt");

                    if (archivos.Length > 0)
                    {
                        foreach (var archivo in archivos)
                        {
                            lines = System.IO.File.ReadAllLines(archivo);

                            if (lines.Length > 0)
                            {
                                string encabezado = lines[0];
                                string detalle = lines[1];
                                if (detalle == "Archivo recibido y validado exitosamente")
                                {
                                    tipoRespuesta = "ACK";
                                    Estado = "4";
                                    ActualizarEstadoEncabezado(lote, "300");
                                }
                                else
                                {
                                    tipoRespuesta = "NACK";
                                    Estado = "5";
                                    ActualizarEstadoEncabezado(lote, "301");

                                    InsertarEstadoDetallesinsec(lote, "402", "Proceso", "NACK TODO EL LOTE -" + detalle);
                                    string querydup = "update h2hLoteDetalle set estadoactualH2h = '402',fechaestado = getdate()  where LoteR027CAR = '" + lote + "'  and IdCanalPago = " + canal + " and IdTransaccion = " + Id + " ";
                                    EjecutarQuery(querydup);
                                }

                                if (encabezado.Length == 39) // Verificamos que tenga los datos esperados
                                {
                                    query = "UPDATE h2hTransaccion SET  ";
                                    query += " Estado ='" + Estado + "' , ";
                                    query += " AckNack ='" + tipoRespuesta + "', ";  //
                                    query += " FechaCargue = getdate(), ";
                                    query += " MontoTotal = '" + encabezado.Substring(21, 18).Trim() + "', ";  //
                                    query += " NombreArchivoPagos ='" + Path.GetFileName(archivo) + "', ";
                                    query += " EstadoPago ='" + detalle + "', ";
                                    query += " NumeroRegistros = '" + Convert.ToInt32(encabezado.Substring(15, 6).Trim()) + "'";
                                    query += " WHERE IdTransaccion = " + (dstran.Tables[0].Rows[0][0]).ToString();
                                    EjecutarQuery(query);
                                }

                                string origen = PendientePath + Path.GetFileName(archivo);
                                string destino = ProcesadoPath + Path.GetFileName(archivo);

                                if (File.Exists(destino))
                                {
                                    string destino2 = ProcesadoPath + "COPIA" + Path.GetFileName(archivo);
                                    // File.Delete(destino2); // Opcional: eliminar el archivo destino existente
                                    File.Move(origen, destino2);
                                }
                                else
                                {
                                    File.Move(origen, destino);
                                }
                                daCanalPago.Dispose();
                                datran.Dispose();
                                return "Archivo procesado con éxito.";
                            }
                            else
                            {
                                daCanalPago.Dispose();
                                datran.Dispose();
                                return "Error archivo sin informacion";

                            }
                        }
                    }
                }
                else
                {
                    daCanalPago.Dispose();
                    datran.Dispose();
                    return "No hay archivos disponibles para procesar para el lote.";
                }
            }
            return "No hay canal de pago activo";
        }

        [WebMethod]
        public string RespuestaSabanaBancolombiaRTAI(string lote, int canal, int Id)
        {
            var procesador = new RespuestaArchivosBancolombia();
            return procesador.ProcesarArchivoRTAI(lote, canal, Id);
        }


        [WebMethod]
        public string RespuestaSabanaBancolombiaRTAL(string lote, int canal, int Id)
        {
            var procesador = new RespuestaArchivosBancolombia();
            return procesador.ProcesarArchivoRTAL(lote, canal, Id);
        }

        [WebMethod]
        public string RespuestaSabanaDaviviendaRTA(string lote, int canal, int Id)
        {
            var procesador = new RespuestaArchivosDavivienda();
            return procesador.ProcesarArchivoRTA(lote, canal, Id);
        }

        [WebMethod]
        public string RespuestaSabanaBBVA(string lote, int canal, int Id)
        {
            var procesador = new RespuestaArchivosBBVA();
            return procesador.ProcesarArchivoRTA(lote, canal, Id);
        }

        //// Información Web Service para información de Lotes en operaciónes, para comprobantes de pago //

        [WebMethod]

        public DataSet ObtenerBancosLotes()
        {
            string query = "SELECT Id, convert(numeric(7, 0), [CODIGO]) AS codigo, trim(ENTIDAD) as entidad FROM IDEABI_PRB.dbo.TES_CODIGO_BANCOS";

            conn.ConnectionString = cadena_ideabiprb;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
        }

        [WebMethod]

        public DataSet ObtenerEstadosLotes()
        {
            string query = "SELECT Id, Codigo, Estado, Sigla FROM IDEABI.SUCURSAL.Estado_Lotes";

            conn.ConnectionString = cadena_ideabiprb;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
        }

        [WebMethod]
        public DataSet ObtenerLotesAll()
        {
            string query = "SELECT DISTINCT R026CAR AS Secuencia_cargue, R026TID AS Tipo_Identificacion, CONVERT(numeric(18,0),R026NID) AS NIT, C40DIG AS DGV, C40NOM AS Cliente_Ordenante, CONVERT(DATE,str(R026FEC),112) AS Fecha_Cargue, R026EST AS Codigo_Estado_lote, B.Estado AS Estado_lote, R026CTD AS Cantidad_Transacciones, R026VTO AS Valor_Total_lote FROM[IDEABI].[SUCURSAL].[Estado_Lotes] AS B, openquery(LINKDB2, 'SELECT * FROM CLDPRD06.IDEINPROAS.SIIR026 AS A , CLDPRD06.IDEINPROAS.siic40p AS C, CLDPRD06.IDEINPROAS.SIIR027 AS D, CLDPRD06.IDEINPROAS.siin01 AS E WHERE A.R026FEC >= 20250501 AND D.R027CAR = A.R026CAR AND E.N01NID = C.C40FUM And D.R027POR = E.n01npr ORDER BY 1 DESC') where R026EST = B.Codigo ORDER BY R026CAR desc";

            conn.ConnectionString = cadena_ideabiprb;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
        }

        [WebMethod]
        public DataSet ObtenerRechazos()
        {
            string query = "SELECT LDE.IdLoteDetalleEstado, LDE.LoteR027CAR AS Lote, LDE.SecuenciaR027SEC AS Detalle, LDE.IdEstado, LDE.Fecha, LDE.Observacion, LD.NomTerceroR027NOM AS Tercero, LD.NroIdentTerceroR027IDT AS NitTercero, LD.DigChequeoTerceroR027DGT AS DgvTercero, LD.ValorR027VAL AS ValorDetalle, LE.Nombre_cliente AS Cliente, LE.NroIdentR026NID AS NitCliente, le.DigChequeoR026DIG DgvCliente, TR.FechaEnvio, TR.IdTransaccion AS Transaccion, LD.BancoDestinoR027BDE AS CodBanco, LD.CtaDEstinoR027PDE AS CtaDestino, LD.CtaOrigenR027POR AS CtaOrigen, LE.ValorTotalR026VTO AS valorLote FROM h2hLoteDetalleEstado LDE, h2hLoteDetalle LD, h2hLoteEncabezado LE, h2hTransaccion TR WHERE LDE.IdEstado IN (402, 101) AND LD.LoteR027CAR = LDE.LoteR027CAR AND LD.SecuenciaR027SEC = LDE.SecuenciaR027SEC AND LE.LoteR026CAR = LD.LoteR027CAR AND TR.Lote = LD.LoteR027CAR AND TR.Id = LD.IdTransaccion ORDER BY LDE.Fecha DESC";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
        }

        // Metodos para consulta del tablero de control de operaciones

        [WebMethod]
        public DataSet MonitorLotesLog(string fecha)
        {
            string query = "SELECT COUNT(DISTINCT CASE WHEN Condicion = 0 THEN LoteR026CAR END) AS LotesCargado, COUNT(DISTINCT CASE WHEN Condicion = 1 THEN LoteR026CAR END) AS LotesCreados, COUNT(DISTINCT CASE WHEN Condicion = 300 THEN LoteR026CAR END) AS LotesParciales, COUNT(DISTINCT CASE WHEN Condicion = 500 THEN LoteR026CAR END) AS LotesFinalizados FROM h2hLoteEncabezadoEstado WHERE FechaCreacion >= '" + fecha + "' AND FechaCreacion <= '" + fecha + " 23:59:59'";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
        }

        [WebMethod]
        public DataSet DetalleBancoCanalDash()
        {

            string query = "SELECT LE.LoteR026CAR AS Lote, LE.Nombre_cliente AS Cliente, LE.NroIdentR026NID AS NIT, LE.DigChequeoR026DIG AS DVG, LE.Estado AS EstadoLote, LD.EstadoActualH2h AS EstadoDetalle, LD.IdCanalPago AS Canal, LD.LoteR027CAR AS LoteDetalle, LD.SecuenciaR027SEC AS Detalle, LD.CtaOrigenR027POR AS CtaOrigen, LD.TipoProdDestinoR027TPD AS TipoCuenta, LD.CtaDEstinoR027PDE AS CtaDEstino, LD.ValorR027VAL AS Valor, LD.NomTerceroR027NOM AS Tercero, LD.TipoIdentTerceroR027TIT AS tipoIdTercero, LD.NroIdentTerceroR027IDT AS NITTercero, LD.DigChequeoTerceroR027DGT AS DGVTercero, LD.IdTransaccion AS IdTransaccion, LD.fechaestado AS FechaDetalle, TB.IdBancoS26CBC AS codBanco, TB.Banco AS Banco FROM h2hLoteDetalle LD, h2hTipoBanco TB, h2hLoteEncabezado LE WHERE le.LoteR026CAR = ld.LoteR027CAR and TB.IdBancoS26CBC = LD.BancoDestinoR027BDE and ld.EstadoActualH2h != 500 ORDER BY fechaestado DESC";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;

        }


        [WebMethod]
        public DataSet LoteEncabezadoEstadolDash()
        {

            string query = "SELECT idLote, LoteR026CAR AS Lote, FechaCreacion, Condicion FROM h2hLoteEncabezadoEstado ORDER BY FechaCreacion DESC";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;

        }

        [WebMethod]
        public DataSet LoteDetalleEstadoDash()
        {

            string query = "SELECT LE.LoteR026CAR AS Lote, LE.TipoIdentR026TID AS TIpoID, LE.NroIdentR026NID AS NIT, LE.DigChequeoR026DIG AS DGV, LE.FechaCargueR026FEC AS FechaCargue, LE.EstadoR026EST AS TipoAprobacion, LE.CantTransaccionesR026CTD AS CtdDetalles, LE.ValorTotalR026VTO AS TotalLote, LE.TipoCargueR026TCG AS TipoCargue, LE.Estado AS Estado, CASE WHEN LE.Nombre_cliente IS NULL OR LTRIM(RTRIM(LE.Nombre_cliente)) = '' THEN 'Sin Información' ELSE LE.Nombre_cliente END AS Cliente FROM h2hLoteEncabezado LE";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;

        }

        [WebMethod]
        public DataSet LoteEncabezadoDash()
        {

            string query = "select LE.LoteR026CAR AS Lote, LE.TipoIdentR026TID AS TIpoID, LE.NroIdentR026NID AS NIT, LE.DigChequeoR026DIG AS DGV, LE.FechaCargueR026FEC AS FechaCargue, LE.EstadoR026EST AS TipoAprobacion, LE.CantTransaccionesR026CTD AS CtdDetalles, LE.ValorTotalR026VTO AS TotalLote, LE.TipoCargueR026TCG AS TipoCargue, LE.Estado AS Estado, LE.Nombre_cliente AS Cliente FROM h2hLoteEncabezado LE";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;

        }

        [WebMethod]
        public DataSet ObtenerLotesDetalles(string lote)
        {
            string query = "SELECT R027CAR AS Secuencia_cargue, R027SEC AS Secuencia_dentro_cargue, R027OPE AS Tipo_operacion, R027TPO AS Tipo_producto_origen, trim(str(round(convert(float, R027POR), 0))) AS Cuenta_Idea, convert(numeric(7, 0), iif(R027BDE = 1, -1, iif(left(R027BDE, 1) = 1, right(R027BDE, 2), R027BDE))) AS Codigo_banco_destino, R027TPD AS Tipo_producto_destino, convert(float, R027PDE) AS Producto_destino, R027VAL AS Valor, R027RF1 AS Referencia1, trim(R027RF2) AS Referencia_Transaccion, trim(R027NOM) AS Nombre_Tercero, R027TIT AS Tipo_Identificacion, trim(R027IDT) AS Numero_identificacion, R027DGT AS Digito_chequoe_tercero, trim(R027COD) AS Codigo_Respuesta, R027NUT AS Numero_unico_transaccion, trim(R027MEN) AS Mensaje_respuesta, R027EST AS Estado_transaccion, iif(R027VEN = 0, '19000101', convert(date, str(R027VEN), 112)) AS vencimiento_transaccion, CONVERT(DATE, str(R026FEC), 112) AS Fecha_Cargue, C40NOM AS Cliente_Ordenante, R026EST AS Codigo_Estado_lote, CONVERT(numeric(18, 0), R026NID) AS NIT_Origen FROM openquery(LINKDB2,'select * from CLDPRD06.IDEINPROAS.SIIR027 AS A, CLDPRD06.IDEINPROAS.SIIR026 AS B, CLDPRD06.IDEINPROAS.siin01 AS C, CLDPRD06.IDEINPROAS.siic40p AS D WHERE A.R027CAR = B.R026CAR AND C.N01NID = D.C40FUM And A.R027POR = C.n01npr AND A.R027CAR = ''" + lote + "'' ORDER BY 1 DESC, 2 ASC')";

            conn.ConnectionString = cadena_ideabiprb;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
        }

        [WebMethod]
        public string PruebaCifrado()
        {
            string inputFile = $"C:/H2H/Banco de Occidente/Payments/BT00013921-55-1.txt";
            string outputFile = $"C:/H2H/Banco de Occidente/Payments/BT00013921-55-1.txt.pgp";
            string publicKeyPath = $"C:/H2H/Banco de Occidente/Llave/Llave Alliance QA.asc";

            string privateKeyPath = $"C:/H2H/LLave Idea/IDEA-sec.asc";
            string passphrase = "L&!8KGBBu071";

            CifradoPGP.EncryptFile(inputFile, outputFile, publicKeyPath, privateKeyPath, passphrase);

            return "OK";

        }

        //// Información Web Service para procesar manualmente los archvios pendientes.

        [WebMethod]
        public DataSet TransaccionesPendientes()

        {
            string query;
            query = "SELECT h2hTransaccion.IdTransaccion, Lote,CanalPago, h2hCanalDePago.Banco, h2hTransaccion.Id, NombreArchivo, FechaEnvio,h2hTransaccion.Estado AS EstadoTransaccion, h2hTransaccionEstados.Estado AS EstadoRegistroTransaccion, h2hLoteEncabezado.NroIdentR026NID AS NIT, h2hLoteEncabezado.DigChequeoR026DIG AS GDV, h2hLoteEncabezado.TipoIdentR026TID AS TIPONIT, h2hLoteEncabezado.Nombre_cliente AS Cliente, h2hLoteEncabezado.CantTransaccionesR026CTD AS Registros, h2hLoteDetalle.SecuenciaR027SEC AS Secuencia, h2hLoteDetalle.NomTerceroR027NOM AS Tercero, h2hLoteDetalle.NroIdentTerceroR027IDT AS NitTercero, h2hLoteDetalle.DigChequeoTerceroR027DGT AS DgvTercero, h2hLoteDetalle.TipoIdentTerceroR027TIT AS TipoNitTercero, h2hLoteDetalle.IdTransaccion AS IdTransacconDetalle, h2hLoteDetalle.ValorR027VAL AS ValorLote, h2hLoteDetalle.EstadoActualH2h AS EstadoDetalle";
            query += " FROM h2hTransaccion, h2hLoteEncabezado, h2hLoteDetalle, h2hCanalDePago, h2hTransaccionEstados";
            query += " WHERE h2hTransaccion.Estado IN (3, 4, 5, 6)";
            query += " AND h2hLoteEncabezado.LoteR026CAR = Lote";
            query += " AND h2hLoteDetalle.LoteR027CAR = h2hLoteEncabezado.LoteR026CAR";
            query += " AND h2hLoteDetalle.IdTransaccion = h2hTransaccion.Id";
            query += " AND h2hTransaccion.CanalPago = h2hLoteDetalle.IdCanalPago";
            query += " AND h2hTransaccion.CanalPago = h2hCanalDePago.IdCanalDePago";
            query += " AND h2hTransaccionEstados.Id = h2hTransaccion.Estado";
            query += " AND h2hLoteDetalle.EstadoActualH2h IN (90, 401)";
            conn.ConnectionString = cadena_consql;

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
            //  return "exito";
        }

        [WebMethod]
        public string ActualizarEstadoDetalle(string lote, string estado, string secuencia, string usuario)
        {
            //InsertDetalleLoteEstado(String lote, String secuencia, String estado, string fecha, string observacion, string usuario)

            try
            {
                string query = "UPDATE h2hLoteDetalle SET EstadoActualH2h = '" + estado + "',fechaestado = getdate() WHERE LoteR027CAR = '" + lote + "' AND SecuenciaR027SEC = '" + secuencia + "'";
                EjecutarQuery(query);

                string queryFondeo = "INSERT INTO h2hLoteDetalleEstado VALUES('" + lote + "', '" + secuencia + "', '" + estado + "', '" + usuario + "', 'Actualización manual del detalle...')";
                EjecutarQuery(queryFondeo);

                return "ok";

            }
            catch (Exception ex)
            {
                return "Error Actualizar estado detalle : " + ex.Message;
            }
        }

        [WebMethod]
        public string PruebaWebService(string Lote)
        {
            string valorReturn;
            System.Threading.Thread.Sleep(3000);
            Boolean valorValida = ValidaLoteTransaccion(Lote, 51);

            if (valorValida)
            {
                valorReturn = "no ok";
            }
            else
                valorReturn = "ok";
            {
            }
            return valorReturn;
        }

        public Boolean ValidaLoteTransaccion(string Lote, int canal)
        {

            Boolean valida;

            string sqlPendientes = "SELECT COUNT(*) AS DetallesPendientes FROM h2hLoteDetalle where LoteR027CAR = '" + Lote + "' AND EstadoActualH2h NOT IN (400, 403, 410, 413, 500) AND IdCanalPago = " + canal;
            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter daPendientes = new OleDbDataAdapter(sqlPendientes, conn);

            DataTable dtPendientes = new DataTable();
            daPendientes.Fill(dtPendientes);


            int detallesPendientes = 0;
            if (dtPendientes.Rows.Count > 0)
            {
                detallesPendientes = Convert.ToInt32(dtPendientes.Rows[0]["DetallesPendientes"]);
            }


            if (detallesPendientes > 0)
            {
                valida = true;
            }
            else
            {
                valida = false;
            }

            return valida;
        }

        [WebMethod]

        public Boolean ActualizarEstadoLoteEncabezado(string Lote, int estado)
        {
            string sql = "INSERT INTO h2hLoteEncabezadoEstado (LoteR026CAR, Condicion) VALUES ('" + Lote + "', " + estado + ")";
            string rtaQuery = EjecutarQuery(sql);
            if (rtaQuery == "ok")
            {
                return true;
            }
            else
            {
                return false;
            }
        }


        public Boolean ValidaNombreArchivoTransaccion(string Archivo)
        {
            Boolean valida;
            string sqlPendientes = "SELECT COUNT(*) AS DetallesPendientes FROM h2hRespuestaBanco where NombreArchivo = '" + Archivo + "'";
            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter daPendientes = new OleDbDataAdapter(sqlPendientes, conn);
            DataTable dtPendientes = new DataTable();
            daPendientes.Fill(dtPendientes);

            int detallesPendientes = Convert.ToInt32(dtPendientes.Rows[0]["DetallesPendientes"]);
            if (detallesPendientes > 0)
            {
                valida = true;
            }
            else
            {
                valida = false;
            }
            daPendientes.Dispose();
            return valida;
        }


        [WebMethod]
        public string EnviarReporteLoteFinal(string idLote, int canal, string correoDestino)
        {
            new ComprobanteLote().GenerarYEnviarReporte(idLote, canal, correoDestino);
            return "Enviado";
        }


        [WebMethod]
        public string EnviarReporteLoteFinalUsuario(string idLote, int canal)
        {
            if (ValidaLoteTransaccion(idLote, canal) == false)
            {
                string query;
                query = "select distinct C40NOM cliente, ";
                query += "  (trim(X07EMA) || '@' || trim(X07EM1) || '.' || trim(X07EM2) ||   (case trim(X07EM3) when '' then '' else '.' || trim(X07EM3) end) ) correo ";
                query += " from CLDPRD06.IDEINPROAS.siir026 lotes, CLDPRD06.IDEINPROAS.siis07 correos, CLDPRD06.IDEINPROAS.siic40p";
                query += " where R026CAR = '" + idLote + "'";
                query += " and R026NID = X07NEM and R026NID = c40nid and X07EST = 1";

                conn.ConnectionString = cadena_as400;
                OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
                DataSet ds = new DataSet();
                da.Fill(ds);

                foreach (DataRow x in ds.Tables[0].Rows)
                {
                    string correo = x["correo"].ToString().Trim();

                    if (!string.IsNullOrEmpty(correo))
                    {
                        new ComprobanteLote().GenerarYEnviarReporte(idLote, canal, correo.ToString());
                    }
                }
                da.Dispose();
                return "Correo de notificación enviado 2.";
            }
            return "NO Enviado";
        }

        [WebMethod]
        public byte[] DescargarComprobante(string idLote, int canal)
        {
            ComprobanteLote comp = new ComprobanteLote();
            return comp.DescargarComprobante(idLote, canal);
        }

        [WebMethod]
        public string DescargarComprobanteBase64(string idLote, int canal)
        {
            ComprobanteLote comp = new ComprobanteLote();
            byte[] pdf = comp.DescargarComprobante(idLote, canal);
            return pdf != null ? Convert.ToBase64String(pdf) : null;
        }


        [WebMethod]
        public string NotificacionesCorreo(int notificacion, string idLote, string comentario)
        {
            string query;
            query = "SELECT Funcionario, Correo, ";
            query += " (SELECT Asunto FROM h2hNotificaciones WHERE (IdNotificacion = h2hNotificacionesCorreo.IdNotificacion)) AS Asunto, ";
            query += " (SELECT Cuerpo FROM h2hNotificaciones WHERE (IdNotificacion = h2hNotificacionesCorreo.IdNotificacion)) AS Cuerpo ";
            query += " FROM h2hNotificacionesCorreo WHERE  IdNotificacion = " + notificacion;

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter daPendientes = new OleDbDataAdapter(query, conn);
            DataSet dtPendientes = new DataSet();
            daPendientes.Fill(dtPendientes);
            string correo = "";
            string asunto = "";
            string cuerpo = "";

            foreach (DataRow x in dtPendientes.Tables[0].Rows)
            {
                correo = x["Correo"].ToString().Trim();
                asunto = x["Asunto"].ToString().Trim() + idLote;
                cuerpo = x["Cuerpo"].ToString().Trim();

                if (!string.IsNullOrEmpty(correo))
                {
                    Enviar_Correo(correo, asunto, cuerpo + " " + idLote + "  " + comentario);

                    new ComprobanteLote().GuardarLogEnvioCorreo(idLote, 0, correo, true, "Notificacion " + notificacion + " - " + comentario);

                }
            }
            daPendientes.Dispose();
            return "Correo de notificación enviado 3.";
        }


        [WebMethod]
        public string ValidarYActualzarEstadoFinalLote(string lote, int canal, int id)
        {
            if (ValidaLoteTransaccion(lote, canal) == false)
            {
                string queryCambioEstadoFinal;
                queryCambioEstadoFinal = "UPDATE h2hTransaccion SET  ";
                queryCambioEstadoFinal += " Estado='9' ";
                queryCambioEstadoFinal += " WHERE lote = '" + lote + "' and CanalPago = " + canal + " and Id = " + id + " ";

                EjecutarQuery(queryCambioEstadoFinal);

                ActualizarEstadoEncabezado(lote, "500");

                string query;
                query = "select distinct C40NOM cliente, ";
                query += "  (trim(X07EMA) || '@' || trim(X07EM1) || '.' || trim(X07EM2) ||   (case trim(X07EM3) when '' then '' else '.' || trim(X07EM3) end) ) correo ";
                query += " from CLDPRD06.IDEINPROAS.siir026 lotes, CLDPRD06.IDEINPROAS.siis07 correos, CLDPRD06.IDEINPROAS.siic40p";
                query += " where R026CAR = '" + lote + "'";
                query += " and R026NID = X07NEM and R026NID = c40nid and X07EST = 1";

                conn.ConnectionString = cadena_as400;
                OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
                DataSet ds = new DataSet();
                da.Fill(ds);

                StringBuilder listaCorreos = new StringBuilder();

                foreach (DataRow x in ds.Tables[0].Rows)
                {
                    string correo = x["correo"].ToString().Trim();

                    if (!string.IsNullOrEmpty(correo))
                    {
                        new ComprobanteLote().GenerarYEnviarReporte(lote, canal, correo.ToString());
                    }
                }
                da.Dispose();
                return "Lote finalizado y correo de notificación enviado 9.";
            }
            return "Lote con registros pendientes";
        }

        [WebMethod]
        public string BarridoPendientesArchivosRespuestas(int canal)
        {
            string PendientePath;
            string ProcesadoPath;
            string filePathSabana;

            // Canal 51 Bancolobia

            if (canal == 51)
            {

                string sqlCanalPago = "SELECT IdCanalDePago, RutaBase, RutaEntrega, RutaRespuesta, RutaAcuce FROM h2hCanalDePago where  Estado = 1 and IdCanalDePago = " + canal;
                conn.ConnectionString = cadena_consql;
                OleDbDataAdapter daCanalPago = new OleDbDataAdapter(sqlCanalPago, conn);
                DataSet dsCanalPago = new DataSet();
                daCanalPago.Fill(dsCanalPago);

                if (dsCanalPago.Tables[0].Rows.Count > 0)
                {
                    PendientePath = @"" + (dsCanalPago.Tables[0].Rows[0][1]).ToString() + @"Pendientes\";
                    ProcesadoPath = @"" + (dsCanalPago.Tables[0].Rows[0][1]).ToString() + @"Procesados\";

                    if (!Directory.Exists(PendientePath))
                    {
                        Directory.CreateDirectory(PendientePath);
                    }
                }
                else
                {
                    daCanalPago.Dispose();
                    return "Problemas rutas del canal de pago.";
                }

                string[] lines;

                var archivos = Directory.GetFiles(PendientePath, $"*.txt");

                if (archivos.Length > 0)
                {
                    foreach (var archivo in archivos)
                    {
                        string nombreArchivo = Path.GetFileName(archivo);

                        string tipoArchivo = nombreArchivo.Substring(0, 4);
                        string lote = nombreArchivo.Substring(5, 10);
                        // int canal = Convert.ToInt32(nombreArchivo.Substring(16, 2));
                        int id = Convert.ToInt32(nombreArchivo.Substring(19, 1));
                        lines = System.IO.File.ReadAllLines(archivo);
                        filePathSabana = PendientePath + Path.GetFileName(archivo);

                        switch (tipoArchivo)
                        {
                            case "ACUS":
                                RespuestaAcuseEnvio(lote, canal, id);
                                break;
                            case "RTAI":
                                if (ValidaNombreArchivoTransaccion(nombreArchivo) == true)
                                { ///Mover archivo
                                    string newFilePath = Path.Combine(ProcesadoPath, Path.GetFileName(filePathSabana));
                                    System.IO.File.Move(filePathSabana, newFilePath);
                                }
                                else
                                {
                                    RespuestaSabanaBancolombiaRTAI(lote, canal, id);
                                }

                                break;
                            case "RTAL":
                                if (ValidaNombreArchivoTransaccion(nombreArchivo) == true)
                                { ///Mover archivo
                                    string newFilePath = Path.Combine(ProcesadoPath, Path.GetFileName(filePathSabana));
                                    System.IO.File.Move(filePathSabana, newFilePath);
                                }
                                else
                                {
                                    RespuestaSabanaBancolombiaRTAL(lote, canal, id);
                                }
                                break;
                        }
                        daCanalPago.Dispose();
                        return "Se procesaron" + archivos.Length.ToString() + " Lotes";
                    }
                }
                else
                {
                    daCanalPago.Dispose();
                    return "No hay archivos disponibles para procesar para el lote.";
                }
            }
            return "No hay canal de pago activo";
        }

        //// Información Web Service para procesar manualmente los archvios pendientes.

        [WebMethod]
        public DataSet SemaforoLotes()

        {
            string query;
            query = "SELECT L.LoteR026CAR AS Lote, L.Estado, L.FechaCargueR026FEC, LE.FechaCreacion, LE.Condicion AS IdEstadoEncabezado, EC.estado AS EstadoEncabezado, L.Nombre_cliente, L.NroIdentR026NID AS NIT, L.DigChequeoR026DIG AS DGV, L.ValorTotalR026VTO AS ValorLote, L.CantTransaccionesR026CTD AS Transacciones";
            query += " FROM h2hLoteEncabezadoEstado LE, h2hLoteEncabezado L, h2hEstadosEncabezado EC";
            query += " WHERE LE.LoteR026CAR = L.LoteR026CAR";
            query += " AND EC.id = le.Condicion";
            query += " ORDER BY LE.FechaCreacion";
            conn.ConnectionString = cadena_consql;

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            da.Dispose();
            return ds;
            //  return "exito";
        }





    }

}
