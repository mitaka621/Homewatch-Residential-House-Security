using Homewatch.Contracts.Constants;
using Homewatch.Contracts.Enums;
using Homewatch.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Homewatch.Infrastructure.Data.Seeders
{
    public static class DeviceTypeSeeder
    {
        private const string _superMiniBoard = "ESP32-S3 Super Mini";

        private static readonly DateTime _filesUpdatedAt = new(2026, 12, 27, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime _smokeAlarmFilesUpdatedAt = new(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);

        public static void Seed(ModelBuilder modelBuilder)
        {
            SeedDeviceTypes(modelBuilder);
            SeedCategorySettings(modelBuilder);
        }

        private static void SeedDeviceTypes(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DeviceType>().HasData(
                new DeviceType
                {
                    Id = Guid.Parse("2b6e8ce5-b91c-489c-89a8-08df24a1ffad"),
                    Name = "Camera Mock",
                    Description = "Mock camera, which streams the videos from a list of mp4 files through the mock client.",
                    IconName = "camera.svg",
                    IconUpdatedAt = _filesUpdatedAt,
                    Attributes = DeviceTypeAttributes.Mock,
                    DeviceCategory = DeviceTypeCategories.Camera
                },
                new DeviceType
                {
                    Id = Guid.Parse("520fd1ac-d582-4f36-781f-08df24923dd8"),
                    Name = "ESP32-S3 With Tamper Protection",
                    Description = "Camera with lid, movement and rotation detection. If tampering is detected, the alarm sounds.",
                    IconName = "camera.svg",
                    IconUpdatedAt = _filesUpdatedAt,
                    Attributes = DeviceTypeAttributes.AlarmSound | DeviceTypeAttributes.TamperDetection,
                    MainBoard = "Freenove ESP32-S3 WROOM",
                    DeviceCategory = DeviceTypeCategories.Camera
                },
                new DeviceType
                {
                    Id = Guid.Parse("a6cd3578-acd5-4354-1901-08df053f58df"),
                    Name = "Smoke Alarm Detector",
                    Description = "Listens to a regular smoke detector and alerts the server when it sounds. Sends a health report every 24 hours.",
                    IconName = "smoke-alarm.png",
                    IconUpdatedAt = _smokeAlarmFilesUpdatedAt,
                    Attributes = DeviceTypeAttributes.BatteryPowered,
                    MainBoard = _superMiniBoard,
                    DeviceCategory = DeviceTypeCategories.SmokeAlarm
                },
                new DeviceType
                {
                    Id = Guid.Parse("4e652a6c-6b7e-4d88-dfb5-08df5f9e2100"),
                    Name = "Water Leak Detector",
                    Description = "Detects water along a sensing rope and alerts the server right away. Sends a health report every 24 hours.",
                    IconName = "water-leak.svg",
                    IconUpdatedAt = _filesUpdatedAt,
                    Attributes = DeviceTypeAttributes.BatteryPowered,
                    MainBoard = _superMiniBoard,
                    DeviceCategory = DeviceTypeCategories.WaterLeak
                },
                new DeviceType
                {
                    Id = Guid.Parse("735222f1-daba-4d61-2ba9-08df606d416c"),
                    Name = "Environment Sensor",
                    Description = "Measures temperature, humidity, carbon dioxide, fine particles, volatile organic compounds and nitrogen oxides.",
                    IconName = "environment-sensor.png",
                    IconUpdatedAt = _filesUpdatedAt,
                    Attributes = DeviceTypeAttributes.AlarmSound,
                    MainBoard = _superMiniBoard,
                    DeviceCategory = DeviceTypeCategories.EnvironmentSensor
                },
                new DeviceType
                {
                    Id = Guid.Parse("7068fa7f-2d54-460b-9f22-4d81068eb6d1"),
                    Name = "Vent Fan",
                    Description = "Ventilates the room with a fan behind a motorized door.",
                    IconName = "vent-fan.png",
                    IconUpdatedAt = _filesUpdatedAt,
                    Attributes = DeviceTypeAttributes.OutdoorUse | DeviceTypeAttributes.AlarmSound,
                    MainBoard = "ESP32 DevKit",
                    DeviceCategory = DeviceTypeCategories.VentFan
                });
        }

        private static void SeedCategorySettings(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DeviceCategorySettings>().HasData(
                new DeviceCategorySettings
                {
                    DeviceCategory = DeviceTypeCategories.Camera,
                    ExpectedCommunicationPeriod = CommunicationPeriod.OneMinute
                },
                new DeviceCategorySettings
                {
                    DeviceCategory = DeviceTypeCategories.SmokeAlarm,
                    ExpectedCommunicationPeriod = CommunicationPeriod.TwoDays,
                    TelemetryRetention = SmokeAlarmConfigurationDefaults.TelemetryRetention,
                    PreviewVideoName = "smoke-alarm.webm",
                    PreviewVideoUpdatedAt = _smokeAlarmFilesUpdatedAt
                },
                new DeviceCategorySettings
                {
                    DeviceCategory = DeviceTypeCategories.WaterLeak,
                    ExpectedCommunicationPeriod = CommunicationPeriod.TwoDays
                },
                new DeviceCategorySettings
                {
                    DeviceCategory = DeviceTypeCategories.EnvironmentSensor,
                    ExpectedCommunicationPeriod = CommunicationPeriod.OneMinute,
                    PreviewVideoName = "environment-sensor.webm",
                    PreviewVideoUpdatedAt = _filesUpdatedAt
                },
                new DeviceCategorySettings
                {
                    DeviceCategory = DeviceTypeCategories.VentFan,
                    ExpectedCommunicationPeriod = CommunicationPeriod.OneMinute,
                    PreviewVideoName = "vent-fan.webm",
                    PreviewVideoUpdatedAt = _filesUpdatedAt
                });
        }
    }
}
