using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Renci.SshNet;

public class SftpBackgroundService : BackgroundService
{
    private static ConcurrentQueue<string> _fileQueue = new ConcurrentQueue<string>();
    private readonly TimeSpan _interval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(_interval, stoppingToken);
            ProcessQueue();
        }
    }

    public static void EnqueueFile(string filePath)
    {
        _fileQueue.Enqueue(filePath);
    }

    private void ProcessQueue()
    {
        while (_fileQueue.TryDequeue(out string filePath))
        {
            UploadFileToSftp(filePath);
        }
    }

    private void UploadFileToSftp(string filePath)
    {
        string host = "172.16.0.18";
        int port = 22;
        string username = "sftp.Pruebah2h";
        string password = "Fomento2025*";
        string remotePath = "/Payments/" + Path.GetFileName(filePath);

        using (var sftp = new SftpClient(host, port, username, password))
        {
            try
            {
                sftp.Connect();
                using (var fileStream = File.OpenRead(filePath))
                {
                    sftp.UploadFile(fileStream, remotePath);
                }
                Console.WriteLine($"Archivo enviado: {filePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al enviar {filePath}: {ex.Message}");
            }
            finally
            {
                sftp.Disconnect();
            }
        }
    }
}

// 2️D Web Service que encola archivos para envío diferido
[ApiController]
[Route("api/[controller]")]
public class FileTransferController : ControllerBase
{
    [HttpPost("enqueue")]
    public IActionResult EnqueueFile([FromBody] string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            return BadRequest("La ruta del archivo no puede estar vacía.");
        }

        SftpBackgroundService.EnqueueFile(filePath);
        return Ok($"Archivo encolado: {filePath}");
    }
}

