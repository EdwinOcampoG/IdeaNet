
using Org.BouncyCastle.Asn1.X500;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Drawing;
using System.EnterpriseServices;
using System.IO;
using System.Windows.Forms;
using ClosedXML.Excel;


namespace WebServicesIDEA
{
    public class ProcesadorOrdenBulk
    {
        private readonly string cadenaConexion;

        public ProcesadorOrdenBulk()
        {
            DataController dataController = new DataController();
            cadenaConexion = dataController.CadenaSQLPru();
            cadenaConexion = cadenaConexion.Replace("Provider=SQLOLEDB.1;", "");
        }

        public class OrdenRequest
        {
            public decimal Orden { get; set; }
            public decimal Convenio { get; set; }
            public string Radicado { get; set; }
            public string Contrato { get; set; }
            public string Asesor { get; set; }
            public List<ConvocatoriaItem> Convocatorias { get; set; }

        }

        public class ConvocatoriaItem
        {
            public int Convocatoria { get; set; }
            public int NroRegistros { get; set; }
            public decimal ValorTotal { get; set; }
        }


        public string ProcesarOrden(OrdenRequest request)
        {
            using (SqlConnection conn = new SqlConnection(cadenaConexion))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();

                string nombreArchivo = request.Orden + ".xlsx";

                try
                {
                    DataTable dtExcel = LeerExcel(nombreArchivo);

                    string validacion = ValidarEstructura(dtExcel);

                    if (validacion != "OK")
                        throw new Exception(validacion);

                    string validacionDatos = ValidarDatosExcel(dtExcel);

                    if (validacionDatos != "OK")
                        throw new Exception(validacionDatos);

                    int idEncabezado = InsertarEncabezado(
                        conn,
                        transaction,
                        request.Orden,
                        request.Convenio,
                        request.Radicado,
                        request.Contrato,
                        request.Asesor
                    );

                    DataTable dtConvocatoria = ConvertirConvocatorias(request.Convocatorias, request.Orden);

                    BulkInsertConvocatoria(conn, transaction, dtConvocatoria);

                    DataTable dtDetalle = PrepararDetalle(dtExcel, request.Orden);

                    BulkInsert(conn, transaction, dtDetalle);

                    DataTable dtDetalleEstado = PrepararDetalleEstado(dtExcel, request.Orden, request.Asesor);

                    BulkInsertEstado(conn, transaction, dtDetalleEstado);

                    ValidarTotales(conn, transaction, request.Orden);

                    transaction.Commit();

                    MoverArchivoProcesado(nombreArchivo);

                    return "Carga masiva exitosa";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return ex.Message;
                }
            }
        }

        private DataTable ConvertirConvocatorias(List<ConvocatoriaItem> convocatorias, decimal orden)
        {
            DataTable dt = new DataTable();

            dt.Columns.Add("Orden", typeof(decimal));
            dt.Columns.Add("Convocatoria", typeof(int));
            dt.Columns.Add("NroRegistros", typeof(int));
            dt.Columns.Add("ValorTotal", typeof(decimal));

            foreach (var item in convocatorias)
            {
                dt.Rows.Add(
                    orden,
                    item.Convocatoria,
                    item.NroRegistros,
                    item.ValorTotal
                );
            }
            return dt;
        }


        //private DataTable LeerExcel(string Archivo)
        //{
        //    string ruta = Path.Combine(@"F:\H2HConvenio\Ordenes\Pendientes", Archivo);

        //    if (!File.Exists(ruta))
        //        throw new Exception("Archivo no encontrado");

        //    string conexionExcel =
        //        $"Provider=Microsoft.ACE.OLEDB.12.0;" +
        //        $"Data Source={ruta};" +
        //        $"Extended Properties=\"Excel 12.0 Xml;HDR=YES\";";



        //    using (OleDbConnection conn = new OleDbConnection(conexionExcel))
        //    {
        //        conn.Open();

        //        DataTable esquema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
        //        string hoja = esquema.Rows[0]["TABLE_NAME"].ToString();

        //        OleDbDataAdapter adapter = new OleDbDataAdapter($"SELECT * FROM [{hoja}]", conn);
        //        DataTable dt = new DataTable();
        //        adapter.Fill(dt);

        //        return dt;
        //    }
        //}

       
private DataTable LeerExcel(string archivo)
    {
        string ruta = Path.Combine(@"F:\H2HConvenio\Ordenes\Pendientes", archivo);

        if (!File.Exists(ruta))
            throw new Exception("Archivo no encontrado");

        DataTable dt = new DataTable();

        using (var workbook = new XLWorkbook(ruta))
        {
            var worksheet = workbook.Worksheet(1);
            bool firstRow = true;

            foreach (var row in worksheet.RowsUsed())
            {
                if (firstRow)
                {
                    foreach (var cell in row.Cells())
                        dt.Columns.Add(cell.Value.ToString());

                    firstRow = false;
                }
                else
                {
                    DataRow dataRow = dt.NewRow();

                    int i = 0;
                    foreach (var cell in row.Cells(1, dt.Columns.Count))
                    {
                        dataRow[i] = cell.Value;
                        i++;
                    }

                    dt.Rows.Add(dataRow);
                }
            }
        }

        return dt;
    }

    private string ValidarEstructura(DataTable dt)
        {
           
            string[] columnasEsperadas = { "No", "Tipo de Doc", "Documento", "Primer apellido", "Segundo apellido", "Primer Nombre", "Segundo Nombre", "Valor sostenimiento", "Débito automático", "Valor a consignar", "Institución de educacion superior", "Número solicitud", "Convocatoria", "Periodo académico", "Comuna", "Celular", "Encargo", "Convenio SIIF", "TipoCuenta", "IdBanco", "NroCuenta" };

            foreach (var col in columnasEsperadas)
            {
                if (!dt.Columns.Contains(col))
                    return $"Falta la columna: {col}";
            }

            if (dt.Rows.Count == 0)
                return "El archivo está vacío.";

            return "OK";
        }

        private string ValidarDatosExcel(DataTable dt)
        {
            List<string> errores = new List<string>();

            // Columnas que SI pueden venir vacías
            HashSet<string> columnasOpcionales = new HashSet<string>()
    {
        "Segundo apellido",
        "Segundo Nombre",
        "Primer apellido"
    };

            foreach (DataRow row in dt.Rows)
            {
                int fila = dt.Rows.IndexOf(row) + 2; // +2 porque Excel inicia en fila 2 (encabezado)

                foreach (DataColumn col in dt.Columns)
                {
                    if (!columnasOpcionales.Contains(col.ColumnName))
                    {
                        if (row[col] == DBNull.Value || string.IsNullOrWhiteSpace(row[col].ToString()))
                        {
                            errores.Add($"Fila {fila}: La columna '{col.ColumnName}' es obligatoria.");
                        }
                    }
                }
            }

            if (errores.Count > 0)
                return string.Join("\n", errores);

            return "OK";
        }

        private int InsertarEncabezado(SqlConnection conn, SqlTransaction transaction,
            decimal orden, decimal convenio, string radicado, string contrato, string asesor)
        {
            DateTime fecha = DateTime.Now;

            string sql = @"INSERT INTO cnvOrdenEncabezado 
                       (Orden, Fecha, Convenio, Radicado, Contrato, Asesor, Estado)                       
                       VALUES (@Orden, @Fecha, @Convenio, @Radicado, @Contrato, @Asesor, @estado)";

            using (SqlCommand cmd = new SqlCommand(sql, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@Orden", orden);
                cmd.Parameters.AddWithValue("@Fecha", fecha);
                cmd.Parameters.AddWithValue("@Convenio", convenio);
                cmd.Parameters.AddWithValue("@Radicado", radicado);
                cmd.Parameters.AddWithValue("@Contrato", contrato);
                cmd.Parameters.AddWithValue("@Asesor", asesor);
                cmd.Parameters.AddWithValue("@Estado", 1);

                cmd.ExecuteNonQuery();
                return 1;
            }
        }

        private void BulkInsertConvocatoria(SqlConnection conn, SqlTransaction transaction, DataTable dt)
        {
            using (SqlBulkCopy bulkCopy = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, transaction))
            {
                bulkCopy.DestinationTableName = "cnvOrdenConvocatoria";

                bulkCopy.ColumnMappings.Add("Orden", "Orden");
                bulkCopy.ColumnMappings.Add("Convocatoria", "Convocatoria");
                bulkCopy.ColumnMappings.Add("NroRegistros", "NroRegistros");
                bulkCopy.ColumnMappings.Add("ValorTotal", "ValorTotal");

                bulkCopy.WriteToServer(dt);
            }
        }

        private DataTable PrepararDetalle(DataTable dtExcel, decimal orden)
        {
            DataTable dt = new DataTable();

            dt.Columns.Add("Orden", typeof(decimal));
            dt.Columns.Add("IdTransaccion", typeof(int));
            dt.Columns.Add("Convocatoria", typeof(int));
            dt.Columns.Add("No", typeof(int));
            dt.Columns.Add("TipoDocumento", typeof(string));
            dt.Columns.Add("Documento", typeof(decimal));
            dt.Columns.Add("NombreCliente", typeof(string));

            dt.Columns.Add("ValorBruto", typeof(decimal));
            dt.Columns.Add("ValorDeduciones", typeof(decimal));
            dt.Columns.Add("ValorAPagar", typeof(decimal));

            dt.Columns.Add("Universidad", typeof(string));
            dt.Columns.Add("NroSolicitud", typeof(decimal));
            dt.Columns.Add("Periodo", typeof(string));
            dt.Columns.Add("Comuna", typeof(string));
            dt.Columns.Add("Celular", typeof(string));
            dt.Columns.Add("Encargo", typeof(decimal));

            dt.Columns.Add("TipoCuenta", typeof(string));
            dt.Columns.Add("IdBanco", typeof(int));
            dt.Columns.Add("NroCuenta", typeof(decimal));

            dt.Columns.Add("EstadoActual", typeof(int));


            //"No", "Tipo de Doc", "Documento", "Primer apellido", "Segundo apellido", "Pimer Nombre", "Segundo Nombre",
            //"Valor sostenimiento", "Débito automático", "Valor a consignar", "Institución de educacion superior", "Número solicitud", "Convocatoria", 
            //    "Periodo académico", "Comuna", "Celular", "Encargo", "Convenio SIIF", "TipoCuenta", "IdBanco", "NroCuenta"

            foreach (DataRow row in dtExcel.Rows)
            {
                string nombreCliente = row["Primer Nombre"].ToString().Trim() + " " + row["Segundo Nombre"].ToString().Trim() + " " + row["Primer apellido"].ToString().Trim() + " " + row["Segundo apellido"].ToString().Trim();

                dt.Rows.Add(
                    orden,
                    1,
                    Convert.ToInt64(row["Convocatoria"].ToString()),
                    Convert.ToInt64(row["No"].ToString()),
                    row["Tipo de Doc"].ToString(),
                    Convert.ToDecimal(row["Documento"].ToString()),
                    nombreCliente,

                    Convert.ToDecimal(row["Valor sostenimiento"]),
                    Convert.ToDecimal(row["Débito automático"]),
                    Convert.ToDecimal(row["Valor a consignar"]),

                    row["Institución de educacion superior"].ToString(),
                    Convert.ToDecimal(row["Número solicitud"].ToString()),

                    row["Periodo académico"].ToString(),
                    row["Comuna"].ToString(),
                    row["Celular"].ToString(),
                    Convert.ToDecimal(row["Encargo"].ToString()),

                   row["TipoCuenta"].ToString(),
                   Convert.ToInt64(row["IdBanco"].ToString()),
                   Convert.ToDecimal(row["NroCuenta"].ToString()),
                   1

                );
            }

            return dt;
        }


        private DataTable PrepararDetalleEstado(DataTable dtExcel, decimal orden, string asesor)
        {
            DataTable dt = new DataTable();

            dt.Columns.Add("Orden", typeof(decimal));
            dt.Columns.Add("No", typeof(int));
            dt.Columns.Add("IdEstado", typeof(int));
            dt.Columns.Add("Fecha", typeof(DateTime));
            dt.Columns.Add("Usuario", typeof(string));
            dt.Columns.Add("Observacion", typeof(string));  

            foreach (DataRow row in dtExcel.Rows)
            {
               
                dt.Rows.Add(
                    orden,
                    Convert.ToInt64(row["No"].ToString()),
                    1,
                    DateTime.Now,
                    asesor,
                    "Carga Inicial"                   
                );
            }

            return dt;
        }

        private void MoverArchivoProcesado(string nombreArchivo)
        {
            string carpetaOrigen = @"F:\H2HConvenio\Ordenes\Pendientes";
            string carpetaDestino = @"F:\H2HConvenio\Ordenes\Procesados";

            if (!Directory.Exists(carpetaDestino))
                Directory.CreateDirectory(carpetaDestino);

            string rutaOrigen = Path.Combine(carpetaOrigen, nombreArchivo);
            string rutaDestino = Path.Combine(carpetaDestino, nombreArchivo);

            if (File.Exists(rutaOrigen))
            {
                if (File.Exists(rutaDestino))
                    File.Delete(rutaDestino); // evita error si ya existe

                File.Move(rutaOrigen, rutaDestino);
            }
        }
        private void ValidarTotales(SqlConnection conn, SqlTransaction transaction, decimal orden)
        {
            string sql = @"
        SELECT 
            c.Convocatoria,
            c.NroRegistros AS RegistrosConvocatoria,
            COUNT(d.Convocatoria) AS RegistrosDetalle,
            c.ValorTotal AS ValorConvocatoria,
            ISNULL(SUM(d.ValorAPagar),0) AS ValorDetalle
        FROM cnvOrdenConvocatoria c
        LEFT JOIN cnvOrdenDetalle d 
            ON c.Orden = d.Orden 
            AND c.Convocatoria = d.Convocatoria
        WHERE c.Orden = @Orden
        GROUP BY 
            c.Convocatoria,
            c.NroRegistros,
            c.ValorTotal
        HAVING 
            c.NroRegistros <> COUNT(d.Convocatoria)
            OR
            c.ValorTotal <> ISNULL(SUM(d.ValorAPagar),0)
    ";

            using (SqlCommand cmd = new SqlCommand(sql, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@Orden", orden);

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.HasRows)
                    {
                        List<string> errores = new List<string>();

                        while (dr.Read())
                        {
                            int convocatoria = dr.GetInt32(0);
                            int regConv = dr.GetInt32(1);
                            int regDet = dr.GetInt32(2);
                            decimal valConv = dr.GetDecimal(3);
                            decimal valDet = dr.GetDecimal(4);

                            errores.Add(
                                $"Convocatoria {convocatoria}: " +
                                $"Registros Conv={regConv} Det={regDet}, " +
                                $"Valor Conv={valConv} Det={valDet}"
                            );
                        }

                        throw new Exception(
                            "Se encontraron inconsistencias entre el número de registros y los valores registrados frente a los totales reportados en las convocatorias:\n" + string.Join("\n", errores)
                        );
                    }
                }
            }
        }

        private void BulkInsert(SqlConnection conn, SqlTransaction transaction, DataTable dt)
        {
            using (SqlBulkCopy bulkCopy = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, transaction))
            {
                bulkCopy.DestinationTableName = "cnvOrdenDetalle";

                bulkCopy.ColumnMappings.Add("Orden", "Orden");
                bulkCopy.ColumnMappings.Add("IdTransaccion", "IdTransaccion");
                bulkCopy.ColumnMappings.Add("Convocatoria", "Convocatoria");
                bulkCopy.ColumnMappings.Add("No", "No");
                bulkCopy.ColumnMappings.Add("TipoDocumento", "TipoDocumento");
                bulkCopy.ColumnMappings.Add("Documento", "Documento");
                bulkCopy.ColumnMappings.Add("NombreCliente", "NombreCliente");

                bulkCopy.ColumnMappings.Add("ValorBruto", "ValorBruto");
                bulkCopy.ColumnMappings.Add("ValorDeduciones", "ValorDeduciones");
                bulkCopy.ColumnMappings.Add("ValorAPagar", "ValorAPagar");

                bulkCopy.ColumnMappings.Add("Universidad", "Universidad");
                bulkCopy.ColumnMappings.Add("NroSolicitud", "NroSolicitud");
                bulkCopy.ColumnMappings.Add("Periodo", "Periodo");
                bulkCopy.ColumnMappings.Add("Comuna", "Comuna");

                bulkCopy.ColumnMappings.Add("Celular", "Celular");
                bulkCopy.ColumnMappings.Add("Encargo", "Encargo");
                bulkCopy.ColumnMappings.Add("TipoCuenta", "TipoCuenta");
                bulkCopy.ColumnMappings.Add("NroCuenta", "NroCuenta");
                bulkCopy.ColumnMappings.Add("IdBanco", "IdBanco");
                bulkCopy.ColumnMappings.Add("EstadoActual", "EstadoActual");

                bulkCopy.WriteToServer(dt);

            }
        }


        private void BulkInsertEstado(SqlConnection conn, SqlTransaction transaction, DataTable dt)
        {
            using (SqlBulkCopy bulkCopy = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, transaction))
            {
                bulkCopy.DestinationTableName = "cnvOrdenDetalleEstado";
                bulkCopy.ColumnMappings.Add("Orden", "Orden");
                bulkCopy.ColumnMappings.Add("No", "No");
                bulkCopy.ColumnMappings.Add("IdEstado", "IdEstado");
                bulkCopy.ColumnMappings.Add("Fecha", "Fecha");
                bulkCopy.ColumnMappings.Add("Usuario", "Usuario");

                bulkCopy.ColumnMappings.Add("Observacion", "Observacion");
   
                bulkCopy.WriteToServer(dt);

            }
        }
    }
}