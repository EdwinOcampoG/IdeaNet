using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Script.Services;
using System.Web.Services;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web.Mvc;
using System.Text;
using static WebServiceOne.MiServicioOne;

namespace WebServiceOne
{
    /// <summary>
    /// Descripción breve de MiServicioOne
    /// </summary>
    [WebService(Namespace = "http://tempuri.org/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    // Para permitir que se llame a este servicio web desde un script, usando ASP.NET AJAX, quite la marca de comentario de la línea siguiente. 
    [System.Web.Script.Services.ScriptService]
    public class MiServicioOne : System.Web.Services.WebService
    {

        [WebMethod]
        public string HelloWorld(string nombre)
        {

            return $"Hola, {nombre}";
        }

        public class Elemento
        {
            public int Codigo { get; set; }
            public string Nombre { get; set; }
        }

        [WebMethod]
        public Elemento[] ObtenerElementos()
        {
            Elemento[] elementos = new Elemento[]
            {
            new Elemento { Codigo = 1, Nombre = "Elemento 1" },
            new Elemento { Codigo = 2, Nombre = "Elemento 2" },
            new Elemento { Codigo = 3, Nombre = "Elemento 3" }
            };

            return elementos;
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string ObtenerElementosJson()
        {

            // Agregar encabezados CORS
            Context.Response.AddHeader("Access-Control-Allow-Origin", "*"); // Permitir todos los orígenes

            try
            {
                var elementos = new[]
                {
            new { Codigo = 1, Nombre = "Elemento 1" },
            new { Codigo = 2, Nombre = "Elemento 2" },
            new { Codigo = 3, Nombre = "Elemento 3" },
            new { Codigo = 4, Nombre = "Elemento 4" },
            new { Codigo = 5, Nombre = "Elemento 5" },
            new { Codigo = 6, Nombre = "Elemento 6" }
        };

                var json = new JavaScriptSerializer().Serialize(elementos);
                Context.Response.ContentType = "application/json";
                return json;
            }
            catch (Exception ex)
            {
                // Manejo de errores
                Context.Response.StatusCode = 500;
                return new JavaScriptSerializer().Serialize(new { error = ex.Message });
            }
        }

        [WebMethod]
        public string ObtenerDatos()
        {
            StringBuilder jsonResult = new StringBuilder();
            string connectionString = ConfigurationManager.ConnectionStrings["MiConexion"].ConnectionString;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                Context.Response.AddHeader("Access-Control-Allow-Origin", "*");
                jsonResult.Clear();

                try
                {
                    connection.Open();
                    SqlCommand command = new SqlCommand(@"
                        SELECT 
                            Id, 
                            CONVERT(numeric(7, 0), [CODIGO]) AS codigo, 
                            TRIM(ENTIDAD) AS entidad 
                        FROM 
                            IDEABI_PRB.dbo.TES_CODIGO_BANCOS 
                        FOR JSON PATH", connection);

                    // Ejecutar el comando y obtener el resultado
                    var result = command.ExecuteScalar(); // Cambia a ExecuteScalar para obtener el JSON directamente
                    jsonResult.Append(result.ToString()); // Agrega el JSON al StringBuilder
                }
                catch (Exception ex)
                {
                    jsonResult.Clear();
                    jsonResult.Append("Error: " + ex.Message);
                }
            }

            return jsonResult.ToString();
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string ObtenerBancosJson()
        {
            string resultado = "";
            string connectionString = ConfigurationManager.ConnectionStrings["MiConexion"].ConnectionString;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                Context.Response.AddHeader("Access-Control-Allow-Origin", "*");

                try
                {
                    connection.Open();
                    SqlCommand command = new SqlCommand("SELECT Id, convert(numeric(7, 0), [CODIGO]) AS codigo, trim(ENTIDAD) as entidad FROM IDEABI_PRB.dbo.TES_CODIGO_BANCOS", connection);
                    SqlDataReader reader = command.ExecuteReader();
                    resultado += "[";

                    while (reader.Read())
                    {
                       resultado += "{\"Codigo\" : \"";
                       resultado += $"{reader["codigo"]}";
                       resultado += "\", \"Entidad\": \"";
                       resultado += $"{HttpUtility.HtmlEncode(reader["entidad"])}";
                       resultado += "\"},";
                    }
                    resultado = resultado.Remove(resultado.Length - 1);
                    resultado += "]";
                }
                catch (Exception ex)
                {
                    resultado = "Error: " + ex.Message;
                }
            }
            
            //return json;
            return resultado;
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string ObtenerEstadosJson()
        {
            string resultado = "";
            string connectionString = ConfigurationManager.ConnectionStrings["MiConexion"].ConnectionString;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                Context.Response.AddHeader("Access-Control-Allow-Origin", "*");
               
                try
                {
                    connection.Open();
                    SqlCommand command = new SqlCommand("SELECT Id, Codigo, Estado, Sigla FROM IDEABI.SUCURSAL.Estado_Lotes", connection);
                    SqlDataReader reader = command.ExecuteReader();
                    resultado += "[";

                    while (reader.Read())
                    {
                        resultado += "{\"Codigo\" : \"";
                        resultado += $"{reader["Codigo"]}";
                        resultado += "\", \"Sigla\": \"";
                        resultado += $"{HttpUtility.HtmlEncode(reader["Sigla"])}";
                        resultado += "\", \"Estado\": \"";
                        resultado += $"{HttpUtility.HtmlEncode(reader["Estado"])}";
                        resultado += "\"},";
                    }
                    resultado = resultado.Remove(resultado.Length - 1);
                    resultado += "]";
                }
                catch (Exception ex)
                {
                    resultado = "Error: " + ex.Message;
                }
            }
            
            //return json;
            return resultado;
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string ObtenerLotesJson()
        {
            string resultado = "";
            string dataQuery;
            object valFecha;
            string connectionString = ConfigurationManager.ConnectionStrings["MiConexion"].ConnectionString;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                Context.Response.AddHeader("Access-Control-Allow-Origin", "*");
               
                try
                {
                    connection.Open();

                    // Obtener la fecha actual
                    DateTime fechaActual = DateTime.Now;

                    // Restar 21 días (3 semanas)
                    DateTime fechaTresSemanasAtras = fechaActual.AddDays(-21);

                    // Formatear la fecha en el formato deseado
                    string fechaAtras = fechaTresSemanasAtras.ToString("yyyyMMdd");

                    dataQuery = "SELECT DISTINCT A.R026CAR AS Secuencia_cargue, A.R026TID AS Tipo_Identificacion, CONVERT(numeric(18,0),A.R026NID) AS NIT, CONVERT(numeric(18,0),A.R026DIG) AS DGV, C.C40NOM AS Cliente_Ordenante, CONVERT(DATE,str(A.R026FEC),112) AS Fecha_Cargue, A.R026EST AS Codigo_Estado_lote, B.Estado AS Estado_lote, A.R026CTD AS Cantidad_Transacciones, A.R026VTO AS Valor_Total_lote";

                    dataQuery += " FROM LINKDB2.CLDPRD06.IDEINPROAS.SIIR026 AS A , [IDEABI].[SUCURSAL].[Estado_Lotes] AS B, LINKDB2.CLDPRD06.IDEINPROAS.siic40p AS C, LINKDB2.CLDPRD06.IDEINPROAS.SIIR027 AS D, LINKDB2.CLDPRD06.IDEINPROAS.siin01 AS E";


                    dataQuery += " WHERE A.R026EST=B.Codigo AND A.R026FEC >= "+ fechaAtras + " AND D.R027VEN>0 AND D.R027CAR = A.R026CAR AND E.N01NID = C.C40FUM And D.R027POR = E.n01npr ORDER BY Secuencia_cargue DESC";

                    SqlCommand command = new SqlCommand(dataQuery, connection);
                    SqlDataReader reader = command.ExecuteReader();
                    resultado += "[";

                    while (reader.Read())
                    {
                        resultado += "{\"Secuencia_cargue\" : \"";
                        resultado += $"{reader["Secuencia_cargue"]}\",";
                        resultado += "\"Tipo_Identificacion\" : \"";
                        resultado += $"{reader["Tipo_Identificacion"]}\",";
                        resultado += "\"NIT\" : \"";
                        resultado += $"{reader["NIT"]}\",";
                        resultado += "\"DGV\" : \"";
                        resultado += $"{reader["DGV"]}\",";
                        resultado += "\"Cliente_Ordenante\" : \"";
                        resultado += $"{HttpUtility.HtmlEncode(reader["Cliente_Ordenante"])}\",";
                        resultado += "\"Fecha_Cargue\" : \"";
                        valFecha = reader["Fecha_Cargue"];
                        DateTime fecha = Convert.ToDateTime(valFecha);
                        string fechaFormateada = fecha.ToString("yyyy-MM-dd");
                        resultado += $"{fechaFormateada}\",";
                        resultado += "\"Codigo_Estado_lote\" : \"";
                        resultado += $"{reader["Codigo_Estado_lote"]}\",";
                        resultado += "\"Estado_lote\" : \"";
                        resultado += $"{reader["Estado_lote"]}\",";
                        resultado += "\"Cantidad_Transacciones\" : \"";
                        resultado += $"{reader["Cantidad_Transacciones"]}\",";
                        resultado += " \"Valor_Total_lote\": \"";
                        object valorObjet = reader["Valor_Total_lote"];
                        string valorLote = valorObjet.ToString();
                        valorLote = valorLote.Remove(valorLote.Length - 3);
                        resultado += $"{valorLote}";
                        resultado += "\"},";
                    }
                    resultado = resultado.Remove(resultado.Length - 1);
                    resultado += "]";
                }
                catch (Exception ex)
                {
                    resultado = "Error: " + ex.Message;
                }
            }

            //return json;
            return resultado;
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string ObtenerLotesJsonAll()
        {
            string resultado = "";
            string dataQuery;
            object valFecha;
            string connectionString = ConfigurationManager.ConnectionStrings["MiConexion"].ConnectionString;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                Context.Response.AddHeader("Access-Control-Allow-Origin", "*");
              
                try
                {
                    connection.Open();

                    dataQuery = "SELECT A.R027CAR AS Secuencia_cargue, A.R027SEC AS Secuencia_dentro_cargue, A.R027OPE AS Tipo_operacion, A.R027TPO AS Tipo_producto_origen, trim(str(round(convert(float,A.R027POR),0))) AS Cuenta_Idea, convert(numeric(7,0),iif(A.R027BDE=1,-1,iif(left(A.R027BDE,1)=1,right(A.R027BDE,2),A.R027BDE))) AS Codigo_banco_destino, A.R027TPD AS Tipo_producto_destino, convert(float,A.R027PDE) AS Producto_destino, A.R027VAL AS Valor, A.R027RF1 AS Referencia1, trim(A.R027RF2) AS Referencia_Transaccion, trim(A.R027NOM) AS Nombre_Tercero, A.R027TIT AS Tipo_Identificacion, trim(A.R027IDT) AS Numero_identificacion, A.R027DGT AS Digito_chequoe_tercero, trim(A.R027COD) AS Codigo_Respuesta, A.R027NUT AS Numero_unico_transaccion, trim(A.R027MEN) AS Mensaje_respuesta, A.R027EST AS Estado_transaccion, convert(date,str(A.R027VEN),112) AS vencimiento_transaccion, CONVERT(DATE,str(B.R026FEC),112) AS Fecha_Cargue, D.C40NOM AS Cliente_Ordenante, B.R026EST AS Codigo_Estado_lote, CONVERT(numeric(18,0),B.R026NID) AS NIT_Origen ";

                    dataQuery += "FROM LINKDB2.CLDPRD06.IDEINPROAS.SIIR027 AS A, LINKDB2.CLDPRD06.IDEINPROAS.SIIR026 AS B, LINKDB2.CLDPRD06.IDEINPROAS.siin01 AS C, LINKDB2.CLDPRD06.IDEINPROAS.siic40p AS D ";


                    dataQuery += "WHERE A.R027VEN>0 AND A.R027CAR = B.R026CAR AND C.N01NID = D.C40FUM And A.R027POR = C.n01npr AND A.R027CAR in (SELECT R026CAR FROM LINKDB2.CLDPRD06.IDEINPROAS.SIIR026 where R026FEC = (SELECT MAX(R026FEC) FROM LINKDB2.CLDPRD06.IDEINPROAS.SIIR026)) ORDER BY Secuencia_cargue DESC, Secuencia_dentro_cargue ASC";

                    SqlCommand command = new SqlCommand(dataQuery, connection);
                    SqlDataReader reader = command.ExecuteReader();
                    resultado += "[";

                    while (reader.Read())
                    {
                        resultado += "{\"Secuencia_cargue\" : \"";
                        resultado += $"{reader["Secuencia_cargue"]}\",";
                        resultado += "\"Secuencia_dentro_cargue\" : \"";
                        resultado += $"{reader["Secuencia_dentro_cargue"]}\",";
                        resultado += "\"Tipo_producto_origen\" : \"";
                        resultado += $"{reader["Tipo_producto_origen"]}\",";
                        resultado += "\"Cuenta_Idea\" : \"";
                        resultado += $"{reader["Cuenta_Idea"]}\",";
                        resultado += "\"Numero_identificacion\" : \"";
                        resultado += $"{reader["Numero_identificacion"]}\",";
                        resultado += "\"Codigo_banco_destino\" : \"";
                        resultado += $"{reader["Codigo_banco_destino"]}\",";
                        resultado += "\"Tipo_producto_destino\" : \"";
                        resultado += $"{reader["Tipo_producto_destino"]}\",";
                        resultado += "\"Producto_destino\" : \"";
                        resultado += $"{reader["Producto_destino"]}\",";
                        resultado += "\"Tipo_Identificacion\" : \"";
                        resultado += $"{reader["Tipo_Identificacion"]}\",";
                        resultado += "\"Referencia1\" : \"";
                        resultado += $"{HttpUtility.HtmlEncode(reader["Referencia1"])}\",";
                        resultado += "\"Referencia_Transaccion\" : \"";
                        resultado += $"{HttpUtility.HtmlEncode(reader["Referencia_Transaccion"])}\",";
                        resultado += "\"Nombre_Tercero\" : \"";
                        resultado += $"{HttpUtility.HtmlEncode(reader["Nombre_Tercero"])}\",";
                        resultado += "\"Cliente_Ordenante\" : \"";
                        resultado += $"{HttpUtility.HtmlEncode(reader["Cliente_Ordenante"])}\",";

                        resultado += "\"Fecha_Cargue\" : \"";
                        valFecha = reader["Fecha_Cargue"];
                        DateTime fecha = Convert.ToDateTime(valFecha);
                        string fechaFormateada = fecha.ToString("yyyy-MM-dd");
                        resultado += $"{fechaFormateada}\",";

                        resultado += "\"Codigo_Estado_lote\" : \"";
                        resultado += $"{reader["Codigo_Estado_lote"]}\",";
                        resultado += "\"Mensaje_respuesta\" : \"";
                        resultado += $"{reader["Mensaje_respuesta"]}\",";
                        resultado += "\"Numero_unico_transaccion\" : \"";
                        resultado += $"{reader["Numero_unico_transaccion"]}\",";
                        resultado += "\"Estado_transaccion\" : \"";
                        resultado += $"{reader["Estado_transaccion"]}\",";
                        resultado += "\"Codigo_Estado_lote\" : \"";
                        resultado += $"{reader["Codigo_Estado_lote"]}\",";
                        resultado += "\"Tipo_operacion\" : \"";
                        resultado += $"{reader["Tipo_operacion"]}\",";

                        resultado += "\"vencimiento_transaccion\" : \"";
                        valFecha = reader["vencimiento_transaccion"];
                        fecha = Convert.ToDateTime(valFecha);
                        fechaFormateada = fecha.ToString("yyyy-MM-dd");
                        resultado += $"{fechaFormateada}\",";

                        resultado += " \"Valor\": \"";
                        object valorObjet = reader["Valor"];
                        string valorLote = valorObjet.ToString();
                        valorLote = valorLote.Remove(valorLote.Length - 3);
                        resultado += $"{valorLote}";
                        resultado += "\"},";
                    }
                    resultado = resultado.Remove(resultado.Length - 1);
                    resultado += "]";
                }
                catch (Exception ex)
                {
                    resultado = "Error: " + ex.Message;
                }
            }

            //return json;
            return resultado;
        }

    }
}
