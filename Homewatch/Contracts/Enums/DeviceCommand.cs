namespace Homewatch.Contracts.Enums
{
    public enum DeviceCommand : byte
    {
        None = 0,

        SaveNewConfig = 3,

        //used to confirm to the device that the server has received the payload and processed it
        PayloadAck = 4,

        RunDeviceSpecificCommand = 5
    }
}
