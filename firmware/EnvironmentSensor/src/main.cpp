#include "alarm_command.h"
#include "buzzer.h"
#include "config.h"
#include "device_command.h"
#include "environment_sensor_command.h"
#include "environment_sensors.h"
#include "secret_store.h"
#include "wifi_manager.h"
#include "provision_ap.h"
#include "preprovision_client.h"
#include "data_channel.h"
#include <Arduino.h>
#include <ArduinoJson.h>

static constexpr size_t ENVIRONMENT_PAYLOAD_LEN = 93;
static constexpr size_t PRODUCT_NAME_LEN = 8;
static constexpr size_t SERIAL_NUMBER_LEN = 24;
static constexpr uint16_t INVALID_UNSIGNED = 0xFFFF;
static constexpr int16_t INVALID_SIGNED = 0x7FFF;

static DeviceCredentials _credentials;
static uint8_t _payload[ENVIRONMENT_PAYLOAD_LEN];
static bool _provisioning = false;

static EnvironmentSettings _settings;
static bool _settingsChanged = false;
static uint32_t _pendingCommands = 0;

static uint32_t _lastReportAttemptMs = 0;
static uint32_t _reportDelayMs = FIRST_REPORT_DELAY_MS;

static bool _connected = false;
static uint32_t _lastConnectAttemptMs = 0;
static uint32_t _connectDelayMs = 0;

static bool _resetButtonHeld = false;
static uint32_t _resetButtonPressStartMs = 0;

static void PutBigEndian16(uint8_t *out, uint16_t value)
{
  out[0] = (uint8_t)(value >> 8);
  out[1] = (uint8_t)value;
}

static void PutBigEndian32(uint8_t *out, uint32_t value)
{
  out[0] = (uint8_t)(value >> 24);
  out[1] = (uint8_t)(value >> 16);
  out[2] = (uint8_t)(value >> 8);
  out[3] = (uint8_t)value;
}

static uint16_t ToScaled(float value, float scale)
{
  if (isnan(value))
    return INVALID_UNSIGNED;
  return (uint16_t)lroundf(constrain(value * scale, 0.0f, 65534.0f));
}

static int16_t ToScaledSigned(float value, float scale)
{
  if (isnan(value))
    return INVALID_SIGNED;
  return (int16_t)lroundf(constrain(value * scale, -32768.0f, 32766.0f));
}

static void AppendSettingsAndInformation()
{
  const SensorInformation &information = environment_sensors::GetInformation();

  PutBigEndian32(_payload + 40, _settings.fanCleaningIntervalSeconds);
  PutBigEndian16(_payload + 44, (uint16_t)ToScaledSigned(_settings.temperatureOffset, 100.0f));
  PutBigEndian16(_payload + 46, _settings.altitudeMeters);
  _payload[48] = _settings.automaticSelfCalibration ? 1 : 0;
  _payload[49] = (uint8_t)information.scd40SelfTest;

  // strncpy fills the rest of each field with zeros.
  strncpy((char *)_payload + 50, information.productName, PRODUCT_NAME_LEN);
  strncpy((char *)_payload + 58, information.serialNumber, SERIAL_NUMBER_LEN);

  _payload[82] = information.firmwareMajor;
  _payload[83] = information.firmwareMinor;
  _payload[84] = information.hardwareMajor;
  _payload[85] = information.hardwareMinor;
  _payload[86] = information.protocolMajor;
  PutBigEndian16(_payload + 87, (uint16_t)(information.scd40SerialNumber >> 32));
  PutBigEndian32(_payload + 89, (uint32_t)information.scd40SerialNumber);
}

static void BuildPayload(const EnvironmentReading &reading)
{
  _payload[0] = ENVIRONMENT_PAYLOAD_VERSION;
  _payload[1] = (reading.scd40Available ? 0x01 : 0x00) |
                (reading.sen55Available ? 0x02 : 0x00) |
                (reading.usesBackupTemperature ? 0x04 : 0x00);
  PutBigEndian32(_payload + 2, millis() / 1000UL);
  PutBigEndian32(_payload + 6, reading.sen55Status);
  PutBigEndian16(_payload + 10, ToScaled(reading.carbonDioxide, 1.0f));
  PutBigEndian16(_payload + 12, (uint16_t)ToScaledSigned(reading.temperature, 100.0f));
  PutBigEndian16(_payload + 14, ToScaled(reading.humidity, 100.0f));
  PutBigEndian16(_payload + 16, ToScaled(reading.massPm1, 10.0f));
  PutBigEndian16(_payload + 18, ToScaled(reading.massPm2p5, 10.0f));
  PutBigEndian16(_payload + 20, ToScaled(reading.massPm4, 10.0f));
  PutBigEndian16(_payload + 22, ToScaled(reading.massPm10, 10.0f));
  PutBigEndian16(_payload + 24, ToScaled(reading.countPm0p5, 10.0f));
  PutBigEndian16(_payload + 26, ToScaled(reading.countPm1, 10.0f));
  PutBigEndian16(_payload + 28, ToScaled(reading.countPm2p5, 10.0f));
  PutBigEndian16(_payload + 30, ToScaled(reading.countPm4, 10.0f));
  PutBigEndian16(_payload + 32, ToScaled(reading.countPm10, 10.0f));
  PutBigEndian16(_payload + 34, ToScaled(reading.typicalParticleSize, 1000.0f));
  PutBigEndian16(_payload + 36, ToScaled(reading.vocIndex, 10.0f));
  PutBigEndian16(_payload + 38, ToScaled(reading.noxIndex, 10.0f));
  AppendSettingsAndInformation();
}

static void PrintReading(const EnvironmentReading &reading)
{
  if (!DEBUG_ON)
    return;

  Serial.printf("Reading at %lu s: SCD40 %s, SEN55 %s, status 0x%08lX\n", millis() / 1000UL,
                reading.scd40Available ? "ok" : "missing", reading.sen55Available ? "ok" : "missing", (unsigned long)reading.sen55Status);
  Serial.printf("  %.0f ppm, %.2f C, %.2f %%%s\n", reading.carbonDioxide, reading.temperature, reading.humidity,
                reading.usesBackupTemperature ? " (temperature and humidity from the SCD40)" : "");
  Serial.printf("  mass %.1f / %.1f / %.1f / %.1f ug/m3\n", reading.massPm1, reading.massPm2p5, reading.massPm4, reading.massPm10);
  Serial.printf("  count %.1f / %.1f / %.1f / %.1f / %.1f per cm3, typical size %.3f um\n", reading.countPm0p5, reading.countPm1,
                reading.countPm2p5, reading.countPm4, reading.countPm10, reading.typicalParticleSize);
  Serial.printf("  VOC index %.1f, NOx index %.1f\n", reading.vocIndex, reading.noxIndex);
}

static void SaveSetting(const char *key, String value)
{
  if (!secret_store::saveToNvs(key, value))
    DEBUG_PRINT(String("Config: could not store ") + key);
}

static void LoadSettings()
{
  String value;
  if (secret_store::loadFromNvs("FanInterval", value))
    _settings.fanCleaningIntervalSeconds = strtoul(value.c_str(), nullptr, 10);
  if (secret_store::loadFromNvs("TempOffset", value))
    _settings.temperatureOffset = value.toFloat();
  if (secret_store::loadFromNvs("Altitude", value))
    _settings.altitudeMeters = (uint16_t)value.toInt();
  if (secret_store::loadFromNvs("SelfCalibrate", value))
    _settings.automaticSelfCalibration = value == "1";
}

static void ReadNewConfig(const uint8_t *json, size_t length)
{
  JsonDocument document;
  if (deserializeJson(document, json, length))
  {
    DEBUG_PRINT("Config: parse failed");
    return;
  }

  _settings.fanCleaningIntervalSeconds = document["FanCleaningIntervalSeconds"] | _settings.fanCleaningIntervalSeconds;
  _settings.temperatureOffset = document["TemperatureOffset"] | _settings.temperatureOffset;
  _settings.altitudeMeters = document["Altitude"] | _settings.altitudeMeters;
  _settings.automaticSelfCalibration = document["AutomaticSelfCalibration"] | _settings.automaticSelfCalibration;
  _settingsChanged = true;
}

static bool TakePendingCommand(EnvironmentSensorCommand command)
{
  const uint32_t mask = 1UL << (uint8_t)command;
  const bool pending = (_pendingCommands & mask) != 0;
  _pendingCommands &= ~mask;
  return pending;
}

static void RunPendingWork()
{
  if (_settingsChanged)
  {
    _settingsChanged = false;
    SaveSetting("FanInterval", String(_settings.fanCleaningIntervalSeconds));
    SaveSetting("TempOffset", String(_settings.temperatureOffset, 2));
    SaveSetting("Altitude", String(_settings.altitudeMeters));
    SaveSetting("SelfCalibrate", _settings.automaticSelfCalibration ? "1" : "0");
    environment_sensors::ApplySettings(_settings);
  }

  if (TakePendingCommand(EnvironmentSensorCommand::RestartSensors))
    environment_sensors::RestartSensors();
  if (TakePendingCommand(EnvironmentSensorCommand::RunCarbonDioxideSelfTest))
    environment_sensors::RunScd40SelfTest();
  if (TakePendingCommand(EnvironmentSensorCommand::ClearSensorFaults))
    environment_sensors::ClearSen55Faults();
  if (TakePendingCommand(EnvironmentSensorCommand::StartFanCleaning))
    environment_sensors::StartFanCleaning();
}

static void QueueEnvironmentSensorCommand(EnvironmentSensorCommand command)
{
  switch (command)
  {
  case EnvironmentSensorCommand::StartFanCleaning:
  case EnvironmentSensorCommand::ClearSensorFaults:
  case EnvironmentSensorCommand::RestartSensors:
  case EnvironmentSensorCommand::RunCarbonDioxideSelfTest:
    _pendingCommands |= 1UL << (uint8_t)command;
    break;
  default:
    DEBUG_PRINT(String("Command: ignored environment sensor code ") + (int)command);
    break;
  }
}

static void RunDeviceSpecificCommand(uint8_t command)
{
  switch (command)
  {
  case (uint8_t)AlarmCommand::TriggerSecurityAlarm:
    buzzer::setActive(true);
    break;
  case (uint8_t)AlarmCommand::ResetSecurityAlarm:
    buzzer::setActive(false);
    break;
  default:
    QueueEnvironmentSensorCommand((EnvironmentSensorCommand)command);
    break;
  }
}

static void HandleCommand(DeviceCommand command, const uint8_t *payload, size_t payloadLength)
{
  switch (command)
  {
  case DeviceCommand::SaveNewConfig:
    ReadNewConfig(payload, payloadLength);
    break;
  case DeviceCommand::RunDeviceSpecificCommand:
    if (payloadLength > 0)
      RunDeviceSpecificCommand(payload[0]);
    break;
  default:
    DEBUG_PRINT(String("Command: ignored code ") + (int)command);
    break;
  }
}

static void ReceiveCommands()
{
  uint8_t message[DATA_CHANNEL_MAX_MESSAGE_SIZE];
  size_t messageLength = 0;

  while (data_channel::Receive(message, sizeof(message), messageLength))
  {
    if (messageLength < 2 || message[0] != DEVICE_COMMAND_VERSION)
    {
      DEBUG_PRINT("Command: unsupported message envelope");
      continue;
    }

    HandleCommand((DeviceCommand)message[1], message + 2, messageLength - 2);
  }
}

static bool Connect()
{
  if (!wifi_manager::isConnected() && !wifi_manager::connect(_credentials.wifiSsid, _credentials.wifiPass, WIFI_CONNECT_TIMEOUT_MS))
  {
    DEBUG_PRINT("WiFi connect failed");
    return false;
  }

  if (!secret_store::isPaired())
  {
    if (preprovision_client::verify(_credentials) != preprovision_client::SUCCESS)
    {
      DEBUG_PRINT("Preprovision verification failed. Hold the reset button for 5 seconds to start over.");
      return false;
    }
    secret_store::setPaired(true);
  }

  return data_channel::Begin(_credentials, ServerTcpPort);
}

static bool EnsureConnected()
{
  if (data_channel::IsActive())
    return true;

  if (_connected)
  {
    DEBUG_PRINT("Connection closed");
    _connected = false;
    _lastConnectAttemptMs = millis();
    _connectDelayMs = RECONNECT_DELAY_MS;
  }

  if (millis() - _lastConnectAttemptMs < _connectDelayMs)
    return false;

  _connected = Connect();
  _lastConnectAttemptMs = millis();
  _connectDelayMs = CONNECT_RETRY_DELAY_MS;
  DEBUG_PRINT(_connected ? "Connected to the server" : "Could not connect to the server");
  return _connected;
}

static void SendReport()
{
  const EnvironmentReading reading = environment_sensors::GetReading();
  PrintReading(reading);
  BuildPayload(reading);

  if (!data_channel::Send(_payload, ENVIRONMENT_PAYLOAD_LEN))
  {
    DEBUG_PRINT("Report failed");
    data_channel::End();
  }
}

static void DoReporting()
{
  const bool reportDue = millis() - _lastReportAttemptMs >= _reportDelayMs;

  if (NO_SERVER)
  {
    if (!reportDue)
      return;
    _lastReportAttemptMs = millis();
    _reportDelayMs = SENSOR_RESTART_INTERVAL_MS;
    PrintReading(environment_sensors::GetReading());
    return;
  }

  if (!EnsureConnected())
    return;

  ReceiveCommands();

  if (_settingsChanged || _pendingCommands != 0)
  {
    RunPendingWork();
    _lastReportAttemptMs = millis();
    _reportDelayMs = REPORT_AFTER_COMMAND_DELAY_MS;
    return;
  }

  if (reportDue)
  {
    _lastReportAttemptMs = millis();
    _reportDelayMs = REPORT_INTERVAL_MS;
    SendReport();
  }
}

static void DoProvisioning()
{
  DeviceCredentials received;
  if (provision_ap::tick(received) != provision_ap::RECEIVED)
    return;

  _credentials = received;
  if (!secret_store::saveToNvs(_credentials))
  {
    DEBUG_PRINT("Failed to save credentials to storage");
  }
  secret_store::setPaired(false);

  delay(1500);
  provision_ap::end();
  _provisioning = false;
  _reportDelayMs = 0;
}

static void HandleResetButton()
{
  if (digitalRead(RESET_BUTTON_PIN) == HIGH)
  {
    _resetButtonHeld = false;
    return;
  }

  if (!_resetButtonHeld)
  {
    _resetButtonHeld = true;
    _resetButtonPressStartMs = millis();
    return;
  }

  if (millis() - _resetButtonPressStartMs >= RESET_BUTTON_HOLD_MS)
  {
    DEBUG_PRINT("Reset button held: clearing the stored credentials and restarting");
    secret_store::clearAll();
    delay(500);
    ESP.restart();
  }
}

static void LoadCredentialsOrStartProvisioning()
{
  if (secret_store::loadFromCompileTime(_credentials) || secret_store::loadFromNvs(_credentials))
    return;

  if (!provision_ap::begin())
  {
    DEBUG_PRINT("Failed to start the provisioning access point, restarting");
    delay(5000);
    ESP.restart();
  }

  DEBUG_PRINT("Join Wi-Fi: " + provision_ap::apSsid() + " and scan the wizard code with your phone");
  _provisioning = true;
}

void setup()
{
  buzzer::begin();
  pinMode(RESET_BUTTON_PIN, INPUT_PULLUP);

  if (DEBUG_ON)
  {
    Serial.begin(115200);
    const uint32_t serialStart = millis();
    while (!Serial && (millis() - serialStart) < 3000)
    {
      delay(10);
    }
    delay(300);
  }

  DEBUG_PRINT("=================================");
  DEBUG_PRINT("Environment sensor " FIRMWARE_VERSION);
  DEBUG_PRINT("=================================");

  if (!secret_store::begin())
  {
    DEBUG_PRINT("Failed to open the credential storage namespace");
  }

  LoadSettings();
  environment_sensors::Begin(_settings);

  if (!NO_SERVER)
    LoadCredentialsOrStartProvisioning();
}

void loop()
{
  HandleResetButton();
  environment_sensors::Tick();

  if (_provisioning)
    DoProvisioning();
  else
    DoReporting();

  delay(5);
}
