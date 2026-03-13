using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Web;
using System.Web.UI.WebControls.WebParts;
using static WebServicesIDEA.H2H;

namespace WebServicesIDEA
{
    public class ComprobanteLote
    {
        public OleDbConnection conn = new OleDbConnection();
        private const string cadena_consql = "Provider=SQLOLEDB.1;Password=Fomento2024*;User ID=Ideanet;Initial Catalog=IDEANet;Data Source=174.16.3.7";

        public void GenerarYEnviarReporte(string idLote, int canal, string correoDestino)
        {
            DataTable datos = ObtenerDatosDelLote(idLote, canal);
            DataTable datosLote = ObtenerlLote(idLote);
                 
            if (datos.Rows.Count > 0)
            {
                byte[] pdfBytes = GenerarPdf(datos, datosLote, idLote);
                GuardarComprobanteEnDisco(pdfBytes, idLote, datosLote);
                EnviarCorreo(correoDestino, $"IDEA - Comprobantes de pago para el Lote {idLote}", "Se adjunta el comprobante final .", pdfBytes, $"Comprobante_{idLote}.pdf", idLote, canal, datosLote);
               
            }
        }


        public void GenerarYEnviarReporte(string idLote, string correoDestino)
        {
            DataTable datos = ObtenerDatosDelLote(idLote);
            DataTable datosLote = ObtenerlLote(idLote);

            if (datos.Rows.Count > 0)
            {
                byte[] pdfBytes = GenerarPdf(datos, datosLote, idLote);
                GuardarComprobanteEnDisco(pdfBytes, idLote, datosLote);
                EnviarCorreo(correoDestino, $"IDEA - Comprobantes de pago para el Lote {idLote}", "Se adjunta el comprobante final .", pdfBytes, $"Comprobante_{idLote}.pdf", idLote, datosLote);

            }
        }

        public byte[] DescargarComprobante(string idLote, int canal)
        {
            DataTable datos = ObtenerDatosDelLote(idLote, canal);
            DataTable datosLote = ObtenerlLote(idLote);

            if (datos.Rows.Count > 0)
            {
                byte[] pdfBytes = GenerarPdf(datos, datosLote, idLote);
                return pdfBytes;
            }

            return null;
        }

        public DataTable ObtenerlLote(string idLote)
        {
            string query = "SELECT  TOP (1) LoteR026CAR, NroIdentR026NID, Nombre_cliente, FechaCargueR026FEC, CantTransaccionesR026CTD, ValorTotalR026VTO, Estado,";
            query += " (SELECT estado FROM h2hEstadosEncabezado where id = h2hLoteEncabezado.Estado) as estadoLote,";
            query += " (SELECT top (1) FechaEnvio FROM  h2hTransaccion WHERE Lote = h2hLoteEncabezado.LoteR026CAR) as fecha";
            query += " FROM  h2hLoteEncabezado where LoteR026CAR = '" + idLote + "'";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter daCanalPago = new OleDbDataAdapter(query, conn);

            DataSet dsCanalPago = new DataSet();

            DataTable dtCanalPago = new DataTable();

            daCanalPago.Fill(dtCanalPago);

            return dtCanalPago;

        }

        public DataTable ObtenerDatosDelLote(string idLote, int canal)
        {
            
            string query = "SELECT LoteR027CAR, EstadoActualH2h," +
                "(SELECT MensajeCliente FROM     h2hCanalDePago WHERE  (h2hCanalDePago.IdCanalDePago = IdCanalPago)) as CanalPago, " +
                           " CASE WHEN EstadoActualH2h = 403 THEN(SELECT TOP (1) 'PAGO RECHAZADO - ' + LTRIM(RTRIM(SUBSTRING(Observacion, CHARINDEX('-', Observacion) + 1, CHARINDEX('-', Observacion, CHARINDEX('-', Observacion) + 1) - CHARINDEX('-', Observacion) - 1))) AS resultado FROM    h2hLoteDetalleEstado WHERE  (IdEstado = 402) AND (LoteR027CAR = h2hLoteDetalle.LoteR027CAR) and (SecuenciaR027SEC=  h2hLoteDetalle.SecuenciaR027SEC) ORDER BY IdLoteDetalleEstado DESC)" +
                           " ELSE(SELECT MensajeCliente FROM h2hTipoEstadoLoteDetalle WHERE(IdEstadoLoteDetalle = h2hLoteDetalle.EstadoActualH2h)) END AS EstadoFinal," +
                           " (SELECT trim(Banco) FROM h2hTipoBanco WHERE IdBancoS26CBC = h2hLoteDetalle.BancoDestinoR027BDE) as Banco," +
                           " BancoDestinoR027BDE, SecuenciaR027SEC, CtaOrigenR027POR, TipoProdDestinoR027TPD, " +
                           " CASE WHEN TipoProdDestinoR027TPD = 1 THEN 'Corriente' WHEN TipoProdDestinoR027TPD = 3 THEN 'Ahorro' ELSE ' ' END AS TipoProdDestino," +
                           " CtaDEstinoR027PDE, NomTerceroR027NOM," +
                           " CASE WHEN TipoIdentTerceroR027TIT = 1 THEN 'CC' WHEN TipoIdentTerceroR027TIT = 3 THEN 'Nit' ELSE ' ' END AS TipoIdentTercero," +
                           " NroIdentTerceroR027IDT, ValorR027VAL,  CASE WHEN Referencia1R027RF1 IS NULL OR LTRIM(RTRIM(Referencia1R027RF1)) = '' THEN UPPER(trim(Referencia2R027RF2)) WHEN Referencia2R027RF2 IS NULL OR LTRIM(RTRIM(Referencia2R027RF2)) = '' THEN UPPER(trim(Referencia1R027RF1)) ELSE UPPER((trim(Referencia1R027RF1) + ' -- ' + trim(Referencia2R027RF2))) END AS Referencia" +
                           " FROM h2hLoteDetalle WHERE LoteR027CAR = '" + idLote + "' AND EstadoActualH2h != 500 order by CanalPago";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter daCanalPago = new OleDbDataAdapter(query, conn);
            DataSet dsCanalPago = new DataSet();

            DataTable dtCanalPago = new DataTable();

            daCanalPago.Fill(dtCanalPago);

            return dtCanalPago;
        }


        public DataTable ObtenerDatosDelLote(string idLote)
        {

            string query = "SELECT LoteR027CAR, EstadoActualH2h," +
                "(SELECT MensajeCliente FROM     h2hCanalDePago WHERE  (h2hCanalDePago.IdCanalDePago = IdCanalPago)) as CanalPago, " +
                           " CASE WHEN EstadoActualH2h = 403 THEN(SELECT TOP (1) 'PAGO RECHAZADO - ' + LTRIM(RTRIM(SUBSTRING(Observacion, CHARINDEX('-', Observacion) + 1, CHARINDEX('-', Observacion, CHARINDEX('-', Observacion) + 1) - CHARINDEX('-', Observacion) - 1))) AS resultado FROM    h2hLoteDetalleEstado WHERE  (IdEstado = 402) AND (LoteR027CAR = h2hLoteDetalle.LoteR027CAR) and (SecuenciaR027SEC=  h2hLoteDetalle.SecuenciaR027SEC) ORDER BY IdLoteDetalleEstado DESC)" +
                           " ELSE(SELECT MensajeCliente FROM h2hTipoEstadoLoteDetalle WHERE(IdEstadoLoteDetalle = h2hLoteDetalle.EstadoActualH2h)) END AS EstadoFinal," +
                           " (SELECT trim(Banco) FROM h2hTipoBanco WHERE IdBancoS26CBC = h2hLoteDetalle.BancoDestinoR027BDE) as Banco," +
                           " BancoDestinoR027BDE, SecuenciaR027SEC, CtaOrigenR027POR, TipoProdDestinoR027TPD, " +
                           " CASE WHEN TipoProdDestinoR027TPD = 1 THEN 'Corriente' WHEN TipoProdDestinoR027TPD = 3 THEN 'Ahorro' ELSE ' ' END AS TipoProdDestino," +
                           " CtaDEstinoR027PDE, NomTerceroR027NOM," +
                           " CASE WHEN TipoIdentTerceroR027TIT = 1 THEN 'CC' WHEN TipoIdentTerceroR027TIT = 3 THEN 'Nit' ELSE ' ' END AS TipoIdentTercero," +
                           " NroIdentTerceroR027IDT, ValorR027VAL,  CASE WHEN Referencia1R027RF1 IS NULL OR LTRIM(RTRIM(Referencia1R027RF1)) = '' THEN UPPER(trim(Referencia2R027RF2)) WHEN Referencia2R027RF2 IS NULL OR LTRIM(RTRIM(Referencia2R027RF2)) = '' THEN UPPER(trim(Referencia1R027RF1)) ELSE UPPER((trim(Referencia1R027RF1) + ' -- ' + trim(Referencia2R027RF2))) END AS Referencia" +
                           " FROM h2hLoteDetalle WHERE LoteR027CAR = '" + idLote + "' AND EstadoActualH2h != 500 order by CanalPago";

            conn.ConnectionString = cadena_consql;
            OleDbDataAdapter daCanalPago = new OleDbDataAdapter(query, conn);
            DataSet dsCanalPago = new DataSet();

            DataTable dtCanalPago = new DataTable();

            daCanalPago.Fill(dtCanalPago);

            return dtCanalPago;
        }


        public byte[] GenerarPdf(DataTable datos, DataTable datoslote, string idLote)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                Document doc = new Document(PageSize.LETTER.Rotate(), 36, 36, 20, 20);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                // TÍTULO CENTRAL
                Paragraph titulo = new Paragraph("Comprobante final - Respuesta con estado transacciones",
                    FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14));
                titulo.Alignment = Element.ALIGN_CENTER;
                titulo.SpacingAfter = 10f;
                doc.Add(titulo);

                var boldFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
                var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 7);

                // LOGO
                string logoPath = @"E:\WebServicesIDEA\Imagenes\logo.png";
                iTextSharp.text.Image logo = iTextSharp.text.Image.GetInstance(logoPath);
                logo.ScaleAbsolute(100, 50);
                logo.Alignment = iTextSharp.text.Image.ALIGN_LEFT;

                // CALCULAR TOTALES
                decimal total = 0;
                foreach (DataRow row in datos.Rows)
                {
                    decimal valor = Convert.ToDecimal(row["ValorR027VAL"]);
                    total += valor;
                }

                DataRow dtdatoslote = datoslote.Rows[0];

                // TABLA DEL LOGO Y DATOS DEL LOTE
                PdfPTable loteTable = new PdfPTable(2);
                loteTable.WidthPercentage = 100;
                loteTable.SetWidths(new float[] { 1f, 3f });


                PdfPCell logoCell = new PdfPCell(logo);
                logoCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
                logoCell.AddElement(logo);
                Paragraph nit = new Paragraph("NIT 890.980.179-2", FontFactory.GetFont(FontFactory.HELVETICA, 8));
                nit.Alignment = Element.ALIGN_CENTER;
                logoCell.AddElement(nit);

                loteTable.AddCell(logoCell);



                PdfPCell infoCell = new PdfPCell();
                infoCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
                infoCell.AddElement(new Paragraph("Lote: " + idLote, boldFont));
                infoCell.AddElement(new Paragraph("Cliente: " + (string)dtdatoslote["Nombre_cliente"], normalFont));
                infoCell.AddElement(new Paragraph("NIT: " + (string)dtdatoslote["NroIdentR026NID"], normalFont));
                infoCell.AddElement(new Paragraph("Fecha de Solicitud: " + (string)dtdatoslote["fecha"].ToString(), normalFont));
                infoCell.AddElement(new Paragraph("Estado del Lote:" + (string)dtdatoslote["estadoLote"], normalFont));
                loteTable.AddCell(infoCell);


                // TABLA DE TOTALES CON ESTILO               
                PdfPTable resumenTable = new PdfPTable(3);
                resumenTable.WidthPercentage = 100;
                resumenTable.SetWidths(new float[] { 2.2f, 1.3f, 2.5f });

                var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8);
                var cellFont = FontFactory.GetFont(FontFactory.HELVETICA, 8);

                // Encabezados
                resumenTable.AddCell(new PdfPCell(new Phrase("", headerFont)) { BackgroundColor = new BaseColor(230, 230, 230), HorizontalAlignment = Element.ALIGN_LEFT });
                resumenTable.AddCell(new PdfPCell(new Phrase("Registros", headerFont)) { BackgroundColor = new BaseColor(230, 230, 230), HorizontalAlignment = Element.ALIGN_CENTER });
                resumenTable.AddCell(new PdfPCell(new Phrase("Valor", headerFont)) { BackgroundColor = new BaseColor(230, 230, 230), HorizontalAlignment = Element.ALIGN_CENTER });

                               
                int procesados = datos.Select("EstadoActualH2h = '400'").Length;
                int rechazados = datos.Select("EstadoActualH2h in ('403','101','402','413')").Length;
                int pendientes = datos.Select("EstadoActualH2h = '401'").Length;
                int totalRegistros = datos.Rows.Count;

                decimal valorProcesados = datos.AsEnumerable().Where(r => r["EstadoActualH2h"].ToString() == "400").Sum(r => Convert.ToDecimal(r["ValorR027VAL"]));
                decimal valorRechazados = datos.AsEnumerable().Where(r => r["EstadoActualH2h"].ToString() == "403").Sum(r => Convert.ToDecimal(r["ValorR027VAL"]));
                
                valorRechazados = valorRechazados + datos.AsEnumerable().Where(r => r["EstadoActualH2h"].ToString() == "101").Sum(r => Convert.ToDecimal(r["ValorR027VAL"]));
                valorRechazados = valorRechazados + datos.AsEnumerable().Where(r => r["EstadoActualH2h"].ToString() == "402").Sum(r => Convert.ToDecimal(r["ValorR027VAL"]));
                valorRechazados = valorRechazados + datos.AsEnumerable().Where(r => r["EstadoActualH2h"].ToString() == "413").Sum(r => Convert.ToDecimal(r["ValorR027VAL"]));


                decimal valorPendientes = datos.AsEnumerable().Where(r => r["EstadoActualH2h"].ToString() == "401").Sum(r => Convert.ToDecimal(r["ValorR027VAL"]));
                decimal totalValor = valorProcesados + valorRechazados + valorPendientes;



                void AddResumenRow(string label, int cantidad, decimal valor)
                {
                    var font = label == "Total Registros" ? boldFont : cellFont;

                    resumenTable.AddCell(new PdfPCell(new Phrase(label, font)) { Padding = 2f });
                    resumenTable.AddCell(new PdfPCell(new Phrase(cantidad.ToString(), font)) { Padding = 2f ,HorizontalAlignment = Element.ALIGN_CENTER });
                    resumenTable.AddCell(new PdfPCell(new Phrase(valor.ToString("C0", new CultureInfo("es-CO")), font)) { Padding = 2f ,HorizontalAlignment = Element.ALIGN_RIGHT });
                }

                AddResumenRow("Exitosos", procesados, valorProcesados);
                AddResumenRow("Rechazados", rechazados, valorRechazados);
                AddResumenRow("Pendientes", pendientes, valorPendientes);
                AddResumenRow("Total Registros", totalRegistros, totalValor);


                // TÍTULO DEL RESUMEN
                Paragraph resumenTitulo = new Paragraph("Resumen del Lote", boldFont);
                resumenTitulo.Alignment = Element.ALIGN_CENTER;
                resumenTitulo.SpacingAfter = 4f;

                PdfPCell resumenCell = new PdfPCell();
                resumenCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
                resumenCell.AddElement(resumenTitulo);
                resumenCell.AddElement(resumenTable);


                // CONTENEDOR GENERAL: LOGO/INFO + RESUMEN
                PdfPTable contenedorHeader = new PdfPTable(2);
                contenedorHeader.WidthPercentage = 100;
                contenedorHeader.SetWidths(new float[] { 3f, 1.5f });

                PdfPCell leftCell = new PdfPCell(loteTable);
                leftCell.Border = iTextSharp.text.Rectangle.NO_BORDER;

                contenedorHeader.AddCell(leftCell);
                contenedorHeader.AddCell(resumenCell);

                doc.Add(contenedorHeader);
                doc.Add(new Paragraph(" "));

                // TABLA DE DETALLE
                //CanalPH:07-238

                Paragraph CanalPago = new Paragraph("", normalFont);//CanalPH:  07-238
                CanalPago.Alignment = Element.ALIGN_LEFT;
                CanalPago.SpacingAfter = 2f;
                doc.Add(CanalPago);

                PdfPTable table = new PdfPTable(10) { WidthPercentage = 100 };
                table.SetWidths(new float[] { 1.7f, 1.0f, 1.8f, 1.7f, 1.0f, 1.2f, 3f, 1.2f, 2.0f, 2.0f });

                //  AddTableHeader(table, new string[] {"Cuenta IDEA", "Banco", "Nro de Cta.", "Tipo Cta.", "Documento Beneficiario", "Nombre Beneficiario", "Valor", "Referencia", "Estado Transacción"});

                AddGroupedTableHeader(table);

                foreach (DataRow row in datos.Rows)
                {
                    table.AddCell(new PdfPCell(new Phrase(row["CtaOrigenR027POR"].ToString(), normalFont)) { Padding = 2f });
                    table.AddCell(new PdfPCell(new Phrase(row["CanalPago"].ToString(), normalFont)) { Padding = 2f });
                    table.AddCell(new PdfPCell(new Phrase(row["Banco"].ToString(), normalFont)) { Padding = 2f });
                    table.AddCell(new PdfPCell(new Phrase(row["CtaDEstinoR027PDE"].ToString(), normalFont)) { Padding = 2f });
                    table.AddCell(new PdfPCell(new Phrase(row["TipoProdDestino"].ToString(), normalFont)) { Padding = 2f });
                    table.AddCell(new PdfPCell(new Phrase(row["NroIdentTerceroR027IDT"].ToString(), normalFont)) { Padding = 2f });
                    table.AddCell(new PdfPCell(new Phrase(row["NomTerceroR027NOM"].ToString(), normalFont)) { Padding = 2f });
                    decimal valor = Convert.ToDecimal(row["ValorR027VAL"]);
                    table.AddCell(new PdfPCell(new Phrase(valor.ToString("C0"), normalFont)) { Padding = 2f,  HorizontalAlignment = Element.ALIGN_RIGHT });
                    table.AddCell(new PdfPCell(new Phrase(row["Referencia"].ToString(), normalFont)) { Padding = 2f });
                    table.AddCell(new PdfPCell(new Phrase(row["EstadoFinal"].ToString(), normalFont)) { Padding = 2f });
                }

                doc.Add(table);
                doc.Add(new Paragraph(" "));

                // FECHA ACTUAL EN ESPAÑOL
                var fechaEspañol = "Fecha de Generación: " + DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy", new System.Globalization.CultureInfo("es-ES"));
                doc.Add(new Paragraph(fechaEspañol, normalFont));

                doc.Close();
                return ms.ToArray();
            }
        }

        private void AddGroupedTableHeader(PdfPTable table)
        {

            //Cuenta IDEA", "Banco", "Nro de Cuenta", "Tipo de Cuenta", "Documento Beneficiario", "Nombre Beneficiario", "Valor",  "Estado Transacción"

            var boldFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8);

            // Fila 1: Agrupaciones (usamos Colspan para agrupar columnas)
            PdfPCell cellPago = new PdfPCell(new Phrase("Información Ordenante", boldFont));
            cellPago.BackgroundColor = new BaseColor(230, 230, 230);
            cellPago.Colspan = 1;
            cellPago.HorizontalAlignment = Element.ALIGN_CENTER;
            table.AddCell(cellPago);

            PdfPCell cellCuenta = new PdfPCell(new Phrase("Información Beneficiario", boldFont));
            cellCuenta.BackgroundColor = new BaseColor(230, 230, 230);
            cellCuenta.Colspan = 9;
            cellCuenta.HorizontalAlignment = Element.ALIGN_CENTER;
            table.AddCell(cellCuenta);

            // Fila 2: Subtítulos individuales
            string[] subHeaders = { "Cuenta IDEA", "Canal de Pago","Banco", "Nro de Cta.", "Tipo Cta.", "Documento", "Nombre", "Valor", "Referencia", "Estado Transacción" };
            foreach (var sub in subHeaders)
            {
                PdfPCell subCell = new PdfPCell(new Phrase(sub, boldFont));
                subCell.BackgroundColor = new BaseColor(230, 230, 230);
                subCell.HorizontalAlignment = Element.ALIGN_CENTER;
                table.AddCell(subCell);
            }
        }

        private void  EnviarCorreo(string destino, string asunto, string cuerpo, byte[] adjunto, string nombreArchivo, string lote, int canal, DataTable datoslote)
        {
            try
            {
            using (MailMessage mensaje = new MailMessage())
            {
                DataRow dtdatoslote = datoslote.Rows[0];
                                
                string nit = (string)dtdatoslote["NroIdentR026NID"];
                string cliente = (string)dtdatoslote["Nombre_cliente"];
                string fecha = (string)dtdatoslote["fecha"].ToString();
              
                string idLote = lote;

                mensaje.From = new MailAddress("notificacionesenlinea@idea.gov.co");
                mensaje.To.Add(destino);
                mensaje.Subject = asunto;
                // mensaje.Body = cuerpo;

                mensaje.IsBodyHtml = true;
                mensaje.Body = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
                    <br>
                    <p>Estimado Cliente:</p>
                    <br>
                    
                     <div style='background-color: #eee; padding: 20px; text-align: center;'>
                          <br>  
                    <h2 style='margin: 0;'>{cliente}</h2>
                    <br>
                            <p style='margin: 5px 0;'>{nit}</p>
                    <br>
                        </div>

                        <div style='padding: 20px; color: #333;'>
       
                            <p>Se ha realizado la generación de comprobantes para el lote solicitado.</p>

                            <table style='width: 100%; margin-top: 20px; font-size: 14px;'>
                                <tr>
                                    <td style='font-weight: bold;'>Tipo de operación</td>
                                    <td>Pago de proveedores </td>
                                </tr>
                                <tr>
                                    <td style='font-weight: bold;'>Fecha y hora</td>
                                    <td>{fecha}</td>
                                </tr>
                                <tr>
                                    <td style='font-weight: bold;'>Número del lote</td>
                                    <td>{idLote}</td>
                                </tr>
                            </table>

                    <br>
                    <br>
                    <br>
                    <br>
                    <p>Este mensaje es una notificación automática, si requiere asistencia por favor comuníquese con nuestro PBX +57(4) 354 77 00.</p>
                    <br>
                    <br>
                    <p>Gracias por utilizar nuestro servicio</p>
                    <br>
                    <br>

                    <table><tr><td >Instituto para el Desarrollo de Antioquia - IDEA<br>Calle 42 Nº 52 – 259<br>PBX: +57(4) 354 77 00 - Fax: +57(4) 381 06 58<br>Línea gratuita: 01 8000 94 2002 <br>Medellín - Colombia<br></font></td><td><img src='http://ideanet/img/logofirma.png'></td></tr>
                    </table>       
                    <br>
                    <br>
                    <br>

                        </div>
                    </div>";

                if (adjunto != null && adjunto.Length > 0)
                {
                    Attachment attachment = new Attachment(new MemoryStream(adjunto), nombreArchivo);
                    mensaje.Attachments.Add(attachment);
                }

                using (SmtpClient smtp = new SmtpClient("smtp.office365.com", 587))
                {
                    smtp.Credentials = new NetworkCredential("notificacionesenlinea@idea.gov.co", "Fomento2024*");
                    smtp.EnableSsl = true;
                    smtp.Send(mensaje);
                }
                GuardarLogEnvioCorreo(lote, canal, destino, true, "Envio Comprobante final Lote.");

            }
            }
            catch (Exception ex)
            {
                GuardarLogEnvioCorreo(lote, canal, destino, false, ex.Message);
            }
        }

        private void EnviarCorreo(string destino, string asunto, string cuerpo, byte[] adjunto, string nombreArchivo, string lote, DataTable datoslote)
        {
            try
            {
                using (MailMessage mensaje = new MailMessage())
                {
                    DataRow dtdatoslote = datoslote.Rows[0];

                    string nit = (string)dtdatoslote["NroIdentR026NID"];
                    string cliente = (string)dtdatoslote["Nombre_cliente"];
                    string fecha = (string)dtdatoslote["fecha"].ToString();

                    string idLote = lote;

                    mensaje.From = new MailAddress("notificacionesenlinea@idea.gov.co");
                    mensaje.To.Add(destino);
                    mensaje.Subject = asunto;
                    // mensaje.Body = cuerpo;

                    mensaje.IsBodyHtml = true;
                    mensaje.Body = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
                    <br>
                    <p>Estimado Cliente:</p>
                    <br>
                    
                     <div style='background-color: #eee; padding: 20px; text-align: center;'>
                          <br>  
                    <h2 style='margin: 0;'>{cliente}</h2>
                    <br>
                            <p style='margin: 5px 0;'>{nit}</p>
                    <br>
                        </div>

                        <div style='padding: 20px; color: #333;'>
       
                            <p>Se ha realizado la generación de comprobantes para el lote solicitado.</p>

                            <table style='width: 100%; margin-top: 20px; font-size: 14px;'>
                                <tr>
                                    <td style='font-weight: bold;'>Tipo de operación</td>
                                    <td>Pago de proveedores </td>
                                </tr>
                                <tr>
                                    <td style='font-weight: bold;'>Fecha y hora</td>
                                    <td>{fecha}</td>
                                </tr>
                                <tr>
                                    <td style='font-weight: bold;'>Número del lote</td>
                                    <td>{idLote}</td>
                                </tr>
                            </table>

                    <br>
                    <br>
                    <br>
                    <br>
                    <p>Este mensaje es una notificación automática, si requiere asistencia por favor comuníquese con nuestro PBX +57(4) 354 77 00.</p>
                    <br>
                    <br>
                    <p>Gracias por utilizar nuestro servicio</p>
                    <br>
                    <br>

                    <table><tr><td >Instituto para el Desarrollo de Antioquia - IDEA<br>Calle 42 Nº 52 – 259<br>PBX: +57(4) 354 77 00 - Fax: +57(4) 381 06 58<br>Línea gratuita: 01 8000 94 2002 <br>Medellín - Colombia<br></font></td><td><img src='http://ideanet/img/logofirma.png'></td></tr>
                    </table>       
                    <br>
                    <br>
                    <br>

                        </div>
                    </div>";

                    if (adjunto != null && adjunto.Length > 0)
                    {
                        Attachment attachment = new Attachment(new MemoryStream(adjunto), nombreArchivo);
                        mensaje.Attachments.Add(attachment);
                    }

                    using (SmtpClient smtp = new SmtpClient("smtp.office365.com", 587))
                    {
                        smtp.Credentials = new NetworkCredential("notificacionesenlinea@idea.gov.co", "Fomento2024*");
                        smtp.EnableSsl = true;
                        smtp.Send(mensaje);
                    }
                    GuardarLogEnvioCorreo(lote, 99, destino, true, "Envio Comprobante final Lote.");

                }
            }
            catch (Exception ex)
            {
                GuardarLogEnvioCorreo(lote, 99, destino, false, ex.Message);
            }
        }

        static int CalcularDigitoVerificacion(string nit)
        {
            int[] pesos = { 71, 67, 59, 53, 47, 43, 41, 37, 29, 23, 19, 17, 13, 7, 3 };
            int suma = 0;

            int nitLength = nit.Length;

            for (int i = 0; i < nitLength; i++)
            {
                int digito = int.Parse(nit[nitLength - 1 - i].ToString());

                if (i < pesos.Length)
                {
                    suma += digito * pesos[i];
                }
            }

            int residuo = suma % 11;

            if (residuo > 1)
                return 11 - residuo;
            else
                return residuo;
        }

        private void GuardarComprobanteEnDisco(byte[] pdfBytes, string idLote, DataTable datoslote)
        {
            try
            {
                DataRow dtdatoslote = datoslote.Rows[0];
                string nit = (string)dtdatoslote["NroIdentR026NID"];
                string dv =CalcularDigitoVerificacion(nit).ToString();
                string cliente = (string)dtdatoslote["Nombre_cliente"];

                string rutaDirectorio = @"\\ideasftp\ComprobanteDePago\Pendientes";
                string rutaArchivo = Path.Combine(rutaDirectorio, DateTime.Now.ToString("yyyyMMdd") + $" H2H N {nit}{dv} {cliente} {idLote}.pdf");

                // Crear el directorio si no existe
                if (!Directory.Exists(rutaDirectorio))
                {
                    Directory.CreateDirectory(rutaDirectorio);
                }

                File.WriteAllBytes(rutaArchivo, pdfBytes);
            }
            catch (Exception ex)
            {
                // Manejo de errores, puedes registrar esto o lanzar excepción según necesidades
                Console.WriteLine("Error al guardar el comprobante en disco: " + ex.Message);
            }
        }

        public void GuardarLogEnvioCorreo(string idLote, int canal, string correoDestino, bool enviadoExitosamente, string mensaje)
        {
            string ip = GetIPAddress();
            string NombrePC = "";
            string fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string usuario = "";
                     
            string query = "INSERT INTO  h2hLogEnvioCorreo (Lote, Canal, CorreoDestino, Exitoso, Mensaje, FechaEnvio, IP, NombrePC, Usuario) " +
                          " VALUES ('" + idLote + "'," + canal + ", '" + correoDestino + "', '" + enviadoExitosamente + "' , '" + mensaje + "','" + fecha + "', '" + ip + "', '" + NombrePC + "', ' " + usuario +"')";

            new H2H().EjecutarQuery(query);
   
        }

        protected string GetIPAddress()
        {
            System.Web.HttpContext context = System.Web.HttpContext.Current;
            string ipAddress = context.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];

            if (!string.IsNullOrEmpty(ipAddress))
            {
                string[] addresses = ipAddress.Split(',');
                if (addresses.Length != 0)
                {
                    return addresses[0];
                }
            }

            return context.Request.ServerVariables["REMOTE_ADDR"];
        }
       

    }

}