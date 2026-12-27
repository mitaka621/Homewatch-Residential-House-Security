using Homewatch.Contracts.Enums;
using MudBlazor;

namespace Homewatch.Components.Shared
{
    public static class DeviceTypeAttributeAppearance
    {
        public const string MainBoardIcon = Icons.Material.Filled.Memory;

        public static readonly DeviceTypeAttributes[] All = Enum.GetValues<DeviceTypeAttributes>()
            .Where(attribute => attribute != DeviceTypeAttributes.None)
            .ToArray();

        public static string GetIcon(DeviceTypeAttributes attribute)
        {
            return attribute switch
            {
                DeviceTypeAttributes.Mock => Icons.Material.Filled.Science,
                DeviceTypeAttributes.BatteryPowered => Icons.Material.Filled.BatteryFull,
                DeviceTypeAttributes.OutdoorUse => Icons.Material.Filled.Park,
                DeviceTypeAttributes.AlarmSound => Icons.Material.Filled.Campaign,
                DeviceTypeAttributes.TamperDetection => Icons.Material.Filled.Security,
                DeviceTypeAttributes.ExternalAntenna => Icons.Material.Filled.SettingsInputAntenna,
                _ => Icons.Material.Filled.Label,
            };
        }
    }
}
