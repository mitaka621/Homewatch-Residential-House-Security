namespace SmokeAlarmMockClient.Configuration;

public class CommandLineOptions
{
    public const string Usage =
        "Usage: SmokeAlarmMockClient [--https-port number] [--tcp-port number]";

    public int ServerHttpsPort { get; private set; } = 7010;

    public int ServerTcpPort { get; private set; } = 7000;

    public static bool TryParse(string[] arguments, out CommandLineOptions options)
    {
        options = new CommandLineOptions();

        var remainingArguments = new Queue<string>(arguments);

        while (remainingArguments.TryDequeue(out var argument))
        {
            if (!options.TryApply(argument, remainingArguments))
            {
                return false;
            }
        }

        return true;
    }

    private bool TryApply(string argument, Queue<string> remainingArguments)
    {
        switch (argument)
        {
            case "--https-port":
                ServerHttpsPort = ReadPort(remainingArguments);
                return ServerHttpsPort != 0;
            case "--tcp-port":
                ServerTcpPort = ReadPort(remainingArguments);
                return ServerTcpPort != 0;
            default:
                return false;
        }
    }

    private int ReadPort(Queue<string> remainingArguments)
    {
        return remainingArguments.TryDequeue(out var value) && ushort.TryParse(value, out var port) ? port : 0;
    }
}
