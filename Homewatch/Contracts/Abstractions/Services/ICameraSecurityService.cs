using Homewatch.Contracts.Dtos.SecurityDtos;

namespace Homewatch.Contracts.Abstractions.Services
{
    public interface ICameraSecurityService
    {
        Task ArmAsync(Guid cameraId, bool armed, string userName);

        Task SetCaseSensorInstalledAsync(Guid cameraId, bool installed);

        Task SetMovementThresholdsAsync(Guid cameraId, double movementThresholdOffset, double rotationThresholdOffset);

        Task RefreshThresholdsAsync();

        CameraSecurityStatusDto GetStatus(Guid cameraId);
    }
}
