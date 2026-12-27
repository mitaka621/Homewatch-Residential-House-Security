using Homewatch.Contracts.Enums;
using MudBlazor;

namespace Homewatch.Components.Shared
{
    public static class DeviceCategoryAppearance
    {
        public static Color GetColor(DeviceTypeCategories category)
        {
            return category switch
            {
                DeviceTypeCategories.Camera => Color.Primary,
                DeviceTypeCategories.SmokeAlarm => Color.Secondary,
                DeviceTypeCategories.WaterLeak => Color.Info,
                DeviceTypeCategories.EnvironmentSensor => Color.Success,
                DeviceTypeCategories.VentFan => Color.Warning,
                _ => Color.Default,
            };
        }

        public static string GetIcon(DeviceTypeCategories category)
        {
            return category switch
            {
                DeviceTypeCategories.Camera => Icons.Material.Filled.Videocam,
                DeviceTypeCategories.SmokeAlarm => Icons.Material.Filled.LocalFireDepartment,
                DeviceTypeCategories.WaterLeak => Icons.Material.Filled.WaterDrop,
                DeviceTypeCategories.EnvironmentSensor => Icons.Material.Filled.Air,
                DeviceTypeCategories.VentFan => Icons.Material.Filled.HeatPump,
                _ => Icons.Material.Filled.DeviceHub,
            };
        }
    }
}
