#include "config.h"
#include "device_command.h"
#include "leak_event.h"
#include "rope_sensor.h"
#include "battery_gauge.h"
#include "secret_store.h"
#include "wifi_manager.h"
#include "provision_ap.h"
#include "preprovision_client.h"
#include "data_channel.h"
#include <Arduino.h>
#include <ArduinoJson.h>
#include <WiFi.h>
#include <esp_sleep.h>
#include "driver/rtc_io.h"

static constexpr size_t DETECTOR_PAYLOAD_LEN = 18;

RTC_DATA_ATTR static uint32_t _bootCount = 0;
RTC_DATA_ATTR static time_t _lastReportAt = 0;
RTC_DATA_ATTR static time_t _routineWakeAt = 0;
RTC_DATA_ATTR static bool _leakActive = false;
RTC_DATA_ATTR static bool _leakDetectedPending = false;
RTC_DATA_ATTR static bool _leakClearPending = false;
RTC_DATA_ATTR static uint8_t _dryChecks = 0;

static DeviceCredentials _credentials;
static uint8_t _payload[DETECTOR_PAYLOAD_LEN];
static bool _provisioning = false;
static bool _radioStarted = false;
static bool _configChanged = false;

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

static uint16_t ToMillivolts(float volts)
{
  return (uint16_t)lroundf(constrain(volts, 0.0f, 65.0f) * 1000.0f);
}

static void BuildPayload(LeakEvent event, float percent, float volts, float chargeSenseVolts, bool charging, const RopeReading &reading)
{
  _payload[0] = DETECTOR_PAYLOAD_VERSION;
  _payload[1] = (uint8_t)event;
  _payload[2] = (percent < 0.0f) ? 0xFF : (uint8_t)lroundf(constrain(percent, 0.0f, 100.0f));
  PutBigEndian16(_payload + 3, ToMillivolts(volts));
  _payload[5] = (charging ? 0x01 : 0x00) | (_leakActive ? 0x02 : 0x00);
  PutBigEndian32(_payload + 6, _bootCount);
  PutBigEndian16(_payload + 10, ToMillivolts(chargeSenseVolts));
  PutBigEndian16(_payload + 12, ToMillivolts(battery_gauge::GetChargeSenseThreashold()));
  PutBigEndian16(_payload + 14, rope_sensor::ToKiloohms(reading));
  PutBigEndian16(_payload + 16, (uint16_t)min(reading.senseMillivolts, (uint32_t)UINT16_MAX));
}

static void ApplyNewConfig(const uint8_t *json, size_t length)
{
  JsonDocument document;
  DeserializationError error = deserializeJson(document, json, length);
  if (error)
  {
    DEBUG_PRINT(String("Config: parse failed ") + error.c_str());
    return;
  }

  const char *nvsKey = battery_gauge::GetChargeSenseNVSKey();

  if (!document[nvsKey].is<float>())
  {
    DEBUG_PRINT(String("Config: no numeric ") + nvsKey + " in payload, ignoring");
    return;
  }

  const float newChargeSenseThresholdVoltage = document[nvsKey].as<float>();

  if (fabsf(newChargeSenseThresholdVoltage - battery_gauge::GetChargeSenseThreashold()) < CHARGE_SENSE_THRESHOLD_EPSILON_VOLTS)
  {
    DEBUG_PRINT("Config: charge sense threshold already in effect, ignoring");
    return;
  }

  if (!battery_gauge::SetNewChargeSenseThreashold(newChargeSenseThresholdVoltage))
    return;

  String threshold = String(newChargeSenseThresholdVoltage);
  secret_store::saveToNvs(nvsKey, threshold);

  DEBUG_PRINT(String("New charge sense threshold saved: ") + threshold);

  _configChanged = true;
}

static void HandleCommand(DeviceCommand command, const uint8_t *payload, size_t payloadLength)
{
  switch (command)
  {
  case DeviceCommand::SaveNewConfig:
    ApplyNewConfig(payload, payloadLength);
    if (_configChanged)
    {
      ESP.restart();
      return;
    }
    break;
  default:
    DEBUG_PRINT(String("Command: ignored code ") + (int)command);
    break;
  }
}

static bool WaitForAck(uint32_t timeoutMs)
{
  uint8_t message[DATA_CHANNEL_MAX_MESSAGE_SIZE];
  size_t messageLength = 0;
  const uint32_t start = millis();

  while ((millis() - start) < timeoutMs)
  {
    while (data_channel::Receive(message, sizeof(message), messageLength))
    {
      if (messageLength < 2 || message[0] != DEVICE_COMMAND_VERSION)
      {
        DEBUG_PRINT("Command: unsupported message envelope");
        continue;
      }

      const DeviceCommand command = (DeviceCommand)message[1];

      if (command == DeviceCommand::PayloadAck)
      {
        DEBUG_PRINT(String("Server acknowledged the payload after ") + (millis() - start) + " ms");
        return true;
      }

      HandleCommand(command, message + 2, messageLength - 2);
    }

    if (!data_channel::IsActive())
    {
      DEBUG_PRINT("Data channel dropped before the acknowledgement arrived");
      return false;
    }

    delay(5);
  }

  DEBUG_PRINT(String("No acknowledgement within ") + timeoutMs + " ms, treating the report as lost");
  return false;
}

static bool LoadCredentials()
{
  if (secret_store::loadFromCompileTime(_credentials))
    return true;
  return secret_store::loadFromNvs(_credentials);
}

static void LoadConfigFromNVS()
{
  String voltage;

  if (!secret_store::loadFromNvs(battery_gauge::GetChargeSenseNVSKey(), voltage))
  {
    DEBUG_PRINT(String("Config: no stored charge sense threshold, using ") + CHARGE_SENSE_THRESHOLD_VOLTS + " V");
    return;
  }

  battery_gauge::SetNewChargeSenseThreashold(voltage.toFloat());

  DEBUG_PRINT(String("Config: charge sense threshold restored from storage: ") + voltage);
}

static bool DeliverPayload()
{
  for (int attempt = 1; attempt <= MAX_SEND_ATTEMPTS; attempt++)
  {
    if (!data_channel::IsActive() && !data_channel::Begin(_credentials, ServerTcpPort))
    {
      DEBUG_PRINT(String("Attempt ") + attempt + ": data channel would not open");
    }
    else
    {
      data_channel::SendTiming timing;
      if (!data_channel::Send(_payload, DETECTOR_PAYLOAD_LEN, &timing))
      {
        DEBUG_PRINT(String("Attempt ") + attempt + ": data channel rejected the payload");
      }
      else
      {
        DEBUG_PRINT(String("Attempt ") + attempt + ": queued, encrypt " + timing.encryptUs + " us");
        if (WaitForAck(ACK_TIMEOUT_MS))
          return true;
      }
    }

    data_channel::End();

    if (attempt < MAX_SEND_ATTEMPTS)
    {
      DEBUG_PRINT(String("Retrying in ") + SEND_RETRY_DELAY_MS + " ms");
      delay(SEND_RETRY_DELAY_MS);
    }
  }

  DEBUG_PRINT(String("Gave up after ") + MAX_SEND_ATTEMPTS + " attempts, the report will be retried on the next wake");
  return false;
}

static bool SendEvent(LeakEvent event, float percent, float volts, float chargeSenseVolts, bool charging, const RopeReading &reading)
{
  if (!wifi_manager::connect(_credentials.wifiSsid, _credentials.wifiPass, WIFI_CONNECT_TIMEOUT_MS))
  {
    DEBUG_PRINT("WiFi connect failed, dropping this report");
    _radioStarted = true;
    return false;
  }
  _radioStarted = true;

  if (!secret_store::isPaired())
  {
    if (preprovision_client::verify(_credentials) != preprovision_client::SUCCESS)
    {
      DEBUG_PRINT("Preprovision verification failed");
      return false;
    }
    secret_store::setPaired(true);
  }

  BuildPayload(event, percent, volts, chargeSenseVolts, charging, reading);

  if (DEBUG_ON)
  {
    String hex;
    for (size_t i = 0; i < DETECTOR_PAYLOAD_LEN; i++)
    {
      if (_payload[i] < 0x10)
        hex += '0';
      hex += String(_payload[i], HEX);
      hex += ' ';
    }
    DEBUG_PRINT(String("Payload ") + DETECTOR_PAYLOAD_LEN + " bytes: " + hex);
  }

  const bool acknowledged = DeliverPayload();
  data_channel::End();
  return acknowledged;
}

static void Sleep(uint32_t seconds)
{
  if (_radioStarted)
  {
    delay(NETWORK_SETTLE_MS);
    DEBUG_PRINT(String("Radio settle ") + NETWORK_SETTLE_MS + " ms done, powering Wi-Fi down");
    WiFi.disconnect(true);
    WiFi.mode(WIFI_OFF);
    _radioStarted = false;
  }

  uint64_t wakeMask = 1ULL << RESET_BUTTON_PIN;

  // While a leak is active the rope is left unpowered so no current flows through
  // the water, which is what corrodes the conductors. The timer checks it instead.
  if (_leakActive)
  {
    seconds = LEAK_CHECK_SLEEP_SECONDS;
    rope_sensor::DisarmForSleep();
    DEBUG_PRINT("Leak active, rope unpowered, short sleep without the rope wake armed");
  }
  else
  {
    if (!rope_sensor::ArmForSleep())
      DEBUG_PRINT("Rope reads wet while arming, the wake will fire straight away");

    wakeMask |= 1ULL << ROPE_SENSE_PIN;
  }

  esp_sleep_enable_ext1_wakeup(wakeMask, ESP_EXT1_WAKEUP_ANY_LOW);

  battery_gauge::PrepareForSleep();

  esp_sleep_enable_timer_wakeup((uint64_t)seconds * 1000000ULL);

  DEBUG_PRINT(String("Sleeping for ") + seconds + " s");
  if (DEBUG_ON)
  {
    Serial.flush();
    delay(SERIAL_DRAIN_MS);
  }

  esp_deep_sleep_start();
}

static void SleepForRoutineInterval()
{
  _routineWakeAt = time(nullptr) + SLEEP_INTERVAL_SECONDS;
  Sleep(SLEEP_INTERVAL_SECONDS);
}

static void ReportAndSleep(LeakEvent event, const RopeReading &reading)
{
  const float volts = battery_gauge::ReadVolts();
  const float chargeSenseVolts = battery_gauge::ReadChargeSenseVolts();
  const float percent = battery_gauge::VoltsToPercent(volts);
  const bool charging = battery_gauge::IsCharging();

  DEBUG_PRINT(String("Event ") + (int)event + ": " + percent + " %, " + volts + " V, charge sense " + chargeSenseVolts + " V, charging=" + charging +
              ", rope " + reading.senseMillivolts + " mV (" + rope_sensor::ToKiloohms(reading) + " kiloohm), leak active=" + _leakActive);

  const bool delivered = !NO_SERVER && LoadCredentials() && SendEvent(event, percent, volts, chargeSenseVolts, charging, reading);

  if (delivered)
  {
    _lastReportAt = time(nullptr);

    if (event == LeakEvent::LeakDetected)
      _leakDetectedPending = false;

    if (event == LeakEvent::LeakCleared)
      _leakClearPending = false;
  }

  SleepForRoutineInterval();
}

static void StartLeak(const RopeReading &reading)
{
  _leakActive = true;
  _leakDetectedPending = true;
  _leakClearPending = false;
  _dryChecks = 0;

  DEBUG_PRINT("Water detected on the rope");

  ReportAndSleep(LeakEvent::LeakDetected, reading);
}

static void ReportWithFreshReading(LeakEvent event)
{
  const RopeReading reading = rope_sensor::Measure();

  if (reading.wet && !_leakActive)
  {
    StartLeak(reading);
    return;
  }

  ReportAndSleep(event, reading);
}

static LeakEvent RoutineEvent()
{
  return battery_gauge::IsCharging() ? LeakEvent::BatteryCharging : LeakEvent::None;
}

static void HandleLeakCheckWake()
{
  const RopeReading reading = rope_sensor::Measure();

  DEBUG_PRINT(String("Leak check: ") + reading.senseMillivolts + " mV, wet=" + reading.wet + ", dry checks so far " + _dryChecks);

  if (reading.wet)
  {
    _dryChecks = 0;

    if (_leakDetectedPending)
    {
      DEBUG_PRINT("Leak detection was not delivered yet, retrying");
      ReportAndSleep(LeakEvent::LeakDetected, reading);
      return;
    }

    Sleep(LEAK_CHECK_SLEEP_SECONDS);
    return;
  }

  _dryChecks++;

  if (_dryChecks < LEAK_CLEAR_DRY_CHECKS)
  {
    Sleep(LEAK_CHECK_SLEEP_SECONDS);
    return;
  }

  _leakActive = false;
  _leakDetectedPending = false;
  _leakClearPending = true;
  _dryChecks = 0;

  DEBUG_PRINT("Rope dry for long enough, leak cleared");

  ReportAndSleep(LeakEvent::LeakCleared, reading);
}

static void HandleTimerWake()
{
  if (_leakClearPending)
  {
    ReportWithFreshReading(LeakEvent::LeakCleared);
    return;
  }

  const bool charging = battery_gauge::IsCharging();
  const bool welfareDue = (time(nullptr) - _lastReportAt) >= WELFARE_INTERVAL_SECONDS;

  if (!charging && !welfareDue)
  {
    DEBUG_PRINT("Nothing to report this wake");
    SleepForRoutineInterval();
    return;
  }

  ReportWithFreshReading(charging ? LeakEvent::BatteryCharging : LeakEvent::BatteryWelfare);
}

static void HandleRopeWake()
{
  const RopeReading reading = rope_sensor::Measure();

  DEBUG_PRINT(String("Rope wake: ") + reading.senseMillivolts + " mV, wet=" + reading.wet);

  if (reading.wet)
  {
    StartLeak(reading);
    return;
  }

  const time_t now = time(nullptr);

  if (now >= _routineWakeAt)
  {
    DEBUG_PRINT("Rope reads dry, the routine wake is due");
    HandleTimerWake();
    return;
  }

  DEBUG_PRINT("Rope reads dry after settling, treating the wake as spurious");
  Sleep(_routineWakeAt - now);
}

static void HandleButtonWake()
{
  const uint32_t pressStart = millis();

  while (digitalRead(RESET_BUTTON_PIN) == LOW)
  {
    if ((millis() - pressStart) >= RESET_BUTTON_HOLD_MS)
    {
      DEBUG_PRINT("Reset button held, clearing stored credentials");
      secret_store::clearAll();
      delay(500);
      ESP.restart();
      return;
    }
    delay(10);
  }

  DEBUG_PRINT("Reset button tapped, sending a manual report");

  ReportWithFreshReading(RoutineEvent());
}

static bool ResetButtonHeld()
{
  const uint32_t windowStart = millis();
  uint32_t pressStart = 0;

  while ((millis() - windowStart) < RESET_BUTTON_WINDOW_MS)
  {
    if (digitalRead(RESET_BUTTON_PIN) == LOW)
    {
      if (pressStart == 0)
        pressStart = millis();
      else if ((millis() - pressStart) >= RESET_BUTTON_HOLD_MS)
        return true;
    }
    else
    {
      pressStart = 0;
    }
    delay(10);
  }

  return false;
}

static void HandleColdBoot()
{
  if (ResetButtonHeld())
  {
    DEBUG_PRINT("Reset button held, clearing stored credentials");
    secret_store::clearAll();
    delay(500);
    ESP.restart();
    return;
  }

  if (LoadCredentials() || NO_SERVER)
  {
    ReportWithFreshReading(RoutineEvent());
    return;
  }

  DEBUG_PRINT("No credentials stored, starting the setup access point");
  if (!provision_ap::begin())
  {
    DEBUG_PRINT("Failed to start the setup access point, sleeping instead");
    SleepForRoutineInterval();
    return;
  }

  _radioStarted = true;
  DEBUG_PRINT("Join Wi-Fi: " + provision_ap::apSsid() + " and scan the wizard code with your phone");
  _provisioning = true;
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

  ReportWithFreshReading(RoutineEvent());
}

void setup()
{
  const esp_sleep_wakeup_cause_t wakeCause = esp_sleep_get_wakeup_cause();
  const bool coldBoot = (wakeCause != ESP_SLEEP_WAKEUP_TIMER) && (wakeCause != ESP_SLEEP_WAKEUP_EXT1);

  _bootCount++;

  if (DEBUG_ON)
  {
    Serial.begin(115200);
    if (coldBoot)
    {
      const uint32_t serialStart = millis();
      while (!Serial && (millis() - serialStart) < 3000)
      {
        delay(10);
      }
      delay(300);
    }
  }

  DEBUG_PRINT("=================================");
  DEBUG_PRINT("Water leak detector " FIRMWARE_VERSION);
  DEBUG_PRINT(String("Wake cause ") + (int)wakeCause + ", boot " + _bootCount + ", leak active " + _leakActive);
  DEBUG_PRINT("=================================");

  rope_sensor::Begin(!_leakActive);
  battery_gauge::Begin();
  rtc_gpio_hold_dis((gpio_num_t)RESET_BUTTON_PIN);
  pinMode(RESET_BUTTON_PIN, INPUT_PULLUP);

  if (!secret_store::begin())
  {
    DEBUG_PRINT("Failed to open the credential storage namespace");
  }

  LoadConfigFromNVS();

  if (wakeCause == ESP_SLEEP_WAKEUP_EXT1)
  {
    const uint64_t wokeBy = esp_sleep_get_ext1_wakeup_status();
    if ((wokeBy & (1ULL << RESET_BUTTON_PIN)) != 0)
      HandleButtonWake();
    else
      HandleRopeWake();
    return;
  }

  if (wakeCause == ESP_SLEEP_WAKEUP_TIMER)
  {
    if (_leakActive)
      HandleLeakCheckWake();
    else
      HandleTimerWake();
    return;
  }

  HandleColdBoot();
}

void loop()
{
  if (_provisioning)
  {
    DoProvisioning();
    return;
  }

  delay(100);
}
