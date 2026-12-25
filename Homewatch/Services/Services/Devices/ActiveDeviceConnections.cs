namespace Homewatch.Core.Services.Devices
{
    public class ActiveDeviceConnections
    {
        private readonly Dictionary<Guid, DeviceConnection> _connectionsByDevice = new();
        private readonly object _lock = new();

        public DeviceConnection Open(Guid deviceId, bool supportsAlarm)
        {
            DeviceConnection? previousConnection;
            DeviceConnection connection;

            lock (_lock)
            {
                previousConnection = _connectionsByDevice.GetValueOrDefault(deviceId);
                connection = new DeviceConnection(deviceId, supportsAlarm, previousConnection?.Closed ?? Task.CompletedTask);
                _connectionsByDevice[deviceId] = connection;
            }

            previousConnection?.Disconnect();

            return connection;
        }

        public void Close(DeviceConnection connection)
        {
            lock (_lock)
            {
                if (_connectionsByDevice.GetValueOrDefault(connection.DeviceId) == connection)
                {
                    _connectionsByDevice.Remove(connection.DeviceId);
                }
            }

            connection.MarkAsClosed();
        }

        public bool IsReplaced(DeviceConnection connection)
        {
            return Find(connection.DeviceId) != connection;
        }

        public DeviceConnection? Find(Guid deviceId)
        {
            lock (_lock)
            {
                return _connectionsByDevice.GetValueOrDefault(deviceId);
            }
        }

        public IReadOnlyCollection<DeviceConnection> GetAll()
        {
            lock (_lock)
            {
                return _connectionsByDevice.Values.ToList();
            }
        }

        public void Disconnect(Guid deviceId)
        {
            Find(deviceId)?.Disconnect();
        }
    }
}
