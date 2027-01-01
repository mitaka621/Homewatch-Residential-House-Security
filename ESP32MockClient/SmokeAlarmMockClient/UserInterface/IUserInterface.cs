namespace SmokeAlarmMockClient.UserInterface;

public interface IUserInterface
{
    Task RunAsync(CancellationToken cancellationToken);
}
