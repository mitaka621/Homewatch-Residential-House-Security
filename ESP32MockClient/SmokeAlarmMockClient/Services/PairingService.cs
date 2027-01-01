using MockDeviceConnection.Models;
using MockDeviceConnection.Services;

namespace SmokeAlarmMockClient.Services;

public class PairingService
{
    private readonly PreprovisionClientService _preprovisionClientService;

    public PairingService(PreprovisionClientService preprovisionClientService)
    {
        _preprovisionClientService = preprovisionClientService;
    }

    public async Task<PreprovisionCredentials?> PairAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            Console.WriteLine();
            Console.WriteLine("This is a new smoke alarm detector, pair it with the server.");
            Console.WriteLine("Open the add device wizard, choose the smoke alarm detector and go to the step \"Upload credentials to the device\".");
            Console.WriteLine("Press \"Copy provisioning URL\" there, paste it here and press Enter:");
            Console.Write("> ");

            var input = Console.ReadLine();

            if (input == null)
            {
                return null;
            }

            if (!PreprovisionCredentials.TryParseFromUrl(input, out var credentials))
            {
                Console.WriteLine("That address does not contain valid pairing credentials.");
                continue;
            }

            Console.WriteLine($"Pairing device {credentials!.DeviceId} with the server {credentials.ServerIp}...");

            if (!await _preprovisionClientService.VerifyAsync(credentials))
            {
                Console.WriteLine("The server did not accept the pairing. Press \"Regenerate Credentials\" in the wizard and paste the new address.");
                continue;
            }

            Console.WriteLine("The server accepted the pairing.");

            return credentials;
        }

        return null;
    }
}
