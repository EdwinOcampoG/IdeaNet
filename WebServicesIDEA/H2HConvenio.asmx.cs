using System;
using System.Data.SqlClient;
using System.Web.Script.Services;
using System.Web.Services;


namespace WebServicesIDEA
{
   
    [WebService(Namespace = "http://microsoft.com/")]

    [ScriptService] // IMPORTANTE para JSON
    public class H2HConvenio : System.Web.Services.WebService
    {
        private readonly string cadenaConexion;

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string ProcesarOrden(ProcesadorOrdenBulk.OrdenRequest request)
        {
            ProcesadorOrdenBulk procesador = new ProcesadorOrdenBulk();

            return procesador.ProcesarOrden(request);
        }



    }
    }

