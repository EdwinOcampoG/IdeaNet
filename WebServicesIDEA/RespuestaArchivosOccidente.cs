using iTextSharp.text.pdf.parser;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Diagnostics.Eventing.Reader;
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
using Path = System.IO.Path;

namespace WebServicesIDEA
{

    public class RespuestaArchivosOccidente
    {
        // public OleDbConnection conn = new OleDbConnection();

        private readonly string cadenaConexion;


        public string ProcesarAcuce(string lote, int canal, int id)
        {
            // Canal 55 Occidente

            if (canal == 55)
            {
                DataController dataController = new DataController();
                string cadenaConexion = dataController.CadenaSQLPru();
                cadenaConexion = cadenaConexion.Replace("Provider=SQLOLEDB.1;", "");


                var respuestaArchivos = new RespuestaArchivos();
                string tipoRespuesta;
                string Estado;
                string parteNombre;
               
                var rutas = respuestaArchivos.ObtenerRutasCanal(canal);
                if (rutas == null) return "Error: No está creado el Canal de pago.";

                respuestaArchivos.CrearDirectorioSiNoExiste(rutas.Value.PendientesPath);
                respuestaArchivos.CrearDirectorioSiNoExiste(rutas.Value.ProcesadosPath);

                string query;
                string[] lines;

                /////
                using (var conn = new SqlConnection(cadenaConexion))
                using (var cmd = new SqlCommand(@"
                                    SELECT IdTransaccion, NombreArchivo 
                                    FROM h2hTransaccion 
                                    WHERE Estado = 3 
                                      AND Lote = @Lote 
                                      AND CanalPago = @Canal 
                                      AND Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Lote", lote);
                    cmd.Parameters.AddWithValue("@Canal", canal);
                    cmd.Parameters.AddWithValue("@Id", id);

                    conn.Open();
                    var dt = new DataTable();

                    using (var da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }


                    if (dt.Rows.Count > 0)
                    {
                        parteNombre = @"ACK." + lote.ToString() + "-" + canal.ToString() + "-" + id.ToString("D2");
                        var archivos = Directory.GetFiles(rutas.Value.PendientesPath, $"{parteNombre}*.txt");

                        if (archivos.Length > 0)
                        {
                            foreach (var archivo in archivos)
                            {
                                lines = System.IO.File.ReadAllLines(archivo);
                                foreach (string line in lines)
                                {
                                    if (!string.IsNullOrWhiteSpace(line))
                                    {
                                        string[] campos = line.Split('|');
                                        string montoTotal = campos[0].Trim();
                                        string registros = campos[1].Trim();
                                        string fechaCargue = campos[2].Trim();
                                        string nroAcuerdo = campos[3].Trim();
                                        string nombreArchivo = campos[4].Trim();
                                        string nroControl = campos[5].Trim();
                                        string estadoACK = campos[6].Trim();
                                        string causal = campos[7].Trim();

                                        if (estadoACK == "EXITOSO")
                                        {
                                            tipoRespuesta = "ACK";
                                            Estado = "4";
                                            new H2H().ActualizarEstadoEncabezado(lote, "300");
                                        }
                                        else
                                        {
                                            tipoRespuesta = "NACK";
                                            Estado = "5";
                                            new H2H().ActualizarEstadoEncabezado(lote, "301");

                                            new H2H().InsertarEstadoDetallesinsec(lote, "402", "Proceso", "NACK TODO EL LOTE -" + causal);
                                            string querydup = "update h2hLoteDetalle set estadoactualH2h = '402',fechaestado = getdate()  where LoteR027CAR = '" + lote + "'  and IdCanalPago = " + canal + " and IdTransaccion = " + id + " ";
                                            new H2H().EjecutarQuery(querydup);
                                        }

                                        query = "UPDATE h2hTransaccion SET  ";
                                        query += " Estado ='" + Estado + "' , ";
                                        query += " AckNack ='" + tipoRespuesta + "', ";  //
                                        query += " FechaCargue = getdate(), ";
                                        query += " MontoTotal = '" + montoTotal + "', ";  //
                                        query += " NombreArchivoPagos ='" + System.IO.Path.GetFileName(archivo) + "', ";
                                        query += " EstadoPago ='" + estadoACK + "', ";
                                        query += " NumeroRegistros = '" + Convert.ToInt32(registros) + "'";
                                        query += " WHERE IdTransaccion = " + (dt.Rows[0]["IdTransaccion"]).ToString();
                                        new H2H().EjecutarQuery(query);

                                        string origen = rutas.Value.PendientesPath +"\\"+ System.IO.Path.GetFileName(archivo);
                                        string destino = rutas.Value.ProcesadosPath +"\\"+ System.IO.Path.GetFileName(archivo);

                                        if (File.Exists(destino))
                                        {
                                            string destino2 = rutas.Value.ProcesadosPath + "COPIA" + System.IO.Path.GetFileName(archivo);
                                            // File.Delete(destino2); // Opcional: eliminar el archivo destino existente
                                            File.Move(origen, destino2);
                                        }
                                        else
                                        {
                                            File.Move(origen, destino);
                                        }
                                        // daCanalPago.Dispose();
                                        cmd.Dispose();
                                        return "Archivo procesado con éxito.";
                                    }
                                    else
                                    {
                                        //  daCanalPago.Dispose();
                                        cmd.Dispose();
                                        return "Error archivo sin informacion";

                                    }
                                }
                            }
                        }


                    }
                    else
                    {
                        // daCanalPago.Dispose();
                        cmd.Dispose();
                        return "No hay archivos disponibles para procesar para el lote.";
                    }

                    
                }

       
            }
            return "No hay canal de pago activo";
        }


        public string ProcesarArchivoRTA(string lote, int canal, int id)
        {
            // Canal 55 Occidente

            if (canal != 55) return "No hay canal de pago activo.";

            var respuestaArchivos = new RespuestaArchivos();


            var rutas = respuestaArchivos.ObtenerRutasCanal(canal);
            if (rutas == null) return "Error: No está creado el Canal de pago.";

            respuestaArchivos.CrearDirectorioSiNoExiste(rutas.Value.PendientesPath);
            respuestaArchivos.CrearDirectorioSiNoExiste(rutas.Value.ProcesadosPath);


            var transaccion = ObtenerTransaccionRTA(lote, canal, id);
            if (transaccion == null) return "No hay archivos disponibles para procesar en la carpeta pendiente para esta transaccion.";

            string nombreParcial = $"{lote}-{canal}-{id.ToString("D2")}";

            var archivos = Directory.GetFiles(rutas.Value.PendientesPath, $"{nombreParcial}*.txt").OrderBy(f => f).ToArray();

            if (archivos.Length > 0)
            {
                foreach (var archivo in archivos)
                {
                    var resultado = ProcesarArchivoPlano("RTA", lote, canal, id, archivo, transaccion.Value, rutas.Value);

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
            DataController dataController = new DataController();
            string cadenaConexion = dataController.CadenaSQLPru();
            cadenaConexion = cadenaConexion.Replace("Provider=SQLOLEDB.1;", "");

            var respuestaArchivos = new RespuestaArchivos();
            var lineas = File.ReadAllLines(archivo);
            if (lineas.Length == 0) return ResultadoOperacion.Error("El archivo está vacío.");

           // var registrosBancoRC = new List<RegistroBancoRC>();
            var registrosBancoTR = new List<RegistroBancoTR>();
            var registrosDetalleEstado = new List<LoteDetalleEstadoRegistro>();
            var registrosNotificacionesRechazo = new List<NotificacionesRechazos>();
            var actualizaciones = new List<(int Referencia, int Estado)>();

            using (var conn = new SqlConnection(cadenaConexion))
            {
                conn.Open();
                var transaccionSQL = conn.BeginTransaction();
                bool committed = false;
                try
                {
                    foreach (var linea in lineas)
                    {                       
                        string[] partes = linea.Split('|');
                                               
                        if ((partes.Length == 39) && (linea.Substring(0, 1).Trim() == "2")) // Registros,  falta definir cuantos campos.
                        {
                            var registroTR = ParsearLineaTR(linea, Path.GetFileName(archivo));

                            registroTR.IdTransaccion = transaccion.IdTransaccion;

                            registrosBancoTR.Add(registroTR);

                            var estado = ObtenerEstadoCodigo(conn, transaccionSQL, registroTR.EstadoPago);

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
                                        Mensaje = "RTAL - RECHAZADO - " + codEstado + " - " + descripcion + " - " + registroTR.Nit.ToString().Trim() + " - " + registroTR.Valor.ToString().Trim()
                                    });
                                }

                                registrosDetalleEstado.Add(new LoteDetalleEstadoRegistro
                                {
                                    Lote = lote,
                                    Referencia = int.Parse(registroTR.IdReferencia),
                                    Estado = int.Parse(codEstado),
                                    Fecha = formattedDate,
                                    Usuario = "Proceso",
                                    Observacion = $"{tipoArchivo} - {descripcion} - {registroTR.EstadoPago}"
                                });
                                actualizaciones.Add((int.Parse(registroTR.IdReferencia), int.Parse(codEstado)));

                            }
                        }
                        else if  (linea.Substring(0, 1).Trim() == "2")
                        {
                            respuestaArchivos.NotificacionesCorreo(1, lote, "ERROR AL PROCESAR EL REGISTRO NO TIENE TODAS LOS CAMPOS - " + linea.Length.ToString() + " - - " + linea.ToString());
                        }
                    }                

                    var dtBancoTR = ConvertirBancoADataTableTR(registrosBancoTR);

                    using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, transaccionSQL))
                    {
                        bulk.BulkCopyTimeout = 180;
                        bulk.DestinationTableName = "h2hRespuestaOccidente";
                        bulk.WriteToServer(dtBancoTR);
                    }
                    // Detalle lote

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

                    respuestaArchivos.ActualizarEstadoTransaccion(conn, transaccionSQL, transaccion.IdTransaccion, 6);

                    transaccionSQL.Commit();
                    committed = true;

                    if (!respuestaArchivos.ValidaLoteTransaccion(lote, canal))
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

                        //foreach (DataRow x in dsprocesador.ListaCorreosEnvioClientes(lote).Tables[0].Rows)
                        //{
                        //    correo = x["correo"].ToString().Trim();

                        //    if (!string.IsNullOrEmpty(correo))
                        //    {
                        //        new ComprobanteLote().GenerarYEnviarReporte(lote, canal, correo.ToString());
                        //    }
                        //}
                    }

                    if ((registrosNotificacionesRechazo != null) && (registrosNotificacionesRechazo.Count > 0))
                    {
                        foreach (var notif in registrosNotificacionesRechazo)
                        {
                            respuestaArchivos.NotificacionesCorreo(1, lote, notif.Mensaje);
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


        private DataTable ConvertirBancoADataTableTR(List<RegistroBancoTR> registros)
        {         
            var table = new DataTable();
            table.Columns.AddRange(new[] {
            new DataColumn("IdTransaccion", typeof(int)),
            new DataColumn("NombreArchivo"),
            new DataColumn("IdReferencia"),
            new DataColumn("FechaTransmision"),
        
            new DataColumn("NitBeneficiario"),
            new DataColumn("TipoIdentificacion"),
            new DataColumn("NombreBeneficiario"),
            new DataColumn("TipoCuenta"),
            new DataColumn("NumeroCuenta"),
            new DataColumn("CodigoBanco"),
            new DataColumn("Valor"),                    
           
            new DataColumn("EstadoPago"),
            new DataColumn("CodigoRechazo"),
            new DataColumn("CausalRechazo")
        });

            foreach (var r in registros)
            {
                table.Rows.Add(r.IdTransaccion, r.NombreArchivo, r.IdReferencia, r.Fecha, r.Nit, r.TipoIdentificacion, r.Beneficiario,  r.TipoCuenta, r.CuentaDestino, r.CodigoBanco,
                               r.Valor, r.EstadoPago, r.CodigoRechazo, r.CausalRechazo);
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



        private class RegistroBancoTR
        {
            public int IdTransaccion;
            public string NombreArchivo, IdReferencia, Fecha, 
                Nit,TipoIdentificacion, Beneficiario,
                CuentaDestino, TipoCuenta, CodigoBanco, Valor,                
                EstadoPago, CausalRechazo, CodigoRechazo;
        }


        private RegistroBancoTR ParsearLineaTR(string linea, string nombreArchivo)
        {
            string[] campos = linea.Split('|');

            string texto = campos[34].Trim().Trim();
            int numero;

            if (int.TryParse(texto, out numero))
            {
                texto = numero.ToString();
            }

            return new RegistroBancoTR
            {
                NombreArchivo = nombreArchivo.ToString(),
                IdReferencia = texto.ToString(),

                Fecha = campos[26].Trim(),

                TipoIdentificacion = campos[17].Trim(),
                Nit = campos[16].Trim(),
                Beneficiario=campos[15].Trim(),
                
                CuentaDestino = campos[18].Trim(),
                TipoCuenta = campos[19].Trim(),
                CodigoBanco = campos[20].Trim(),
                Valor = campos[25].Trim(),          
                
                EstadoPago = campos[31].Trim(),
                              
                CausalRechazo = campos[32].Trim(),
                CodigoRechazo = campos[33].Trim()
            };
        }

        private (int IdTransaccion, string NombreArchivo)? ObtenerTransaccionRTA(string lote, int canal, int id)
        {
            DataController dataController = new DataController();
            string cadenaConexion = dataController.CadenaSQLPru();

            cadenaConexion = cadenaConexion.Replace("Provider=SQLOLEDB.1;", "");
            using (var conn = new SqlConnection(cadenaConexion))
            using (var cmd = new SqlCommand("SELECT TOP 1 IdTransaccion, NombreArchivo FROM h2hTransaccion WHERE Estado IN (3,4,6) AND Lote = @lote AND CanalPago = @canal AND Id = @id", conn))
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
            
            cmd.CommandText = "SELECT Estado, Descripcion FROM h2hRespuestaOccidenteCodigo WHERE Codigo = @codigo ";
            cmd.CommandTimeout = 120;
            cmd.Parameters.AddWithValue("@codigo", codigo);
            using (var reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                return (reader.GetString(0), reader.GetString(1));
            }
            return ("--", "--");
        }

        private string MapearCodigoEstado(string estado)
        {
            switch (estado)
            {
                case "E":
                case "A":
                case "C":
                case "X":
                case "V":
                    return "402";
                case "R":
                    return "400";
                case "P":
                case "D":
                case "U":
                    return "401";
                default:
                    return "401";
            }
        }

    }

}
