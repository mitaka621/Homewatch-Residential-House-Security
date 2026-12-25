using Homewatch.Contracts.Abstractions.Services;
using System.Collections.Concurrent;

namespace Homewatch.Core.Services.Devices
{
    public class ActiveCameraConnections : IActiveCameraConnections
    {
        private readonly ConcurrentDictionary<Guid, Guid> _sessionIdsByCamera = new();
        private readonly ICameraFramesManagerService _cameraFramesManagerService;

        public ActiveCameraConnections(ICameraFramesManagerService cameraFramesManagerService)
        {
            _cameraFramesManagerService = cameraFramesManagerService;
        }

        public Guid Register(Guid cameraId)
        {
            var sessionId = Guid.NewGuid();

            _sessionIdsByCamera[cameraId] = sessionId;

            return sessionId;
        }

        public bool IsCameraActive(Guid cameraId)
        {
            return _sessionIdsByCamera.ContainsKey(cameraId);
        }

        public bool TryRemove(Guid cameraId)
        {
            return _sessionIdsByCamera.TryRemove(cameraId, out _) && ShowPlaceholder(cameraId);
        }

        //an expired session is removed only after a delay, and by then the camera can already have a new session which has to stay active
        public bool TryRemove(Guid cameraId, Guid sessionId)
        {
            return _sessionIdsByCamera.TryRemove(new KeyValuePair<Guid, Guid>(cameraId, sessionId)) && ShowPlaceholder(cameraId);
        }

        public int TotalActiveCameraConnevtions()
        {
            return _sessionIdsByCamera.Count;
        }

        private bool ShowPlaceholder(Guid cameraId)
        {
            _cameraFramesManagerService.PublishPlaceholderToViewers(cameraId);
            return true;
        }
    }
}
