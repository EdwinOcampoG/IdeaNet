using IBM.Data.DB2; // Asegúrate de tener el paquete IBM.Data.DB2 instalado
using System;
using System.Data.SqlClient;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.ServiceProcess;
using System.Timers;

namespace ServicioMonitoreo
{
    public partial class MonitorService : ServiceBase
    {
        private Timer timer;

        private readonly string connSql = "Password=Ideanetpru*;User ID=Ideanetpru;Initial Catalog=IDEANETPRU;Data Source=174.16.3.7";
        private readonly string connDb2 = "DataSource=10.60.1.27;User Id=document;Password=document;DefaultCollection=ideinproas";
       
        private readonly string ftpUrl = "ftp://tuserverftp.com";
        private readonly string ftpUser = "ftpuser";
        private readonly string ftpPass = "ftppass";
        private readonly string appUrl = "http://tuaplicacion.com/health";
        private readonly string connSqlLog = "Password=Ideanetpru*;User ID=Ideanetpru;Initial Catalog=IDEANETPRU;Data Source=174.16.3.7";

        //DataSource=10.60.1.27;User Id=document;Password=document;DefaultCollection=ideinproas

        public MonitorService()
        {
            // InitializeComponent(); // Comentado o eliminado para evitar error CS0103
        }

        //protected override void OnStart(string[] args)
        //{
        //    timer = new Timer(10000); // 15 minutos en milisegundos  900000
        //    timer.Elapsed += EjecutarMonitoreo;
        //    timer.Start();
        //}

        protected override void OnStop()
        {
            timer.Stop();
        }

        private void EjecutarMonitoreo()
        {
            RevisarYAlmacenar("1", VerificarSqlServer(connSql));
            RevisarYAlmacenar("2", VerificarDb2(connDb2));
            //RevisarYAlmacenar("FTP", VerificarFtp(ftpUrl, ftpUser, ftpPass));
           // RevisarYAlmacenar("App", VerificarServidorHttp(appUrl));
        }

        private bool VerificarSqlServer(string connectionString)
        {
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    return true;
                }
            }
            catch { return false; }
        }

        private bool VerificarDb2(string connectionString)
        {
            try
            {
                using (var conn = new DB2Connection(connectionString))
                {
                    conn.Open();
                    return true;
                }
            }
            catch { return false; }
        }

        private bool VerificarFtp(string url, string user, string pass)
        {
            try
            {
                var request = (FtpWebRequest)WebRequest.Create(url);
                request.Credentials = new NetworkCredential(user, pass);
                request.Method = WebRequestMethods.Ftp.ListDirectory;

                using (var response = (FtpWebResponse)request.GetResponse())
                {
                    return response.StatusCode == FtpStatusCode.OpeningData;
                }
            }
            catch { return false; }
        }

        private bool VerificarServidorHttp(string url)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    var result = client.GetAsync(url).Result;
                    return result.IsSuccessStatusCode;
                }
            }
            catch { return false; }
        }

        private void RevisarYAlmacenar(string tipo, bool ok)
        {
            string estado = ok ? "OK" : "ERROR";
            string mensaje = ok ? "Conectado correctamente." : $"Fallo al conectar a {tipo}.";

            GuardarLog(tipo, estado, mensaje);

            if (!ok)
                EnviarCorreo($"Alerta: Error en {tipo}", mensaje);
        }

        private void GuardarLog(string idProceso, string estado, string mensaje)
        {
            try
            {
                using (var conn = new SqlConnection(connSqlLog))
                {
                    conn.Open();
                    var cmd = new SqlCommand("INSERT INTO h2hLogMonitoreo (IdProceso, Fecha, Estado,Mensaje) VALUES (@IdProceso, @Fecha, @Estado, @Mensaje)", conn);
                    cmd.Parameters.AddWithValue("@IdProceso", idProceso);
                    cmd.Parameters.AddWithValue("@Fecha", DateTime.Now);
                    cmd.Parameters.AddWithValue("@Estado", estado);
                    cmd.Parameters.AddWithValue("@Mensaje", mensaje);
                    cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                // Manejar errores de log, opcionalmente registrar en archivo local
            }
        }

        private void EnviarCorreo(string asunto, string mensaje)
        {     
            try
            {
                var smtp = new SmtpClient("smtp.office365.com")
                {
                    Port = 587,
                    Credentials = new NetworkCredential("soporte@idea.gov.co", "Antioquia2021++--**", "idea.gov.co"),
                    EnableSsl = true
                };

                var mail = new MailMessage("soporte@idea.gov.co", "edwinog@idea.gov.co", asunto, mensaje);
                smtp.Send(mail);
            }
            catch
            {
                // Manejar errores de envío de correo
            }
        }

        public void TestRun()
        {
            Console.WriteLine("TestRun iniciado. Presiona Ctrl+C para salir.");

            while (true)
            {
               // Console.WriteLine($"[{DateTime.Now}] Servicio trabajando en modo consola...");
                
                EjecutarMonitoreo();

                System.Threading.Thread.Sleep(100000); // Simula trabajo

            }
        }
    }

}
