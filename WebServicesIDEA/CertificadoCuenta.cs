using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.codec.wmf;
using Org.BouncyCastle.Asn1.X509;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;

namespace WebServicesIDEA
{
    public class CertificadoCuenta
    {
        public OleDbConnection conn = new OleDbConnection();
       
        private const string cadena_as400 = "Provider=IBMDA400.DataSource.1;Password=ODBCDBLINK;User ID=ODBCDBLINK;Data Source=10.60.1.27;";

        public DataTable ObtenerCuenta(string cuenta, string nit)
        {
            string query;
            query = "SELECT T01P.N01NPR as NumeroProducto, ";
            query += " T01P.N01NOC as NombreProducto, ";
            query += " (CASE T01P.N01EST WHEN 1 THEN 'Activa' ELSE 'Inactiva' END) as Estado, ";
            query += " T01P.N01VDA as Saldo, ";
            query += " T01P.N01FAP as FechaApertura, ";
            query += " T01P.N01CAN as FechaCancelada, ";
            query += " T01P.N01NID as nitCliente, ";
            query += " T01P.N01NID as nombreCliente ";
            query += " FROM CLDPRD06.IDEINPROAS.SIIN01P T01P ";
            query += " where T01P.N01NPR = '" + cuenta + "' ";
      
            conn.ConnectionString = cadena_as400;
            OleDbDataAdapter daCuenta = new OleDbDataAdapter(query, conn);
           
            DataSet dsCuenta = new DataSet();
            DataTable dtCuenta = new DataTable();
            daCuenta.Fill(dtCuenta);
            return dtCuenta;
        }


        public byte[] DescargarComprobante(string dirigido, string nit, string cuenta, bool saldo)
        {   
            DataTable datos = ObtenerCuenta(cuenta, nit);
           
            if (datos.Rows.Count > 0)
            {
            byte[] pdfBytes = GenerarCertificadoCuenta(datos, dirigido, saldo);
                return pdfBytes;
            }

            return null;
        }


        public byte[] GenerarCertificadoCuenta(DataTable productos, string dirigido, bool saldo)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                Document doc = new Document(PageSize.LETTER, 50, 50, 40, 40);
                PdfWriter.GetInstance(doc, ms);

                               
                doc.Open();

                // Fuentes
                var tituloFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11);
                var boldFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9);
                var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 9);
                var smallFont = FontFactory.GetFont(FontFactory.HELVETICA, 8);

                // LOGO
                string logoPath = @"E:\WebServicesIDEA\Imagenes\logo.png";
                Image logo = Image.GetInstance(logoPath);
                logo.ScaleAbsolute(120, 50);
                logo.Alignment = Image.ALIGN_LEFT;
                doc.Add(logo);

                doc.Add(new Paragraph("Medellín," + DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy", new CultureInfo("es-ES")), normalFont));
                doc.Add(new Paragraph(" ", normalFont));
                doc.Add(new Paragraph(" "));
                doc.Add(new Paragraph(" "));
                doc.Add(new Paragraph("Señores:"));
                doc.Add(new Paragraph(dirigido, normalFont));
                doc.Add(new Paragraph(" "));
                doc.Add(new Paragraph(" "));


               
                // TEXTO INTRODUCTORIO

                DataRow dtClientes = productos.Rows[0];

                

                Paragraph intro = new Paragraph(
                    $"Se permite informar que el " + dtClientes["nombreCliente"].ToString() + ", identificado con NIT " + dtClientes["nitCliente"].ToString() + ", " +
                    "a la fecha de expedición de esta certificación, tiene con el Instituto el siguiente producto:",
                    normalFont);
                intro.Alignment = Element.ALIGN_JUSTIFIED;
                intro.SpacingAfter = 10f;
                doc.Add(intro);

                // TITULO CERTIFICA
                Paragraph certifica = new Paragraph("CERTIFICA:", tituloFont);
                certifica.Alignment = Element.ALIGN_CENTER;
                certifica.SpacingAfter = 10f;
                doc.Add(certifica);

                // TABLA DE PRODUCTOS
                PdfPTable table = new PdfPTable(6);
                table.WidthPercentage = 100;
                table.SetWidths(new float[] { 2f, 2f, 1.5f, 2.5f, 4f, 4f });
                
                string[] headers =
                {
            "Fecha Apertura",
            "Fecha Cancelación",
            "Estado",
            "Número Producto",
            "Nombre Producto",
            "Saldo"
        };

                foreach (var h in headers)
                {
                    table.AddCell(new PdfPCell(new Phrase(h, boldFont))
                    {
                        BackgroundColor = new BaseColor(230, 230, 230),
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        Padding = 4f
                    });
                }

                foreach (DataRow row in productos.Rows)
                {
                    table.AddCell(new PdfPCell(new Phrase(row["FechaApertura"].ToString(), smallFont)));
                    table.AddCell(new PdfPCell(new Phrase(row["FechaCancelada"].ToString(), smallFont)));
                    table.AddCell(new PdfPCell(new Phrase(row["Estado"].ToString(), smallFont)));
                    table.AddCell(new PdfPCell(new Phrase(row["NumeroProducto"].ToString(), smallFont)));
                    table.AddCell(new PdfPCell(new Phrase(row["NombreProducto"].ToString(), smallFont)));
                    if (saldo == true)
                    {                       
                        decimal valorSaldo = Convert.ToDecimal(row["Saldo"]);
                        var cultura = new CultureInfo("es-CO");
                        table.AddCell(new PdfPCell(new Phrase(valorSaldo.ToString("C", cultura), smallFont)));
                    }
                    else
                    {
                        table.AddCell(new PdfPCell(new Phrase("----", smallFont)));
                    }
                }

                doc.Add(table);
                doc.Add(new Paragraph(" ", normalFont));
                doc.Add(new Paragraph(" "));
                doc.Add(new Paragraph(" "));
                doc.Add(new Paragraph(" "));
                doc.Add(new Paragraph(" "));
                // FIRMA
                doc.Add(new Paragraph("GERENTE COMERCIAL Y DE FOMENTO", boldFont));
                
                doc.Add(new Paragraph("MARIA TERESA CARDONA RUIZ", boldFont));

                doc.Add(new Paragraph(" ", normalFont));
                doc.Add(new Paragraph(" ", normalFont));

                // TEXTO LEGAL
                Paragraph legal = new Paragraph(
                    "De conformidad con el Decreto 2150 de 1995 y la Resolución IDEA No. 0602 de 2017, " +
                    "la firma mecánica aquí plasmada tiene plena validez para todos los efectos legales.",
                    smallFont);
                legal.Alignment = Element.ALIGN_JUSTIFIED;
                legal.SpacingBefore = 15f;
                doc.Add(legal);

                doc.Close();
                return ms.ToArray();
            }
        }


    }
}