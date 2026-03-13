using System;
using System.Data.SqlClient;
using System.Data.OleDb;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Services;
using static System.Net.Mime.MediaTypeNames;
using System.Data;
using System.Text.RegularExpressions;
using System.Web.UI.WebControls;
using System.Data.SqlTypes;
using System.Threading.Tasks;
using static WebServicesIDEA.H2H;
using System.Configuration;
using System.Web.UI;

namespace WebServicesIDEA
{

    /// <summary>
    /// Descripción breve de Clientes
    /// </summary>
    /// [WebService(Namespace = "http://tempuri.org/")]
    [WebService(Namespace = "http://microsoft.com/webservices/")]

    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    // Para permitir que se llame a este servicio web desde un script, usando ASP.NET AJAX, quite la marca de comentario de la línea siguiente. 
    // [System.Web.Script.Services.ScriptService]
    public class Clientes : System.Web.Services.WebService
    {
        public OleDbConnection conn = new OleDbConnection();
        private const string cadena_cone = "Provider=IBMDA400.DataSource.1;Password=ODBCDBLINK;User ID=ODBCDBLINK;Data Source=10.60.1.27;";
        private const string cone_pruebas = "Provider=IBMDA400.DataSource.1;Password=CARLOSOA;User ID=CARLOSOA;Data Source=10.180.0.18";
        private const string cadena_consql = "Provider=SQLOLEDB.1;Password=Fomento2024*;User ID=Ideanet;Initial Catalog=IDEANet;Data Source=aglistenersql";

        [WebMethod]
        public DataSet GetClienteSiif(String Nit)
        {
            conn.ConnectionString = cadena_cone;

            OleDbDataAdapter da = new OleDbDataAdapter("select C40NID,C40NOM from CLDPRD06.IDEINPROAS.siic40p where c40nid = '" + Nit + "'", conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet GetCuentasxNit(String Nit, int Solsuc, int Activa)
        {
            var sql = "";
            conn.ConnectionString = cadena_cone;
            //sql = "select cast(N01NPR as double) N01NPR,N01NPO,N01VSA,N01EST, replace(N01NOC,CHR(26),' ') N01NOC,C40NID,C40TID,replace(C40NOM,CHR(26),' ') C40NOM,N01FAP,N01USR,N01FUA";
            //sql = sql + " from CLDPRD06.IDEINPROAS.siic40p, CLDPRD06.IDEINPROAS.siin01p ";
            //sql = sql + " where c40fum = n01nid";

            sql = sql + " select cast(N01NPR as double) N01NPR,N01NPO,N01VSA,N01EST, replace(N01NOC,CHR(26),' ') N01NOC";
            sql = sql + " ,C40NID,C40TID,replace(C40NOM,CHR(26),' ') C40NOM,N01FAP,N01USR,N01FUA,ifnull(J08NCO,'') J08NCO";
            sql = sql + " from CLDPRD06.IDEINPROAS.siic40p, CLDPRD06.IDEINPROAS.siin01p left outer join CLDPRD06.IDEINPROAS.SIIN06 on N01NPR = N06NPR ";
            sql = sql + "  left outer join CLDPRD06.IDEINPROAS.SIIJ08 on N06CCE = J08CCE";
            sql = sql + " where c40fum = n01nid";
            if (Nit != "")
            {
                sql = sql + " and c40nid = '" + Nit + "'";
            }
            if (Solsuc == 1)
            {
                sql = sql + " and (cast(N01NPR as double) <= 10000 or  cast(N01NPR as double) >= 200000000)";
            }
            if (Activa == 1)
            {
                sql = sql + " and N01EST <= '1'";
            }
            sql = sql + " order by N01NPR";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet Movimientos_cuenta(int Fecha, int Numcuenta, string Nomcli, string Nit)
        {
            var sql = "";
            //if (fecha is null) { fecha = 0};

            conn.ConnectionString = cadena_cone;
            if (Nomcli == null)
            {
                Nomcli = "";
            }
            if (Nit == null)
            {
                Nit = "";
            }

            //cast(T04.C40NID as double) ID
            sql = "select T04.C40NID nit, T04.C40NOM nombre_cliente, T03.N01NOC nombre_cuenta, T03.N01EST estado, T03.N01FAP fecha_apertura, cast(T01.N03NPR as double) numero_cuenta, ";
            sql = sql + " T03.N01NPO numero_producto, T01.N03FPR fech_movimiento, cast(trunc(T01.N03FPR / 100) as int)  fechaAM,";
            sql = sql + " T01.N03CTR codigo_movimiento, T02.J03DTR descripcion_movimiento, T01.N03VMO Valor,";

            sql = sql + " (select N13VNP from CLDPRD06.IDEINPROAS.siin13 where N13FEF =";
            sql = sql + " (select max(N13FEF) from CLDPRD06.IDEINPROAS.siin13 t1 where t1.N13FEF <= T01.N03FPR and t1.N13NPR = T01.N03NPR)";
            sql = sql + " and cast(N13NPR  as integer) = T01.N03NPR fetch first 1 rows only) tasa";
            sql = sql + " from CLDPRD06.IDEINPROAS.SIIN03 T01,CLDPRD06.IDEINPROAS.SIIJ03 T02, CLDPRD06.IDEINPROAS.SIIN01P T03, CLDPRD06.IDEINPROAS.SIIC40P T04";
            sql = sql + " where T01.N03CTR = T02.J03NTR and T01.N03NPR = T03.N01NPR and T03.N01NID = C40FUM";
            sql = sql + " AND T01.N03FPR >= 20220101";
            if (Fecha > 0)
            {
                sql = sql + " and cast(trunc(T01.N03FPR / 100) as int) = " + Fecha;
            }
            if (Numcuenta > 0)
            {
                sql = sql + " and cast(T01.N03NPR as double) = " + Numcuenta;
            }
            if (Nomcli != "")
            {
                sql = sql + " and T04.C40NOM like '%" + Nomcli.ToUpper() + "%'";
            }
            if (Nit != "")
            {
                sql = sql + " and T04.C40NID = '" + Nit + "'"; ;
            }
            sql = sql + " order by T01.N03FPR";

            //sql = sql + " fetch first 10 rows only";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }


        [WebMethod]
        public DataSet Usuarios_Sucursal()
        {
            var sql = "";
            conn.ConnectionString = cadena_cone;
            sql = "select T01.X07TID TIPO_IDENTIFICACION,";
            sql = sql + " T01.X07NID NIT,";
            sql = sql + " replace(T01.X07NBR,CHR(26),' ') NOMBRE,";
            sql = sql + " T01.X07CPE CODIGO,";
            sql = sql + " T01.X07TUS TIPO,";
            sql = sql + " T01.X07NEM NIT_EMPRESA,";
            sql = sql + " T02.C40NOM NOMBRE_RAZON_SOCIAL,";
            sql = sql + " LTRIM(RTRIM(X07EMA))||'@'||LTRIM(RTRIM(X07EM1))||'.'||LTRIM(RTRIM(X07EM2))||'.'||LTRIM(RTRIM(x07EM3)) CORREO_ELECTRONICO,X07CEL celular,X07EST";
            sql = sql + " from CLDPRD06.IDEINPROAS.SIIS07 T01,CLDPRD06.IDEINPROAS.SIIC40 T02";
            sql = sql + " where T01.X07NEM = C40NID";
            sql = sql + " ORDER BY T02.C40NOM";

            //sql = sql + " fetch first 10 rows only";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet GetClientesSiif(int tc, string Activo_Inactivo)
        {
            conn.ConnectionString = cadena_cone;
            var sql = "";
            if (Activo_Inactivo == "A")
            {
                sql = "select C40FUM fum,C40NID id,C40DIG digito, (CASE C40TID";
                sql = sql + " WHEN 1 THEN 'CEDULA DE CIUDADANIA' WHEN 2 THEN 'CEDULA DE EXTRANJERIA'";
                sql = sql + " WHEN 3 THEN 'NIT' WHEN 4 THEN 'TARJETA DE IDENTIDAD' ";
                sql = sql + " WHEN 5 THEN 'PASAPORTE' WHEN 6 THEN 'CARNET DIPLOMATICO'";
                sql = sql + " WHEN 7 THEN 'SOCIEDAD EXTRANJERA SIN NIT'  WHEN 8 THEN 'FIDEICOMISO' ";
                sql = sql + " WHEN 9 THEN 'REGISTRO CIVIL DE NACIMIENTO' else 'otro' END) tipo_id,C40NOM nombre, ";
                sql = sql + " nvl(zonaasesor.C85DID, ' ') GERENTE_CUENTA,nvl(gercobranza.C85DID, ' ') REGION,  ";
                sql = sql + " (case C40IVT when 1 then 'CLIENTE' WHEN 0 THEN 'TERCERO' WHEN 3 ";
                sql = sql + " THEN 'AGENTE' ELSE 'OTRO' END) rol,";
                sql = sql + " (CASE C40CLP WHEN 0 THEN 'PERSONA NATURAL'";
                sql = sql + " WHEN 1 THEN 'ENTIDAD Y ORGANISMO PUBLICO NIVEL NACIONAL'";
                sql = sql + " WHEN 2 THEN 'ENTIDAD Y ORGANISMO PUBLICO DEPARTAMENTAL'";
                sql = sql + " WHEN 3 THEN 'ENTIDAD Y ORGANISMO PUBLICO MUNICIPAL'";
                sql = sql + " WHEN 4 THEN 'SOCIEDAD PRIVADA EXTRANJERA' WHEN 5 THEN 'SOCIEDAD PRIVADA NACIONAL'";
                sql = sql + " WHEN 6 THEN 'SOCIEDAD MULTINACIONALES' WHEN 7 THEN 'SOCIEDAD SIN ANIMO DE LUCRO'";
                sql = sql + " WHEN 8 THEN 'SOCIEDAD COOPERATIVAS' WHEN 9 THEN 'ENTIDAD PUBLICA EXTRANJERA'";
                sql = sql + " WHEN 10 THEN 'ENTIDAD DE ECOMONIA MIXTA' ELSE '0TRO' END) TIPO_CLIENTE, ";
                sql = sql + " (case C42NRR when '' then 0 else (nvl(CAST(C42NRR AS double),0)) end) DOCUMENTO_REPRESENTANTE_LEGAL,";
                sql = sql + " NVL(C42NOM,'') REPRESENTANTE_LEGAL,";
                sql = sql + " nvl(C45DI1,' ') direccion, ";
                //sql = sql + " nvl(C45DI4,' ') correo,";
                sql = sql + " upper(nvl((case C45MA1 when '' then C45DI4 else trim(C45MA1) || '@' || trim(C45MA2) || '.' || trim(C45MA3) || ";
                sql = sql + " (case C45MA4 when '' then '' else '.' || trim(C45MA4) end ) end),'')) correo,";
                sql = sql + " nvl(C45TE1,0) TELEFONO_FIJO, nvl(C45BEP,0) celular,";
                sql = sql + " nvl(C40USR,' ') UsuarioModifica,nvl(C40FUA,0) FechaUltimaactualizacion,nvl(C40HUA,0) HoraUltimaActualizacion";
                sql = sql + " from CLDPRD06.IDEINPROAS.siic40p clientes LEFT OUTER JOIN CLDPRD06.IDEINPROAS.SIIC85 gercobranza ";
                sql = sql + " ON clientes.C40AUC = gercobranza.C85NID LEFT OUTER JOIN CLDPRD06.IDEINPROAS.SIIC85 zonaasesor ";
                sql = sql + " ON clientes.C40GER = zonaasesor.C85NID";
                sql = sql + " left outer join CLDPRD06.IDEINPROAS.siic42p rl on C40fum = C42NID";
                sql = sql + " left outer join CLDPRD06.IDEINPROAS.siic45 datos on C40fum = c45nid ";
                sql = sql + " where C40EST = 1 ";
                sql = sql + " and C45NDI = 1";
                if (tc != -1)
                {
                    sql = sql + " and C40CLP = '" + tc + "'";
                }
                sql = sql + " and (";
                //verificar cuentas corrientes
                sql = sql + " C40FUm in (select distinct(N01NID) from CLDPRD06.IDEINPROAS.SIIN01p where N01EST = 1 )";
                //verificar creditos
                sql = sql + " or c40fum in (select L01NID from  CLDPRD06.IDEINPROAS.SIIL01 where L01EST = 1  )";
                //verificar captacion
                sql = sql + " or c40fum in (select I01NID from  CLDPRD06.IDEINPROAS.SIII01 where I01EST = 1 ))";
                //verificar convenios
                //Los convenio generan cuenta corrientes o vistas, entonces los clientes apracen con el primer filtro de cuentas corrientes
                sql = sql + " ORDER BY C40NOM";

            }
            else
            {
                sql = "select C40FUM fum,C40NID id,C40DIG digito, (CASE C40TID";
                sql = sql + " WHEN 1 THEN 'CEDULA DE CIUDADANIA' WHEN 2 THEN 'CEDULA DE EXTRANJERIA'";
                sql = sql + " WHEN 3 THEN 'NIT' WHEN 4 THEN 'TARJETA DE IDENTIDAD' ";
                sql = sql + " WHEN 5 THEN 'PASAPORTE' WHEN 6 THEN 'CARNET DIPLOMATICO'";
                sql = sql + " WHEN 7 THEN 'SOCIEDAD EXTRANJERA SIN NIT' WHEN 8 THEN 'FIDEICOMISO' ";
                sql = sql + " WHEN 9 THEN 'REGISTRO CIVIL DE NACIMIENTO' else 'otro' END) tipo_id,C40NOM nombre, ";
                sql = sql + " nvl(zonaasesor.C85DID, ' ') GERENTE_CUENTA,nvl(gercobranza.C85DID, ' ') REGION,  ";
                sql = sql + " (case C40IVT when 1 then 'CLIENTE' WHEN 0 THEN 'TERCERO' WHEN 3 ";
                sql = sql + " THEN 'AGENTE' ELSE 'OTRO' END) rol,";
                sql = sql + " (CASE C40CLP WHEN 0 THEN 'PERSONA NATURAL'";
                sql = sql + " WHEN 1 THEN 'ENTIDAD Y ORGANISMO PUBLICO NIVEL NACIONAL'";
                sql = sql + " WHEN 2 THEN 'ENTIDAD Y ORGANISMO PUBLICO DEPARTAMENTAL'";
                sql = sql + " WHEN 3 THEN 'ENTIDAD Y ORGANISMO PUBLICO MUNICIPAL'";
                sql = sql + " WHEN 4 THEN 'SOCIEDAD PRIVADA EXTRANJERA' WHEN 5 THEN 'SOCIEDAD PRIVADA NACIONAL'";
                sql = sql + " WHEN 6 THEN 'SOCIEDAD MULTINACIONALES' WHEN 7 THEN 'SOCIEDAD SIN ANIMO DE LUCRO'";
                sql = sql + " WHEN 8 THEN 'SOCIEDAD COOPERATIVAS' WHEN 9 THEN 'ENTIDAD PUBLICA EXTRANJERA'";
                sql = sql + " WHEN 10 THEN 'ENTIDAD DE ECOMONIA MIXTA' ELSE '0TRO' END) TIPO_CLIENTE, ";
                sql = sql + " (case C42NRR when '' then 0 else (nvl(CAST(C42NRR AS double),0)) end) DOCUMENTO_REPRESENTANTE_LEGAL,";
                sql = sql + " NVL(C42NOM,'') REPRESENTANTE_LEGAL,";
                sql = sql + " nvl(C45DI1,' ') direccion, ";
                //sql = sql + " nvl(C45DI4,' ') correo,";
                sql = sql + " upper(nvl((case C45MA1 when '' then C45DI4 else trim(C45MA1) || '@' || trim(C45MA2) || '.' || trim(C45MA3) || ";
                sql = sql + " (case C45MA4 when '' then '' else '.' || trim(C45MA4) end ) end),'')) correo,";
                sql = sql + " nvl(C45TE1,0) TELEFONO_FIJO, nvl(C45BEP,0) celular,";
                sql = sql + " nvl(C40USR,' ') UsuarioModifica,nvl(C40FUA,0) FechaUltimaactualizacion,nvl(C40HUA,0) HoraUltimaActualizacion";
                sql = sql + " from CLDPRD06.IDEINPROAS.siic40p clientes LEFT OUTER JOIN CLDPRD06.IDEINPROAS.SIIC85 gercobranza ";
                sql = sql + " ON clientes.C40AUC = gercobranza.C85NID LEFT OUTER JOIN CLDPRD06.IDEINPROAS.SIIC85 zonaasesor ";
                sql = sql + " ON clientes.C40GER = zonaasesor.C85NID";
                sql = sql + " left outer join CLDPRD06.IDEINPROAS.siic42p rl on C40fum = C42NID";
                sql = sql + " left outer join CLDPRD06.IDEINPROAS.siic45 datos on C40fum = c45nid ";
                sql = sql + " where C40EST = 1 and C45NDI = 1";
                if (tc != -1)
                {
                    sql = sql + " and C40CLP = '" + tc + "'";
                }
                sql = sql + " and (C40FUm in (select distinct(N01NID) from CLDPRD06.IDEINPROAS.SIIN01p";
                //verificar cuentas corrientes inactivas
                sql = sql + " where  (N01EST <> 1 and N01FUA >= (select cast(year(current date - 10 YEARS) as varchar(4)) ";
                sql = sql + " || '0101' from sysibm.sysdummy1)))";
                //verificar creditos inactivos
                sql = sql + " or c40fum in (select L01NID from  CLDPRD06.IDEINPROAS.SIIL01";
                sql = sql + " where  (L01EST <> 1 and L01FUA >= (select cast(year(current date - 10 YEARS) as varchar(4))";
                sql = sql + "  || '0101' from sysibm.sysdummy1)))";
                //verificar captaciones inactivas
                sql = sql + " or c40fum in (select I01NID from  CLDPRD06.IDEINPROAS.SIII01";
                sql = sql + " where  (I01EST <> 1 and I01FUA >= (select cast(year(current date - 10 YEARS) as varchar(4))";
                sql = sql + "  || '0101' from sysibm.sysdummy1)))";
                sql = sql + " ) AND C40FUM NOT IN (";
                sql = sql + " select C40FUM ";
                sql = sql + " from CLDPRD06.IDEINPROAS.siic40p clientes LEFT OUTER JOIN CLDPRD06.IDEINPROAS.SIIC85 gercobranza ";
                sql = sql + " ON clientes.C40AUC = gercobranza.C85NID LEFT OUTER JOIN CLDPRD06.IDEINPROAS.SIIC85 zonaasesor ";
                sql = sql + " ON clientes.C40GER = zonaasesor.C85NID";
                sql = sql + " left outer join CLDPRD06.IDEINPROAS.siic42p rl on C40fum = C42NID";
                sql = sql + " left outer join CLDPRD06.IDEINPROAS.siic45 datos on C40fum = c45nid ";
                sql = sql + " where C40EST = 1 and C45NDI = 1";
                if (tc != -1)
                {
                    sql = sql + " and C40CLP = '" + tc + "'";
                }
                sql = sql + " and (C40FUm in (select distinct(N01NID) from CLDPRD06.IDEINPROAS.SIIN01p where N01EST = 1 )";
                sql = sql + " or c40fum in (select L01NID from  CLDPRD06.IDEINPROAS.SIIL01 where L01EST = 1  )";
                sql = sql + " or c40fum in (select I01NID from  CLDPRD06.IDEINPROAS.SIII01 where I01EST = 1 )";
                sql = sql + " )) ORDER BY C40NOM";
            }
            OleDbDataAdapter da = new OleDbDataAdapter(sql, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }


        [WebMethod]
        public DataSet DatosCliente(String fum)
        {
            conn.ConnectionString = cadena_cone;
            var sql = "";
            sql = "select C40FUM fum,C40NID id,C40DIG digito,  C40TID tipo_id,C40NOM nombre, ";
            sql = sql + " nvl(zonaasesor.C85DID, ' ') GERENTE_CUENTA,nvl(gercobranza.C85DID, ' ') REGION,  ";
            sql = sql + " C40CLP  TIPO_CLIENTE, nvl(CAST(C42NRR AS double),0) DOC_REPLEGAL,NVL(C42NOM,'') REPRESENTANTE_LEGAL,";
            sql = sql + " nvl(C45DI1,' ') direccion, nvl(C45DI4,' ') correo,nvl(C45TE1,' ') telfijo, nvl(C45BEP,' ') celular";
            sql = sql + " from CLDPRD06.IDEINPROAS.siic40p clientes LEFT OUTER JOIN CLDPRD06.IDEINPROAS.SIIC85 gercobranza ";
            sql = sql + " ON clientes.C40AUC = gercobranza.C85NID LEFT OUTER JOIN CLDPRD06.IDEINPROAS.SIIC85 zonaasesor ";
            sql = sql + " ON clientes.C40GER = zonaasesor.C85NID";
            sql = sql + " left outer join CLDPRD06.IDEINPROAS.siic42p rl on C40fum = C42NID";
            sql = sql + " left outer join CLDPRD06.IDEINPROAS.siic45 datos on C40fum = c45nid ";
            sql = sql + " where C40EST = 1 and C40IVT = 1 ";
            sql = sql + " and C40FUM = '" + fum + "'";

            OleDbDataAdapter da = new OleDbDataAdapter(sql, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }
        [WebMethod]
        public DataSet asesores()
        {
            var sql = "";
            conn.ConnectionString = cadena_cone;
            sql = "select C85NID,C85DID from CLDPRD06.IDEINPROAS.SIIC85 order by C85DID";
            OleDbDataAdapter da = new OleDbDataAdapter(sql, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet Consultapagos(int cuenta, string fechaini, string fechafin, string valores)
        {
            conn.ConnectionString = cadena_cone;
            var sql = "";

            sql = "SELECT R026CAR LOTE, cast(R027PDE as numeric(18)) CUENTA,R027VAL VALOR, R026FEC FECHA,";
            sql = sql + " R026NID ID_CLIENTE, C40NOM NOMBRE_CLIENTE, R027MEN MENSAJE,R027RF2 OBSERVACIONES";
            sql = sql + " from IDEINPROAS.SIIR027, IDEINPROAS.SIIR026, IDEINPROAS.SIIC40P";
            sql = sql + " where R027CAR = R026CAR";
            sql = sql + " and R026NID = C40NID";
            sql = sql + " and R026FEC >= " + fechaini;
            sql = sql + " and R026FEC <= " + fechafin;
            sql = sql + " and R027EST = 1";
            sql = sql + " and R027PDE LIKE '%" + cuenta + "%'";
            if (valores != null & valores != "")
            {
                sql = sql + " AND R027VAL IN(" + valores + ")";
            }
            OleDbDataAdapter da = new OleDbDataAdapter(sql, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public string ActualizarDatosCliente(string fum, string nombre, string gerentecuenta, string region, string rol, string tipocliente, string docrepresentante, string nomrepresentante, string direccion, string correo, string telefono, string celular, string usuario)
        {
            int r1 = 0;
            int r2 = 0;
            int r3 = 0;
            string resul = "";
            using (OleDbConnection connection =
               new OleDbConnection(cadena_cone))
            {
                OleDbCommand command = new OleDbCommand();
                try
                {

                    string sql = "";
                    string datosUpdate = "";
                    //DataSet result; 
                    string fecha = (DateTime.Today).ToString("yyyy") + (DateTime.Today).ToString("MM") + (DateTime.Today).ToString("dd");
                    string hora = DateTime.Now.ToString("HH") + DateTime.Now.ToString("mm") + DateTime.Now.ToString("ss");
                    connection.Open();
                    command.Connection = connection;
                    sql = "update CLDPRD06.IDEINPROAS.siic40p  ";
                    sql += " set C40NOM = '" + nombre.ToUpper() + "', "; //	AGUAS DEL ABIBE E.S.P - CAREPA1
                    sql += " C40GER = '" + gerentecuenta.ToUpper() + "', "; //22
                    sql += " C40AUC = '" + region + "', "; //8
                    sql += " C40IVT = '" + rol + "', "; //0
                    sql += " C40CLP = '" + tipocliente + "' ,"; //3
                    sql += " C40USR = '" + usuario.ToUpper() + "', "; //usuario que actualiza
                    sql += " C40FUA = '" + fecha + "' ,"; //fecha actualización
                    sql += " C40HUA = '" + hora + "' "; //hora actualización
                    sql += " where C40FUm = '" + fum + "'";
                    command.CommandText = sql;
                    r1 = command.ExecuteNonQuery();

                    sql = "update CLDPRD06.IDEINPROAS.siic42p set ";
                    sql += " C42NRR = '" + docrepresentante + "',"; //71250103
                    sql += " C42NOM = '" + nomrepresentante.ToUpper() + "',"; //HENDER MANCO AVENDAÑO
                    sql += " C42USU = '" + usuario.ToUpper() + "', "; //usuario que actualiza
                    sql += " C42FUA = '" + fecha + "', "; //fecha actualización
                    sql += " C42HUA = '" + hora + "' "; //hora actualización
                    sql += " where C42NID ='" + fum + "'";
                    command.CommandText = sql;
                    r2 = command.ExecuteNonQuery();
                    if (r2 == 0)
                    {
                        sql = "insert into CLDPRD06.IDEINPROAS.siic42p (C42NID,C42NRR,C42NOM,C42USU,C42FUA,C42HUA) values ";
                        sql += " ('" + fum + "','";
                        sql += docrepresentante + "','"; //71250103
                        sql += nomrepresentante.ToUpper() + "','"; //HENDER MANCO AVENDAÑO
                        sql += usuario.ToUpper() + "','"; //usuario que actualiza
                        sql += fecha + "', '"; //fecha actualización
                        sql += hora + "') "; //hora actualización
                        command.CommandText = sql;
                        r2 = command.ExecuteNonQuery();

                    }

                    int arroba = correo.IndexOf("@");
                    string tipo = "";
                    string pais = "";
                    string nomcorreo = "";
                    string dominio = "";
                    int hasta = 0;
                    if (arroba > 0)
                    {
                        string[] partes = correo.Split('@');

                        nomcorreo = partes[0];

                        string[] dominios = partes[1].Split('.');

                        int largo = dominios.Length;

                        dominio = dominios[0];

                        tipo = dominios[1];
                        if (largo == 3)
                        {
                            pais = dominios[2];
                        }
                    }
                    if (correo.Length > 40)
                    {
                        hasta = 39;
                    }
                    else
                    {
                        hasta = correo.Length - 1;
                    }
                    sql = "update CLDPRD06.IDEINPROAS.siic45 set ";
                    sql += " C45DI1 = '" + direccion.ToUpper() + "',"; //CARRERA 78 A N 76- 07
                    sql += " C45DI4 = '" + correo.Substring(0, hasta).ToUpper() + "',"; //MATEO19662003@YAHOO.COM
                    sql += " C45MA1 = '" + nomcorreo.ToUpper() + "',";
                    sql += " C45MA2 = '" + dominio.ToUpper() + "',";
                    sql += " C45MA3 = '" + tipo.ToUpper() + "',";
                    sql += " C45MA4 = '" + pais.ToUpper() + "',";
                    sql += " C45TE1 = '" + telefono + "',"; //8237915
                    sql += " C45BEP = '" + celular + "',"; //0
                    sql += " C45USR = '" + usuario.ToUpper() + "', "; //usuario que actualiza
                    sql += " C45FUA = '" + fecha + "', "; //fecha actualización
                    sql += " C45HUA = '" + hora + "' "; //hora actualización
                    sql += " where C45NID ='" + fum + "' ";
                    command.CommandText = sql;

                    r3 = command.ExecuteNonQuery();


                    datosUpdate = "{" + fum + ", " + nombre + ", " + gerentecuenta + ", " + region + ", " + rol + ", " + tipocliente + ", " + docrepresentante + ", " + nomrepresentante + ", " + direccion + ", " + correo + ", " + telefono + ", " + celular + "}";

                    int intFum = int.Parse(fum);

                    UpdateClientes(intFum, usuario, datosUpdate);

                    resul = "ok";

                }
                catch (Exception ex)
                {
                    resul = "Error: " + ex.Message + " - " + ex.ToString();
                }
            }
            return resul;
        }

        [WebMethod]
        public DataSet GerentesdeCuenta()
        {
            conn.ConnectionString = cadena_cone;
            var sql = "select C85NID,C85DID from CLDPRD06.IDEINPROAS.SIIC85 WHERE C85CLS = '1' order by C85DID";


            OleDbDataAdapter da = new OleDbDataAdapter(sql, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet RegionesSIF()
        {
            conn.ConnectionString = cadena_cone;
            var sql = "select C85NID,C85DID from CLDPRD06.IDEINPROAS.SIIC85 WHERE C85REG  = '1' order by C85DID";


            OleDbDataAdapter da = new OleDbDataAdapter(sql, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet Contactos(string fum)
        {
            conn.ConnectionString = cadena_consql;
            DataTable tablee = new DataTable();
            DataRow dr = tablee.NewRow();
            string query = "select fum, TipoContacto, nomcontacto, ISNULL(telefono,'') Telefono, ISNULL(correo,'') Correo";
            query += " from clicontactos, CliTiposContactos";
            query += " where fum = '" + fum + "' ";
            query += " and CliContactos.idtipocontacto = CliTiposContactos.id";

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet ProductosxFum(string fum)
        {
            conn.ConnectionString = cadena_cone;
            //DataTable table = new DataTable();
            //DataRow dr = tablee.NewRow();

            string query = "select 'CUENTA AHORRO/CORRIENTE' tipoproducto,nvl(CAST(N01NPR AS double), 0) cuenta,J04DTR descripcion1,";
            query += " N01NOC descripcion2,N01FAP fechaapertura, N01FUP fechaultimoproceso, nvl(CAST(N01VSA AS double), 0) saldocuenta";
            query += " from CLDPRD06.IDEINPROAS.SIIN01p ,CLDPRD06.IDEINPROAS.SIIJ04";
            query += " where N01EST = 1 and N01NID = '" + fum + "' and N01NPO = J04NPO";
            query += " union";
            query += " select 'CREDITOS' tipoproducto, nvl(CAST(L01NPR AS double), 0) cuenta,S08DTR DESCRIPCION1, S06DPL DESCRIPCION2,";
            query += " L01FAP fechaapertura, L01FUP fechaultimoproceso,nvl(CAST(L01VSA AS double), 0) saldo";
            query += " from  CLDPRD06.IDEINPROAS.SIIL01 ,CLDPRD06.IDEINPROAS.SIIf08,CLDPRD06.IDEINPROAS.SIIf06";
            query += " where L01EST = 1 and L01NID = '" + fum + "' and L01NPO = S08NTR and L01NPL = S06NPL";
            query += " union";
            query += " select 'CAPTACION' tipoproducto,nvl(CAST(I01NPR AS double), 0) cuenta,S11DTR DESCRIPCION1,' ' descripcion2, ";
            query += " I01FAP fechaapertura, I01FUP fechaultimoproceso, nvl(CAST(I01VSA AS double), 0) saldo";
            query += " from CLDPRD06.IDEINPROAS.SIII01, CLDPRD06.IDEINPROAS.SIIF11";
            query += " where I01EST = 1 and I01NID = '" + fum + "'";
            query += " AND I01NPO = S11NTR order by 1";
            //return query;
            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }


        [WebMethod]
        public string UpdateClientes(int fum, string usuario, string datosUpdate)
        {
            conn.ConnectionString = cadena_consql;
            //SqlConnection connection = DatabaseConnection.Instance.GetConnection();

            string query = "INSERT INTO CliLogUpdate (fum, usuario, datosUpdate) VALUES (" + fum + ", '" + usuario + "', '" + datosUpdate + "')";

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);

            return "ok";

        }

        [WebMethod]
        public DataSet tipoContactos(string fum)
        {
            conn.ConnectionString = cadena_consql;
            DataTable tablee = new DataTable();
            DataRow dr = tablee.NewRow();
            string query = "SELECT tc.id as Id, tc.TipoContacto ";
            query += " FROM CliTiposContactos tc";
            query += " LEFT JOIN CliContactos c ON tc.id = c.idtipocontacto and c.fum = '" + fum + "' ";
            query += " GROUP BY tc.id, tc.TipoContacto";
            query += " HAVING COUNT(c.idtipocontacto) = 0";

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public DataSet tipoContactosAll()
        {
            conn.ConnectionString = cadena_consql;
            DataTable tablee = new DataTable();
            DataRow dr = tablee.NewRow();
            string query = "SELECT tc.id as Id, tc.TipoContacto ";
            query += " FROM CliTiposContactos tc";

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);
            return ds;
        }

        [WebMethod]
        public string InsertContactos(int fum, int idTpContacto, string telefono, string correo, string nombre)
        {
            conn.ConnectionString = cadena_consql;
            //SqlConnection connection = DatabaseConnection.Instance.GetConnection();

            string query = "INSERT CliContactos (fum, idtipocontacto, NomContacto, telefono, correo) VALUES(" + fum + ", " + idTpContacto + ", '" + nombre + "', '" + telefono + "', '" + correo + "')";

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);

            return "ok";

        }

        [WebMethod]
        public string UpdateContactos(int fum, int idTpContacto, string telefono, string correo, string nombre)
        {
            conn.ConnectionString = cadena_consql;
            //SqlConnection connection = DatabaseConnection.Instance.GetConnection();

            string query = "UPDATE CliContactos SET NomContacto = '" + nombre + "', telefono = '" + telefono + "', correo = '" + correo + "' where fum = " + fum + " AND idtipocontacto = " + idTpContacto;

            OleDbDataAdapter da = new OleDbDataAdapter(query, conn);
            DataSet ds = new DataSet();
            da.Fill(ds);

            return "Contacto Actualizado...";

        }


        [WebMethod]
        public string Prueba(string correo)
        {
            string tipo = "";
            string pais = "";

            string dominio = "";

            string[] partes = correo.Split('@');

            string parteUno = partes[0];

            string[] dominios = partes[1].Split('.');

            int largo = dominios.Length;

            dominio = dominios[0];

            tipo = dominios[1];

            if (largo == 3)
            {
                pais = dominios[2];
            }

            return "Correo = " + correo + "nom correo=" + parteUno + " - dominio=" + dominio + " - tipo=" + tipo + " - Pais = " + pais;
        }
    }

}

