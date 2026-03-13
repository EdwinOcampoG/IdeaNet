using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;

namespace ServicioMonitoreo
{
    internal static class Program
    {
        /// <summary>
        /// Punto de entrada principal para la aplicación.
        /// </summary>
        static void Main()
        {
            if (Environment.UserInteractive)
            {
                Console.WriteLine("Ejecutando en modo interactivo (consola)...");
                var service = new MonitorService();
                service.TestRun(); // Ejecuta la lógica del servicio
            }
            else
            {
                ServiceBase[] ServicesToRun;
                ServicesToRun = new ServiceBase[]
                {
                    new MonitorService()
                };
                ServiceBase.Run(ServicesToRun);
            }
        }
    }
}
