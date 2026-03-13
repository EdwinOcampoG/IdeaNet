using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Services.Description;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace WebServicesIDEA
{
    public partial class Prueba : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            
        }

        protected void btnDescargar_Click(object sender, EventArgs e)
        {

            string idLote = txtIdLote.Text.Trim();
            int canal = 51;

            // Instancia del servicio
            var servicio = new H2HService.H2HSoapClient();

            try
            {
                string base64Pdf = servicio.DescargarComprobanteBase64(idLote, canal);

                if (!string.IsNullOrEmpty(base64Pdf))
                {
                    byte[] bytes = Convert.FromBase64String(base64Pdf);

                    Response.Clear();
                    Response.ContentType = "application/pdf";
                    Response.AddHeader("content-disposition", "attachment;filename=Comprobante "+ idLote +".pdf");
                    Response.BinaryWrite(bytes);
                    Response.End();
                }
                else
                {
                    Response.Write("No se encontró el comprobante.");
                }
            }
            catch (Exception ex)
            {
                Response.Write("Error al descargar: " + ex.Message);
            }

        }

        protected void Unnamed1_Click(object sender, EventArgs e)
        {
                         
            string idLote = txtIdLote.Text.Trim();
            int canal = 51;
            string correo = "edwinog@idea.gov.co";

             new ComprobanteLote().GenerarYEnviarReporte(idLote, canal, correo.ToString());

            
        }
    }
}