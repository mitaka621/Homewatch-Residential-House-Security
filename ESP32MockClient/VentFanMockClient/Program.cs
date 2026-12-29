using MockDeviceConnection.Services;
using VentFanMockClient;
using VentFanMockClient.Configuration;
using VentFanMockClient.Services;
using VentFanMockClient.Simulation;
using VentFanMockClient.UserInterface;

if (!CommandLineOptions.TryParse(args, out var options))
{
    Console.WriteLine(CommandLineOptions.Usage);
    return 1;
}

var isInteractive = !Console.IsInputRedirected && !Console.IsOutputRedirected;

if (isInteractive)
{
    Console.Title = "Vent fan mock client";
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArguments) =>
{
    eventArguments.Cancel = true;
    cancellation.Cancel();
};

var pairingService = new PairingService(new PreprovisionClientService(options.ServerHttpsPort, Console.WriteLine));
var credentials = await pairingService.PairAsync(cancellation.Token);

if (credentials == null)
{
    return 1;
}

if (isInteractive)
{
    Console.Title = $"Vent fan mock client: {credentials.DeviceId}";
}

var eventLog = new EventLog();
var doorMechanism = new VentDoorMechanism();
var door = new VentDoorController(doorMechanism, eventLog);
var fan = new FanSimulator();
var fanJamDetector = new FanJamDetector(fan, eventLog);
var temperatureSensor = new TemperatureSensorSimulator();
var manualControls = new ManualControls(doorMechanism, fan, temperatureSensor, eventLog);
var session = new SecureDeviceSession(options.ServerTcpPort, eventLog.Add);
var connection = new ServerConnection(session, credentials, eventLog);
var device = new VentFanDevice(connection, door, fan, fanJamDetector, temperatureSensor, eventLog);

IUserInterface userInterface = isInteractive
    ? new InteractiveUserInterface(
        manualControls,
        new StatusScreen(credentials.DeviceId, device, connection, door, doorMechanism, fan, fanJamDetector, temperatureSensor, eventLog))
    : new PlainUserInterface(manualControls, eventLog);

var deviceTask = Task.Run(() => device.RunAsync(cancellation.Token));
var userInterfaceTask = userInterface.RunAsync(cancellation.Token);

await Task.WhenAny(deviceTask, userInterfaceTask);
cancellation.Cancel();
await Task.WhenAny(Task.WhenAll(deviceTask, userInterfaceTask), Task.Delay(TimeSpan.FromSeconds(2)));

connection.Dispose();

var failure = deviceTask.Exception ?? userInterfaceTask.Exception;

if (failure != null)
{
    Console.WriteLine($"The fan stopped because of an error: {failure.InnerException}");
    return 1;
}

return 0;
