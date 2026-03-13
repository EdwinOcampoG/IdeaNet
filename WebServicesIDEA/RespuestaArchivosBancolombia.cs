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
using System.Text;
using System.Web.Services;
using System.Web.UI.WebControls;

namespace WebServicesIDEA
{

    public class RespuestaArchivosBancolombia
    {
        //private readonly string cadenaConexion = "Password=Ideanetpru*;User ID=Ideanetpru;Initial Catalog=IDEANETPRU;Data Source=174.16.3.7";
        private readonly string cadenaConexion = "Password=Fomento2024*;User ID=Ideanet;Initial Catalog=IDEANET;Data Source=174.16.3.7";

        public string ProcesarArchivoRTAL(string lote, int canal, int id)
        {
            if (canal != 51) return "No hay canal de pago activo.";

            var rutas = ObtenerRutasCanal(canal);
            if (rutas == null) return "Error: No está creado el Canal de pago.";

            CrearDirectorioSiNoExiste(rutas.Value.PendientesPath);
            CrearDirectorioSiNoExiste(rutas.Value.ProcesadosPath);

            var transaccion = ObtenerTransaccionRTAL(lote, canal, id);
            if (transaccion == null) return "No hay archivos disponibles para procesar en la carpeta pendiente para esta transaccion.";

            string nombreParcial = $"RTAL_{lote}-{canal}-{id.ToString("D2")}_";

            var archivos = Directory.GetFiles(rutas.Value.PendientesPath, $"{nombreParcial}*.txt").OrderBy(f => f).ToArray();

            if (archivos.Length > 0)
            {
                foreach (var archivo in archivos)
                {
                    var resultado = ProcesarArchivoPlano("RTAL", lote, canal, id, archivo, transaccion.Value, rutas.Value);
                    if (!resultado.IsSuccess) return resultado.Mensaje;
                }
                return "Archivos procesados con éxito.";
            }
            else
            {
                return "No se proceso ningun archivo";
            }
        }


        public string ProcesarArchivoRTAI(string lote, int canal, int id)
        {
            if (canal != 51) return "No hay canal de pago activo.";

            var rutas = ObtenerRutasCanal(canal);
            if (rutas == null) return "Error: No está creado el Canal de pago.";

            CrearDirectorioSiNoExiste(rutas.Value.PendientesPath);
            CrearDirectorioSiNoExiste(rutas.Value.ProcesadosPath);

            var transaccion = ObtenerTransaccionRTAI(lote, canal, id);
            if (transaccion == null) return "No hay archivos disponibles para procesar en la carpeta pendiente para esta transaccion.";

            string nombreParcial = $"RTAI_{lote}-{canal}-{id.ToString("D2")}_";

            var archivos = Directory.GetFiles(rutas.Value.PendientesPath, $"{nombreParcial}*.txt").OrderBy(f => f).ToArray();

            if (archivos.Length > 0)
            {
                foreach (var archivo in archivos)
                {
                    var resultado = ProcesarArchivoPlano("RTAI", lote, canal, id, archivo, transaccion.Value, rutas.Value);
                    if (!resultado.IsSuccess) return resultado.Mensaje;
                }
                return "Archivos procesados con éxito.";
            }
            else
            {
                return "No se proceso ningun archivo";
            }
        }

        private ResultadoOperacion ProcesarArchivoPlano(string tipoArchivo, string lote, int canal, int id, string archivo, (int IdTransaccion, string NombreArchivo) transaccion, (string PendientesPath, string ProcesadosPath) rutas)
        {
            var respuestaArchivos = new RespuestaArchivos();
            var lineas = File.ReadAllLines(archivo);
            if (lineas.Length == 0) return ResultadoOperacion.Error("El archivo está vacío.");

            var registrosBanco = new List<RegistroBanco>();
            var registrosDetalleEstado = new List<LoteDetalleEstadoRegistro>();
            var registrosNotificacionesRechazo = new List<NotificacionesRechazos>();
            var actualizaciones = new List<(int Referencia, int Estado)>();

            using (var conn = new SqlConnection(cadenaConexion))
            {
                conn.Open();
                bool committed = false;
                var transaccionSQL = conn.BeginTransaction();
                try
                {
                    foreach (var linea in lineas)
                    {
                        if (linea.Length != 157) continue;

                        var registro = ParsearLinea(linea, tipoArchivo, Path.GetFileName(archivo));
                        registro.IdTransaccion = transaccion.IdTransaccion;
                        registro.NombreArchivo = Path.GetFileName(archivo);
                        registrosBanco.Add(registro);
                        var estado = ObtenerEstadoCodigo(conn, transaccionSQL, registro.CodigoRespuesta);

                        if (estado != null)
                        {
                            string nuevoEstado = estado.Value.Item1;
                            string descripcion = estado.Value.Item2;
                            string codEstado = MapearCodigoEstado(nuevoEstado);

                            DateTime now = DateTime.Now;
                            string formattedDate = now.ToString("yyyy-MM-dd HH:mm:ss.fff");

                            if (int.Parse(codEstado) == 402)
                            {
                                registrosNotificacionesRechazo.Add(new NotificacionesRechazos
                                {
                                    Lote = lote,
                                    Canal = canal,
                                    Mensaje = "RTAL - RECHAZADO - " + codEstado + " - " + descripcion + " - " + registro.NombreBeneficiario.ToString().Trim() + " - " + registro.NitBeneficiario.ToString().Trim() + " - " + registro.Valor.ToString().Trim()
                                });
                            }

                            if ((registro.CodigoRespuesta == "D42") && (tipoArchivo == "RTAL"))
                            {
                                registrosNotificacionesRechazo.Add(new NotificacionesRechazos
                                {
                                    Lote = lote,
                                    Canal = canal,
                                    Mensaje = "DUPLICADO  RTAL - RECHAZADO - " + codEstado + " - " + descripcion + " - " + registro.NombreBeneficiario.ToString().Trim() + " - " + registro.NitBeneficiario.ToString().Trim() + " - " + registro.Valor.ToString().Trim()
                                });
                            }

                            registrosDetalleEstado.Add(new LoteDetalleEstadoRegistro
                            {
                                Lote = lote,
                                Referencia = int.Parse(registro.Referencia),
                                Estado = int.Parse(codEstado),
                                Fecha = formattedDate,
                                Usuario = "Proceso",
                                Observacion = $"{tipoArchivo} - {descripcion} - {registro.CodigoRespuesta}"
                            });
                            actualizaciones.Add((int.Parse(registro.Referencia), int.Parse(codEstado)));

                        }
                    }

                    var dtBanco = ConvertirBancoADataTable(registrosBanco);
                    using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, transaccionSQL))
                    {
                        bulk.BulkCopyTimeout = 180;
                        bulk.DestinationTableName = "h2hRespuestaBanco";
                        bulk.WriteToServer(dtBanco);
                    }

                    var dtDetalleEstado = ConvertirDetalleEstadoADataTable(registrosDetalleEstado);
                    using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, transaccionSQL))
                    {
                        bulk.BulkCopyTimeout = 180;
                        bulk.DestinationTableName = "h2hLoteDetalleEstado";
                        bulk.ColumnMappings.Add("LoteR027CAR", "LoteR027CAR");
                        bulk.ColumnMappings.Add("SecuenciaR027SEC", "SecuenciaR027SEC");
                        bulk.ColumnMappings.Add("IdEstado", "IdEstado");
                        bulk.ColumnMappings.Add("Fecha", "Fecha");
                        bulk.ColumnMappings.Add("Usuario", "Usuario");
                        bulk.ColumnMappings.Add("Observacion", "Observacion");
                        bulk.WriteToServer(dtDetalleEstado);
                    }

                    EjecutarActualizacionLoteDetalle(conn, transaccionSQL, lote, actualizaciones);
                    if (tipoArchivo == "RTAI") ActualizarEstadoTransaccion(conn, transaccionSQL, transaccion.IdTransaccion, 6);

                    if (tipoArchivo == "RTAL")
                    {
                        ActualizarEstadoTransaccion(conn, transaccionSQL, transaccion.IdTransaccion, 7);
                    }

                    transaccionSQL.Commit();
                    committed = true;


                    if (!respuestaArchivos.ValidaLoteTransaccion(lote, canal) && (tipoArchivo == "RTAL"))
                    {
                        using (var conn2 = new SqlConnection(cadenaConexion))
                        {
                            conn2.Open();
                            using (var transaccionSQL2 = conn2.BeginTransaction())
                            {
                                respuestaArchivos.ActualizarEstadoTransaccion(conn2, transaccionSQL2, transaccion.IdTransaccion, 9);

                                if (!respuestaArchivos.ValidaLoteTransaccionComprobante(lote))
                                {
                                    respuestaArchivos.ActualizarEncabezado(conn2, transaccionSQL2, lote, 500);
                                    respuestaArchivos.InsertEstadoLoteEncabezado(conn2, transaccionSQL2, lote, 500);
                                }
                                transaccionSQL2.Commit();
                            }
                        }
                    }


                    string destinoBase = Path.Combine(rutas.ProcesadosPath, Path.GetFileName(archivo));
                    string destinoFinal = destinoBase;
                    int contador = 1;

                    while (File.Exists(destinoFinal))
                    {
                        string nombre = Path.GetFileNameWithoutExtension(destinoBase);
                        string extension = Path.GetExtension(destinoBase);
                        destinoFinal = Path.Combine(rutas.ProcesadosPath, $"{nombre}_{contador}{extension}");
                        contador++;
                    }

                    File.Move(archivo, destinoFinal);



                    if (!respuestaArchivos.ValidaLoteTransaccionComprobante(lote))
                    {
                        StringBuilder listaCorreos = new StringBuilder();
                        var dsprocesador = new RespuestaArchivos();
                        dsprocesador.ListaCorreosEnvioClientes(lote);
                        string correo = "";

                        foreach (DataRow x in dsprocesador.ListaCorreosEnvioClientes(lote).Tables[0].Rows)
                        {
                            correo = x["correo"].ToString().Trim();

                            if (!string.IsNullOrEmpty(correo))
                            {
                                new ComprobanteLote().GenerarYEnviarReporte(lote, canal, correo.ToString());
                            }
                        }
                    }


                    if ((registrosNotificacionesRechazo != null) && (registrosNotificacionesRechazo.Count > 0) && (tipoArchivo == "RTAL"))
                    {
                        foreach (var notif in registrosNotificacionesRechazo)
                        {
                            NotificacionesCorreo(1, lote, notif.Mensaje);
                        }
                    }
                    registrosNotificacionesRechazo.Clear();

                    return ResultadoOperacion.Exito();
                }
                catch (Exception ex)
                {
                    if (!committed && transaccionSQL != null)
                    {
                        transaccionSQL.Rollback();
                    }
                    return ResultadoOperacion.Error("Error al procesar archivo: " + ex.Message);

                }
            }
        }

        private DataTable ConvertirBancoADataTable(List<RegistroBanco> registros)
        {
            var table = new DataTable();
            table.Columns.AddRange(new[] {
            new DataColumn("IdTransaccion", typeof(int)),
            new DataColumn("Referencia"),
            new DataColumn("NombreArchivo"),
            new DataColumn("TipoRespuesta"),
            new DataColumn("Nit"),
            new DataColumn("FechaTransmision"),
            new DataColumn("Secuencia"),
            new DataColumn("TipoRegistro"),
            new DataColumn("NitBeneficiario"),
            new DataColumn("NombreBeneficiario"),
            new DataColumn("CodigoBanco"),
            new DataColumn("NumeroCuenta"),
            new DataColumn("TipoCuentaLocal"),
            new DataColumn("TipoTransaccion"),
            new DataColumn("Valor"),
            new DataColumn("Concepto"),
            new DataColumn("CodigoRespuesta"),
            new DataColumn("NumeroCheque"),
            new DataColumn("FechaAplicacion")
        });

            foreach (var r in registros)
            {
                table.Rows.Add(r.IdTransaccion, r.Referencia, r.NombreArchivo, r.TipoRespuesta, r.Nit, r.FechaTransmision, r.Secuencia, r.TipoRegistro, r.NitBeneficiario,
                               r.NombreBeneficiario, r.CodigoBanco, r.NumeroCuenta, r.TipoCuentaLocal, r.TipoTransaccion, r.Valor, r.Concepto, r.CodigoRespuesta,
                               r.NumeroCheque, r.FechaAplicacion);
            }
            return table;
        }

        private DataTable ConvertirDetalleEstadoADataTable(List<LoteDetalleEstadoRegistro> registros)
        {
            var table = new DataTable();
            table.Columns.Add("LoteR027CAR", typeof(string));
            table.Columns.Add("SecuenciaR027SEC", typeof(int));
            table.Columns.Add("IdEstado", typeof(int));
            table.Columns.Add("Fecha");
            table.Columns.Add("Usuario", typeof(string));
            table.Columns.Add("Observacion", typeof(string));

            foreach (var r in registros)
                table.Rows.Add(r.Lote, r.Referencia, r.Estado, r.Fecha, r.Usuario, r.Observacion);

            return table;
        }

        private void EjecutarActualizacionLoteDetalle(SqlConnection conn, SqlTransaction tx, string lote, List<(int Referencia, int Estado)> items)
        {
            var dt = new DataTable();
            dt.Columns.Add("Referencia", typeof(int));
            dt.Columns.Add("Estado", typeof(int));

            foreach (var i in items)
                dt.Rows.Add(i.Referencia, i.Estado);

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "CREATE TABLE #TempActualizacion (Referencia NVARCHAR(50), Estado NVARCHAR(10));";
                cmd.CommandTimeout = 120;
                cmd.ExecuteNonQuery();
            }

            using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, tx))
            {
                bulk.DestinationTableName = "#TempActualizacion";
                bulk.WriteToServer(dt);
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"
                UPDATE h2hLoteDetalle
                SET estadoactualH2h = CAST(t.Estado AS INT)
                FROM h2hLoteDetalle h
                INNER JOIN #TempActualizacion t 
                    ON h.LoteR027CAR = @lote AND h.SecuenciaR027SEC = t.Referencia;";
                cmd.CommandTimeout = 120;
                cmd.Parameters.AddWithValue("@lote", lote);
                cmd.ExecuteNonQuery();
            }
        }

        private class LoteDetalleEstadoRegistro
        {
            public int Referencia, Estado;
            public string Lote, Usuario, Observacion, Fecha;
            //  public DateTime Fecha; 
        }

        private class NotificacionesRechazos
        {
            public int Canal;
            public string Lote, Mensaje;

        }

        private class ResultadoOperacion
        {
            public bool IsSuccess;
            public string Mensaje;
            // public DataTable Notificaciones;
            public static ResultadoOperacion Exito() => new ResultadoOperacion { IsSuccess = true };
            public static ResultadoOperacion Error(string m) => new ResultadoOperacion { IsSuccess = false, Mensaje = m };
        }

        private class RegistroBanco
        {
            public int IdTransaccion;
            public string Referencia, NombreArchivo, TipoRespuesta, Nit, FechaTransmision, Secuencia, TipoRegistro, NitBeneficiario, NombreBeneficiario, CodigoBanco,
            NumeroCuenta, TipoCuentaLocal, TipoTransaccion, Valor, Concepto, CodigoRespuesta, NumeroCheque, FechaAplicacion;
        }

        private RegistroBanco ParsearLinea(string linea, string tipo_Respuesta, string nombreArchivo)
        {
            return new RegistroBanco
            {
                NombreArchivo = nombreArchivo.ToString(),
                TipoRespuesta = tipo_Respuesta.ToString(),

                Nit = linea.Substring(0, 13).Trim(),
                FechaTransmision = linea.Substring(13, 8).Trim(),
                Secuencia = linea.Substring(21, 2).Trim(),

                TipoRegistro = linea.Substring(23, 1).Trim(),
                NitBeneficiario = linea.Substring(24, 15).Trim(),
                NombreBeneficiario = linea.Substring(39, 30).Trim(),

                CodigoBanco = linea.Substring(69, 9).Trim(),
                NumeroCuenta = linea.Substring(78, 17).Trim(),
                TipoCuentaLocal = linea.Substring(95, 1).Trim(),

                TipoTransaccion = linea.Substring(96, 2).Trim(),
                Valor = linea.Substring(98, 18).Trim(),
                Concepto = linea.Substring(116, 9).Trim(),
                Referencia = linea.Substring(125, 13).Trim(),
                CodigoRespuesta = linea.Substring(138, 3).Trim(),
                NumeroCheque = linea.Substring(141, 8).Trim(),
                FechaAplicacion = linea.Substring(149, 8).Trim()
            };
        }

        private (int IdTransaccion, string NombreArchivo)? ObtenerTransaccionRTAI(string lote, int canal, int id)
        {
            using (var conn = new SqlConnection(cadenaConexion))
            using (var cmd = new SqlCommand("SELECT TOP 1 IdTransaccion, NombreArchivo FROM h2hTransaccion WHERE Estado = 4 AND Lote = @lote AND CanalPago = @canal AND Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@lote", lote);
                cmd.Parameters.AddWithValue("@canal", canal);
                cmd.Parameters.AddWithValue("@id", id);
                conn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return (
                            IdTransaccion: reader.GetInt32(0),
                            NombreArchivo: reader.GetString(1)
                        );
                    }
                }
            }
            return null;
        }


        private (int IdTransaccion, string NombreArchivo)? ObtenerTransaccionRTAL(string lote, int canal, int id)
        {
            using (var conn = new SqlConnection(cadenaConexion))
            using (var cmd = new SqlCommand("SELECT TOP 1 IdTransaccion, NombreArchivo FROM h2hTransaccion WHERE Estado IN (6,7) AND Lote = @lote AND CanalPago = @canal AND Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@lote", lote);
                cmd.Parameters.AddWithValue("@canal", canal);
                cmd.Parameters.AddWithValue("@id", id);
                conn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return (
                            IdTransaccion: reader.GetInt32(0),
                            NombreArchivo: reader.GetString(1)
                        );
                    }
                }
            }
            return null;
        }


        private (string, string)? ObtenerEstadoCodigo(SqlConnection conn, SqlTransaction tx, string codigo)
        {
            var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT Estado, Descripcion FROM h2hRespuestaBancoBancolombiaCodigo WHERE Codigo = @codigo";
            cmd.CommandTimeout = 120;
            cmd.Parameters.AddWithValue("@codigo", codigo);
            using (var reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                    return (reader.GetString(0), reader.GetString(1));
            }
            return null;
        }

        private string MapearCodigoEstado(string estado)
        {
            switch (estado)
            {
                case "A":
                case "D":
                case "R":
                case "X":
                    return "402";
                case "E":
                    return "400";
                case "P":
                case "T":
                    return "401";
                default:
                    return "401";
            }
        }

        private (string PendientesPath, string ProcesadosPath)? ObtenerRutasCanal(int canal)
        {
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

        private void CrearDirectorioSiNoExiste(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }

        private void ActualizarEstadoTransaccion(SqlConnection conn, SqlTransaction tx, int idTransaccion, int estado)
        {
            var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE h2hTransaccion SET Estado = @Estado WHERE IdTransaccion = @id";
            cmd.CommandTimeout = 180;
            cmd.Parameters.AddWithValue("@id", idTransaccion);
            cmd.Parameters.AddWithValue("@Estado", estado);
            cmd.ExecuteNonQuery();
        }

        private void InsertEstadoLoteEncabezado(SqlConnection conn, SqlTransaction tx, string lote, int estado)
        {
            var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO h2hLoteEncabezadoEstado (LoteR026CAR, Condicion) VALUES (@lote, @estado )";
            cmd.CommandTimeout = 120;
            cmd.Parameters.AddWithValue("@lote", lote);
            cmd.Parameters.AddWithValue("@estado", estado);
            cmd.ExecuteNonQuery();
        }

        private void ActualizarEncabezado(SqlConnection conn, SqlTransaction tx, string lote, int estado)
        {
            var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "update h2hLoteEncabezado set estado = @Estado where LoteR026CAR = @lote";
            cmd.CommandTimeout = 120;
            cmd.Parameters.AddWithValue("@lote", lote);
            cmd.Parameters.AddWithValue("@estado", estado);
            cmd.ExecuteNonQuery();
        }


        public DataSet ListaCorreosEnvioClientes(string lote)
        {
            var dataset = new DataSet();
            try
            {
                using (var conn = new SqlConnection(cadenaConexion))
                {
                    string innerQuery = $@"Select * from openquery (Linkdb2, 'select C40NOM cliente, (trim(X07EMA) || ''@'' || trim(X07EM1) || ''.'' || trim(X07EM2) ||   (case trim(X07EM3) when '''' then '''' else ''.'' || trim(X07EM3) end) )Correo from  CLDPRD06.IDEINPROAS.siir026 lotes,  CLDPRD06.IDEINPROAS.siis07 correos,  CLDPRD06.IDEINPROAS.siic40p where R026CAR = ''" + lote + "'' and R026NID = X07NEM and R026NID = c40nid and X07EST = 1 and X07TUS = 4 and X07CPE != 0000')";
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
