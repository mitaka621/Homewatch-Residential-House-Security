using MockDeviceConnection.Services;
using SmokeAlarmMockClient;
using SmokeAlarmMockClient.Configuration;
using SmokeAlarmMockClient.Services;
using SmokeAlarmMockClient.Simulation;
using SmokeAlarmMockClient.UserInterface;

if (!CommandLineOptions.TryParse(args, out var options))
{
    Console.WriteLine(CommandLineOptions.Usage);
    return 1;
}

var isInteractive = !Console.IsInputRedirected && !Console.IsOutputRedirected;

if (isInteractive)
{
    Console.Title = "Smoke alarm mock client";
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
    Console.Title = $"Smoke alarm mock client: {credentials.DeviceId}";
}

var eventLog = new EventLog();
var smokeAlarm = new SmokeAlarmSimulator();
var battery = new DetectorBatterySimulator();
var configuration = new DetectorConfiguration();
var session = new SecureDeviceSession(options.ServerTcpPort, eventLog.Add);
var connection = new ServerConnection(session, credentials, configuration, eventLog);
var device = new SmokeAlarmDetectorDevice(connection, configuration, smokeAlarm, new AlarmListener(smokeAlarm), battery, eventLog);
var manualControls = new ManualControls(smokeAlarm, battery, device, eventLog);

IUserInterface userInterface = isInteractive
    ? new InteractiveUserInterface(
        manualControls,
        new StatusScreen(credentials.DeviceId, device, connection, smokeAlarm, battery, eventLog))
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
    Console.WriteLine($"The detector stopped because of an error: {failure.InnerException}");
    return 1;
}

return 0;
