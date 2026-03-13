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
    public class RespuestaArchivosBBVA
    {
        private readonly string cadenaConexion = "Password=Ideanetpru*;User ID=Ideanetpru;Initial Catalog=IDEANETPRU;Data Source=174.16.3.7";
        //private readonly string cadenaConexion = "Password=Fomento2024*;User ID=Ideanet;Initial Catalog=IDEANET;Data Source=174.16.3.7";

        public string ProcesarArchivoRTA(string lote, int canal, int id)
        {
            if (canal != 53) return "No hay canal de pago activo.";

            var respuestaArchivos = new RespuestaArchivos();


            var rutas = respuestaArchivos.ObtenerRutasCanal(canal);
            if (rutas == null) return "Error: No está creado el Canal de pago.";

            respuestaArchivos.CrearDirectorioSiNoExiste(rutas.Value.PendientesPath);
            respuestaArchivos.CrearDirectorioSiNoExiste(rutas.Value.ProcesadosPath);

            var transaccion = ObtenerTransaccionRTA(lote, canal, id);
            if (transaccion == null) return "No hay archivos disponibles para procesar en la carpeta pendiente para esta transaccion.";

            string nombreParcial = $"ANTIOQ00H2H_CO_{lote}-{canal}-{id.ToString("D2")}";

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
            var respuestaArchivos = new RespuestaArchivos();
            var lineas = File.ReadAllLines(archivo);
            if (lineas.Length == 0) return ResultadoOperacion.Error("El archivo está vacío.");

            var registrosBancoRC = new List<RegistroBancoRC>();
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
                        string tipoRespuesta = "";
                        string Estado = "";
                        ///Encabezado
                        if ((linea.Length == 170) && (linea.Substring(1, 3).Trim() == "110"))// Archivo Acus con errores
                        {
                            /// Acuse Nack

                            var registroRC = ParsearLineaRC(linea, tipoArchivo, Path.GetFileName(archivo));
                            registroRC.IdTransaccion = transaccion.IdTransaccion;
                            registrosBancoRC.Add(registroRC);


                            tipoRespuesta = "NACK";
                            Estado = "5";
                            new H2H().ActualizarEstadoEncabezado(lote, "301");

                            new H2H().InsertarEstadoDetallesinsec(lote, "402", "Proceso", "NACK TODO EL LOTE -" + registroRC.RechazoGeneral.ToString());
                            string querydup = "update h2hLoteDetalle set estadoactualH2h = '402',fechaestado = getdate()  where LoteR027CAR = '" + lote + "'  and IdCanalPago = " + canal + " and IdTransaccion = " + id + " ";

                            new H2H().EjecutarQuery(querydup);

                            string query;
                            query = "UPDATE h2hTransaccion SET  ";
                            query += " Estado ='" + Estado + "' , ";
                            query += " AckNack ='" + tipoRespuesta + "', ";  //
                            query += " FechaCargue = getdate(), ";
                            query += " MontoTotal = '" + registroRC.Valor.ToString().Trim() + "', ";  //
                            query += " NombreArchivoPagos ='" + Path.GetFileName(archivo) + "', ";
                            query += " EstadoPago ='" + registroRC.RechazoGeneral.ToString() + "', ";
                            query += " NumeroRegistros = '" + Convert.ToInt32(registroRC.NroTraslados.ToString().Trim()) + "'";
                            query += " WHERE IdTransaccion = " + transaccion.IdTransaccion;
                            new H2H().EjecutarQuery(query);

                        }
                        if ((linea.Length == 170) && (linea.Substring(1, 3).Trim() == "120"))
                        {
                            /// acuse ack

                            var registroRC = ParsearLineaRC(linea, tipoArchivo, Path.GetFileName(archivo));
                            registroRC.IdTransaccion = transaccion.IdTransaccion;
                            registrosBancoRC.Add(registroRC);

                            tipoRespuesta = "ACK";
                            Estado = "4";
                            new H2H().ActualizarEstadoEncabezado(lote, "300");

                            string query;
                            query = "UPDATE h2hTransaccion SET  ";
                            query += " Estado ='" + Estado + "' , ";
                            query += " AckNack ='" + tipoRespuesta + "', ";  //
                            query += " FechaCargue = getdate(), ";
                            query += " MontoTotal = '" + registroRC.Valor.ToString().Trim() + "', ";  //
                            query += " NombreArchivoPagos ='" + Path.GetFileName(archivo) + "', ";
                            query += " EstadoPago ='" + registroRC.RechazoGeneral.ToString() + "', ";
                            query += " NumeroRegistros = '" + Convert.ToInt32(registroRC.NroTraslados.ToString().Trim()) + "'";
                            query += " WHERE IdTransaccion = " + transaccion.IdTransaccion;
                            new H2H().EjecutarQuery(query);
                        }

                        //Detalle 
                        if ((linea.Length == 170) && (linea.Substring(1, 3).Trim() == "210"))
                        {
                            var registroTR = ParsearLineaTR(linea, Path.GetFileName(archivo));

                            registroTR.IdTransaccion = transaccion.IdTransaccion;

                            registrosBancoTR.Add(registroTR);

                            var estado = ObtenerEstadoCodigo(conn, transaccionSQL, registroTR.CodigoRespuesta);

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
                                    Referencia = int.Parse(registroTR.Referencia),
                                    Estado = int.Parse(codEstado),
                                    Fecha = formattedDate,
                                    Usuario = "Proceso",
                                    Observacion = $"{tipoArchivo} - {descripcion} - {registroTR.CodigoRespuesta}"
                                });
                                actualizaciones.Add((int.Parse(registroTR.Referencia), int.Parse(codEstado)));

                            }
                        }

                        if ((linea.Length == 170) && (linea.Substring(1, 3).Trim() == "220"))
                        {
                            var registroTR = ParsearLineaTR(linea, Path.GetFileName(archivo));

                            registroTR.IdTransaccion = transaccion.IdTransaccion;

                            registrosBancoTR.Add(registroTR);

                            var estado = ObtenerEstadoCodigo(conn, transaccionSQL, registroTR.CodigoRespuesta);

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
                                    Referencia = int.Parse(registroTR.Referencia),
                                    Estado = int.Parse(codEstado),
                                    Fecha = formattedDate,
                                    Usuario = "Proceso",
                                    Observacion = $"{tipoArchivo} - {descripcion} - {registroTR.CodigoRespuesta}"
                                });
                                actualizaciones.Add((int.Parse(registroTR.Referencia), int.Parse(codEstado)));

                            }
                        }
                        
                        //Detalle Respuesta ('      ' - Registro sin procesar. 'RXX' - Registro con devolución. 'AUTORIZADO': Registro exitoso.)
                        if ((linea.Length == 170) && (linea.Substring(1, 3).Trim() == "230"))
                        {
                            var registroTR = ParsearLineaTR(linea, Path.GetFileName(archivo));

                            registroTR.IdTransaccion = transaccion.IdTransaccion;

                            registrosBancoTR.Add(registroTR);

                            var estado = ObtenerEstadoCodigo(conn, transaccionSQL, registroTR.CodigoRespuesta);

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
                                    Referencia = int.Parse(registroTR.Referencia),
                                    Estado = int.Parse(codEstado),
                                    Fecha = formattedDate,
                                    Usuario = "Proceso",
                                    Observacion = $"{tipoArchivo} - {descripcion} - {registroTR.CodigoRespuesta}"
                                });
                                actualizaciones.Add((int.Parse(registroTR.Referencia), int.Parse(codEstado)));

                            }
                        }

                    }

                    var dtBancoRC = ConvertirBancoADataTableRC(registrosBancoRC);

                    using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, transaccionSQL))
                    {
                        bulk.BulkCopyTimeout = 180;
                        bulk.DestinationTableName = "h2hRespuestaDaviviendaRC";
                        bulk.WriteToServer(dtBancoRC);
                    }

                    var dtBancoTR = ConvertirBancoADataTableTR(registrosBancoTR);

                    using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, transaccionSQL))
                    {
                        bulk.BulkCopyTimeout = 180;
                        bulk.DestinationTableName = "h2hRespuestaDaviviendaTR";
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

                        foreach (DataRow x in dsprocesador.ListaCorreosEnvioClientes(lote).Tables[0].Rows)
                        {
                            correo = x["correo"].ToString().Trim();

                            if (!string.IsNullOrEmpty(correo))
                            {
                                new ComprobanteLote().GenerarYEnviarReporte(lote, canal, correo.ToString());
                            }
                        }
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

        private DataTable ConvertirBancoADataTableRC(List<RegistroBancoRC> registros)
        {
            var table = new DataTable();
            table.Columns.AddRange(new[] {
            new DataColumn("IdTransaccion", typeof(int)),
            new DataColumn("NombreArchivo"),
            new DataColumn("TipoRespuesta"),
            new DataColumn("Nit"),
            new DataColumn("CodigoServicio"),
            new DataColumn("CodigoSubServicio"),
            new DataColumn("Cuenta"),
            new DataColumn("TipoCuenta"),
            new DataColumn("Valor"),
            new DataColumn("NroTraslados"),
            new DataColumn("FechaProceso"),
            new DataColumn("HoraProceso"),
            new DataColumn("RechazoGeneral"),
            new DataColumn("RegistroCompleto")
        });

            foreach (var r in registros)
            {
                table.Rows.Add(r.IdTransaccion, r.NombreArchivo, r.TipoRespuesta, r.Nit, r.CodigoServicio, r.CodigoSubServicio, r.Cuenta, r.TipoCuenta,
                               r.Valor, r.NroTraslados, r.FechaProceso, r.HoraProceso, r.RechazoGeneral, r.RegistroCompleto);
            }
            return table;
        }

        private DataTable ConvertirBancoADataTableTR(List<RegistroBancoTR> registros)
        {
            var table = new DataTable();
            table.Columns.AddRange(new[] {
            new DataColumn("IdTransaccion", typeof(int)),
            new DataColumn("NombreArchivo"),
            new DataColumn("IdReferencia"),

            new DataColumn("Nit"),
            new DataColumn("Referencia"),
            new DataColumn("CuentaDestino"),
            new DataColumn("TipoCuenta"),
            new DataColumn("CodigoBanco"),
            new DataColumn("Valor"),
            new DataColumn("Talon"),

            new DataColumn("TipoIdentificacion"),
            new DataColumn("ValidarTraslados"),
            new DataColumn("CodigoRespuesta"),
            new DataColumn("MensajeRespuesta"),
            new DataColumn("ValorAcumulado"),

            new DataColumn("FechaAplicacion"),
            new DataColumn("OficinaRecaudo"),
            new DataColumn("Motivo")

        });

            foreach (var r in registros)
            {
                table.Rows.Add(r.IdTransaccion, r.NombreArchivo, r.IdReferencia, r.Nit, r.Referencia, r.CuentaDestino, r.TipoCuenta, r.CodigoBanco,
                               r.Valor, r.Talon, r.TipoIdentificacion, r.ValidarTraslados, r.CodigoRespuesta, r.MensajeRespuesta, r.ValorAcumulado, r.FechaAplicacion, r.OficinaRecaudo, r.Motivo);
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

        private class RegistroBancoRC
        {
            public int IdTransaccion;
            public string NombreArchivo, TipoRespuesta, Nit,
                CodigoServicio, CodigoSubServicio, Cuenta, TipoCuenta, Valor, NroTraslados, FechaProceso,
                HoraProceso, RechazoGeneral, RegistroCompleto;
        }

        private class RegistroBancoTR
        {
            public int IdTransaccion;
            public string NombreArchivo, IdReferencia, Nit,
                Referencia, CuentaDestino, TipoCuenta, CodigoBanco, Valor, Talon, TipoIdentificacion,
                ValidarTraslados, CodigoRespuesta, MensajeRespuesta, ValorAcumulado, FechaAplicacion, OficinaRecaudo, Motivo;
        }

        private RegistroBancoRC ParsearLineaRC(string linea, string tipo_Respuesta, string nombreArchivo)
        {
            return new RegistroBancoRC
            {
                NombreArchivo = nombreArchivo.ToString(),
                TipoRespuesta = tipo_Respuesta.ToString(),

                Nit = linea.Substring(2, 16).Trim(),
                CodigoServicio = linea.Substring(18, 4).Trim(),
                CodigoSubServicio = linea.Substring(22, 4).Trim(),

                Cuenta = linea.Substring(26, 16).Trim(),
                TipoCuenta = linea.Substring(42, 2).Trim(),
                Valor = linea.Substring(50, 16).Trim(),

                NroTraslados = linea.Substring(68, 6).Trim(),
                FechaProceso = linea.Substring(74, 8).Trim(),
                HoraProceso = linea.Substring(82, 6).Trim(),

                RechazoGeneral = linea.Substring(96, 2).Trim(),
                RegistroCompleto = linea.Substring(0).Trim()

            };
        }

        private RegistroBancoTR ParsearLineaTR(string linea, string nombreArchivo)
        {
            string texto = linea.Substring(18, 16).Trim();
            int numero;

            if (int.TryParse(texto, out numero))
            {
                texto = numero.ToString();

            }


            return new RegistroBancoTR
            {
                IdReferencia = texto.ToString(), /////////////actaulizar referencia 

                NombreArchivo = nombreArchivo.ToString(),

                Nit = linea.Substring(2, 16).Trim(),
                Referencia = linea.Substring(18, 16).Trim(),
                CuentaDestino = linea.Substring(34, 16).Trim(),

                TipoCuenta = linea.Substring(50, 2).Trim(),
                CodigoBanco = linea.Substring(52, 6).Trim(),
                Valor = linea.Substring(58, 16).Trim(),

                Talon = linea.Substring(76, 6).Trim(),
                TipoIdentificacion = linea.Substring(82, 2).Trim(),
                ValidarTraslados = linea.Substring(84, 1).Trim(),

                CodigoRespuesta = linea.Substring(85, 4).Trim(),
                MensajeRespuesta = linea.Substring(89, 40).Trim(),
                ValorAcumulado = linea.Substring(129, 8).Trim(),
                FechaAplicacion = linea.Substring(155, 4).Trim(),
                OficinaRecaudo = linea.Substring(159, 4).Trim(),
                Motivo = linea.Substring(163, 7).Trim()
            };
        }

        private (int IdTransaccion, string NombreArchivo)? ObtenerTransaccionRTA(string lote, int canal, int id)
        {
            using (var conn = new SqlConnection(cadenaConexion))
            using (var cmd = new SqlCommand("SELECT TOP 1 IdTransaccion, NombreArchivo FROM h2hTransaccion WHERE Estado IN (3,6) AND Lote = @lote AND CanalPago = @canal AND Id = @id", conn))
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
            //cmd.CommandText = "SELECT Estado, Descripcion FROM h2hRespuestaDaviviendaCodigo WHERE Codigo = @codigo";
            cmd.CommandText = "SELECT Estado, Descripcion FROM h2hRespuestaDaviviendaCodigo WHERE Codigo = @codigo UNION ALL SELECT 'R' AS Estado, 'Rechazo 9998' AS Descripcion WHERE NOT EXISTS (SELECT 1 FROM h2hRespuestaDaviviendaCodigo WHERE Codigo = @codigo)";
            cmd.CommandTimeout = 120;
            cmd.Parameters.AddWithValue("@codigo", codigo);
            using (var reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                    return (reader.GetString(0), reader.GetString(1));
            }
            return ("9998", "Rechazo 9998");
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


    }
}
