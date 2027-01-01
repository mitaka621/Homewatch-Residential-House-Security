using Homewatch.Contracts.Dtos.DeviceDtos;
using Homewatch.Contracts.Enums;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IDeviceSessionHandler
    {
        DeviceTypeCategories DeviceCategory { get; }

        TimeSpan ReportTimeout { get; }

        bool SupportsAlarm { get; }

        IReadOnlyList<AutomationEvent> AutomationEvents { get; }

        IReadOnlyList<AutomationActionType> AutomationActions { get; }

        Task OnConnectedAsync(DeviceStreamingHandshakeDto device);

        //returns false when the device has nothing more to report, so the connection can be closed
        Task<bool> HandleReportAsync(DeviceStreamingHandshakeDto device, byte[] report);

        Task OnDisconnectedAsync(DeviceStreamingHandshakeDto device, bool isSessionExpired);
    }
}
