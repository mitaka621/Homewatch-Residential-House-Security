namespace Homewatch.Contracts.Abstractions.Services
{
    public interface IActiveCameraConnections
    {
        Guid Register(Guid cameraId);

        bool IsCameraActive(Guid cameraId);

        bool TryRemove(Guid cameraId);

        bool TryRemove(Guid cameraId, Guid sessionId);

        int TotalActiveCameraConnevtions();
    }
}
