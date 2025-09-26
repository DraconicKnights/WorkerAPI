namespace WorkerAPI.Server;

public class Core
{
    public static Core Instance { get; private set; }
    public ILogger Logger { get; }
    public IConfiguration Configuration { get; }
    public IServiceProvider ServiceProvider { get; }
    
    private readonly ILoggerFactory _loggerFactory = LoggerFactory.Create(builder =>
    {
        builder.AddConsole().SetMinimumLevel(LogLevel.Information);
    });

    public Core(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        Console.WriteLine("Setting core protocols");
        Configuration = configuration;
        ServiceProvider = serviceProvider;
        Logger = new Logger<Core>(_loggerFactory);
        Instance = this;
    }
}