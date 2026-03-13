using Microsoft.Win32;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Drawing;
using System.EnterpriseServices;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Runtime.Remoting.Contexts;
using System.Text;
using System.Web.Services;
using System.Web.UI.WebControls;

namespace WebServicesIDEA
{
    public class RespuestaArchivos
    {
        
        public (string PendientesPath, string ProcesadosPath)? ObtenerRutasCanal(int canal)
        {
            DataController dataController = new DataController();
            string cadenaConexion = dataController.CadenaSQLPru();
            cadenaConexion = cadenaConexion.Replace("Provider=SQLOLEDB.1;", "");

            using (var conn = new SqlConnection(cadenaConexion))
            using (var cmd = new SqlCommand("SELECT RutaBase FROM h2hCanalDePago WHERE Estado = 1 AND IdCanalDePago = @canal", conn))
            {
                cmd.Parameters.AddWithValue("@canal", canal);
                conn.Open();
                var rutaBase = cmd.ExecuteScalar() as string;

                if (string.IsNullOrWhiteSpace(rutaBase)) return null;

                return (
                    PendientesPath: Path.Combine(rutaBase, "Pendientes"),
                    ProcesadosPath: Path.Combine(rutaBase, "Procesados")
                );
            }
        }

        public void CrearDirectorioSiNoExiste(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }

        public void ActualizarEstadoTransaccion(SqlConnection conn, SqlTransaction tx, int idTransaccion, int estado)
        {
            var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE h2hTransaccion SET Estado = @Estado WHERE IdTransaccion = @id";
            cmd.CommandTimeout = 180;
            cmd.Parameters.AddWithValue("@id", idTransaccion);
            cmd.Parameters.AddWithValue("@Estado", estado);
            cmd.ExecuteNonQuery();
        }

        public void InsertEstadoLoteEncabezado(SqlConnection conn, SqlTransaction tx, string lote, int estado)
        {
            var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO h2hLoteEncabezadoEstado (LoteR026CAR, Condicion) VALUES (@lote, @estado )";
            cmd.CommandTimeout = 120;
            cmd.Parameters.AddWithValue("@lote", lote);
            cmd.Parameters.AddWithValue("@estado", estado);
            cmd.ExecuteNonQuery();
        }

        public void ActualizarEncabezado(SqlConnection conn, SqlTransaction tx, string lote, int estado)
        {
            var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "update h2hLoteEncabezado set estado = @Estado where LoteR026CAR = @lote";
            cmd.CommandTimeout = 120;
            cmd.Parameters.AddWithValue("@lote", lote);
            cmd.Parameters.AddWithValue("@estado", estado);
            cmd.ExecuteNonQuery();
        }

        public bool ValidaLoteTransaccion(string lote, int canal)
        {
            DataController dataController = new DataController();
            string cadenaConexion = dataController.CadenaSQLPru();
            cadenaConexion = cadenaConexion.Replace("Provider=SQLOLEDB.1;", "");

            using (var conn = new SqlConnection(cadenaConexion))
            using (var cmd = new SqlCommand(@" SELECT COUNT(*) FROM h2hLoteDetalle WHERE LoteR027CAR = @lote AND IdCanalPago = @canal AND EstadoActualH2h NOT IN (400, 403, 410, 413, 500) ", conn))
            {
                cmd.Parameters.AddWithValue("@lote", lote);
                cmd.Parameters.AddWithValue("@canal", canal);
                conn.Open();

                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }


        public bool ValidaLoteTransaccionComprobante(string lote)
        {
            DataController dataController = new DataController();
            string cadenaConexion = dataController.CadenaSQLPru();
            cadenaConexion = cadenaConexion.Replace("Provider=SQLOLEDB.1;", "");

            using (var conn = new SqlConnection(cadenaConexion))
            using (var cmd = new SqlCommand(@" SELECT COUNT(*) FROM h2hLoteDetalle WHERE LoteR027CAR = @lote AND EstadoActualH2h NOT IN (400, 403, 410, 413, 500) ", conn))
            {
                cmd.Parameters.AddWithValue("@lote", lote);

                conn.Open();

                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }

        public DataSet ListaCorreosEnvioClientes(string lote)
        {
            DataController dataController = new DataController();
            string cadenaConexion = dataController.CadenaSQLPru();
            cadenaConexion = cadenaConexion.Replace("Provider=SQLOLEDB.1;", "");

            var dataset = new DataSet();
            try
            {
                using (var conn = new SqlConnection(cadenaConexion))
                {
                    string innerQuery = $@"Select * from openquery (Linkdb2, 'select C40NOM cliente, (trim(X07EMA) || ''@'' || trim(X07EM1) || ''.'' || trim(X07EM2) ||   (case trim(X07EM3) when '''' then '''' else ''.'' || trim(X07EM3) end) )Correo from  CLDPRD06.IDEINPROAS.siir026 lotes,  CLDPRD06.IDEINPROAS.siis07 correos,  CLDPRD06.IDEINPROAS.siic40p where R026CAR = ''" + lote + "'' and R026NID = X07NEM and R026NID = c40nid and X07EST = 1  and X07TUS = 4 and X07CPE != 0000')";
                    using (var cmd = new SqlCommand(innerQuery, conn))
                    {
                        conn.Open();
                        using (var adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(dataset);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error al obtener los correos de envío.", ex);
            }
            return dataset;
        }

        [WebMethod]
        public string NotificacionesCorreo(int notificacion, string lote, string comentario)
        {
            DataController dataController = new DataController();
            string cadenaConexion = dataController.CadenaSQLPru();
            cadenaConexion = cadenaConexion.Replace("Provider=SQLOLEDB.1;", "");

            var dataset = new DataSet();
            string query;
            query = "SELECT Funcionario, Correo, ";
            query += " (SELECT Asunto FROM h2hNotificaciones WHERE (IdNotificacion = h2hNotificacionesCorreo.IdNotificacion)) AS Asunto, ";
            query += " (SELECT Cuerpo FROM h2hNotificaciones WHERE (IdNotificacion = h2hNotificacionesCorreo.IdNotificacion)) AS Cuerpo ";
            query += " FROM h2hNotificacionesCorreo WHERE  IdNotificacion = @notificacion ";

            using (var conn = new SqlConnection(cadenaConexion))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@notificacion", notificacion);

                conn.Open();
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(dataset);

                    foreach (DataRow x in dataset.Tables[0].Rows)
                    {
                        string correo = x["Correo"].ToString().Trim();
                        string asunto = x["Asunto"].ToString().Trim() + lote;
                        string cuerpo = x["Cuerpo"].ToString().Trim();
                        if (!string.IsNullOrEmpty(correo))
                        {
                            new H2H().Enviar_Correo(correo, asunto, cuerpo + " " + lote + "  " + comentario);
                            GuardarLogEnvioCorreo(lote, 51, correo, true, "Notificacion " + notificacion + " - " + comentario);
                        }
                    }
                    adapter.Dispose();
                    return "Correo de notificación enviado 3.";
                }
            }
        }

        public void GuardarLogEnvioCorreo(string idLote, int canal, string correoDestino, bool enviadoExitosamente, string mensaje)
        {
            string ip = "";
            string NombrePC = "";
            string fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string usuario = "";

            string query = "INSERT INTO  h2hLogEnvioCorreo (Lote, Canal, CorreoDestino, Exitoso, Mensaje, FechaEnvio, IP, NombrePC, Usuario) " +
                          " VALUES ('" + idLote + "'," + canal + ", '" + correoDestino + "', '" + enviadoExitosamente + "' , '" + mensaje + "','" + fecha + "', '" + ip + "', '" + NombrePC + "', ' " + usuario + "')";

            new H2H().EjecutarQuery(query);

        }

    }
}