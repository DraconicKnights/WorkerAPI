using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using WorkerAPI.DataModel;
using WorkerAPI.Server;

[ApiController]
[Route("api/[controller]")]
public class ServerController : ControllerBase
{
    [HttpPost]
    [Route("TestPoint")]
    [Authorize]
    public ActionResult<int> SendTestInfo([FromBody] TestModelRequest model)
    {
        Console.WriteLine($"Value input: {model.Value}");
        int api_value = 20;

        model.Value += api_value;

        Console.WriteLine($"New Value: {model.Value}");
        return Ok(model.Value);
    }
    
    [HttpPost]
    [Route("NodeCommandGetPort")]
    [Authorize]
    public ActionResult<int> NodeCommandGetPort([FromBody] PortRequestModel model)
    {
        var range = 100;
        try
        {
            Console.WriteLine($"Received request to find available port starting from {model.StartingPort}");
            var availablePort = GetAvailablePort(model.StartingPort, range);
            if (availablePort == -1)
            {
                return BadRequest("Couldn't find an available port within the specified range");
            }
            Console.WriteLine($"Available port found: {availablePort}");
            return Ok(availablePort);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An error occurred: {ex.Message}");
            return BadRequest($"An error occurred: {ex.Message}");
        }
    }
    
    [HttpPost]
    [Route("NodeCommand")]
    [Authorize]
    public async Task<IActionResult> NodeCommand([FromBody] CommandRequestModel model)
    {
        try
        {
            var result = await ExecuteCommandAsync(model.Command);
            return Ok(result);
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
            throw;
        }
    }
    
    [HttpPost]
    [Route("NodeCommandSend")]
    [Authorize]
    public async Task<IActionResult> NodeCommandSend([FromBody] CommandRequestModel model)
    {
        var result = await ExecuteCommandAsync(model.Command);
        return Ok(result);
    }

    [HttpPost]
    [Route("NodeCommandAction")]
    [Authorize]
    public async Task<IActionResult> NodeCommandAction([FromBody] CommandRequestModel model)
    {
        try
        {
            var result = await ExecuteCommandAsync(model.Command);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            Core.Instance.Logger.Log(LogLevel.Error, ex, "Command execution failed.");
            return StatusCode(500, ex.Message);
        }
        catch (Exception ex)
        {
            Core.Instance.Logger.Log(LogLevel.Error, ex, "An unexpected error occurred.");
            return StatusCode(500, "An unexpected error occurred.");
        }
    }
    
    [HttpGet]
    [Route("StreamLogs/{uuid}")]
    [Authorize]
    public async Task StreamLogs(string uuid)
    {
        var logFilePath = $"/home/ubuntu/GameData/{uuid}/logs/latest.log";
        var context = HttpContext;
        context.Response.ContentType = "text/plain";

        using var fileStream = new FileStream(logFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var streamReader = new StreamReader(fileStream);

        while (!streamReader.EndOfStream)
        {
            var line = await streamReader.ReadLineAsync();
            if (line != null)
            {
                await context.Response.WriteAsync(line + "\n");
                await context.Response.Body.FlushAsync();
            }
        }
    }
    
    private async Task<string> ExecuteCommandAsync(string command)
    {
        Core.Instance.Logger.Log(LogLevel.Information, $"Executing command: {command}");

        var processStartInfo = new ProcessStartInfo
        {
            FileName = "/bin/bash",
            Arguments = $"-c \"{command}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = processStartInfo };
        process.Start();

        string output = await process.StandardOutput.ReadToEndAsync();
        string error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        Core.Instance.Logger.Log(LogLevel.Information, $"Command output: {output}");
        if (!string.IsNullOrEmpty(error))
        {
            Core.Instance.Logger.Log(LogLevel.Error, $"Command error: {error}");
        }

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Command execution failed with exit code {process.ExitCode}: {error}");
        }

        return output;
    }

    private static int GetAvailablePort(int startingPort, int range)
    {
        int maxPort = startingPort + range;

        for (var port = startingPort; port <= maxPort; port++)
        {
            if (!PortInUse(port))
            {
                Console.WriteLine($"Port {port} is available.");
                return port;
            }
            else
            {
                Console.WriteLine($"Port {port} is in use.");
            }
        }
        return -1;
    }

    private static bool PortInUse(int port)
    {
        IPGlobalProperties ipProperties = IPGlobalProperties.GetIPGlobalProperties();
        IPEndPoint[] ipEndPoints = ipProperties.GetActiveTcpListeners();

        foreach (IPEndPoint endPoint in ipEndPoints)
        {
            if (endPoint.Port == port)
                return true;
        }

        return false;
    }
}
