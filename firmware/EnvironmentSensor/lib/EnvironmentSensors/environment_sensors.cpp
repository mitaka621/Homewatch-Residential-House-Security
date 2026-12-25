#include "environment_sensors.h"
#include "config.h"
#include <SensirionI2CSen5x.h>
#include <SensirionI2cScd4x.h>
#include <Wire.h>

namespace environment_sensors
{
  struct SensorState
  {
    bool started = false;
    bool hasReading = false;
    uint8_t failures = 0;
    uint32_t lastPollMs = 0;
    uint32_t lastReadingMs = 0;
  };

  static SensirionI2cScd4x _scd40;
  static SensirionI2CSen5x _sen55;

  static SensorState _scd40State;
  static SensorState _sen55State;

  static EnvironmentReading _latest;
  static float _scd40Temperature = NAN;
  static float _scd40Humidity = NAN;

  static EnvironmentSettings _settings;
  static SensorInformation _information;

  static constexpr uint8_t VOC_STATE_LEN = 8;
  static uint8_t _vocState[VOC_STATE_LEN];
  static bool _hasVocState = false;
  static uint32_t _vocStateSavedMs = 0;

  static bool Succeeded(const char *operation, uint16_t error)
  {
    if (error == 0)
      return true;

    char message[128];
    errorToString(error, message, sizeof(message));
    DEBUG_PRINT(String("Sensor: ") + operation + " failed: " + message);
    return false;
  }

  static bool StartScd40()
  {
    // The sensor keeps measuring across a microcontroller reset and rejects a
    // second start until it is stopped.
    return Succeeded("SCD40 stop", _scd40.stopPeriodicMeasurement()) &&
           Succeeded("SCD40 serial number", _scd40.getSerialNumber(_information.scd40SerialNumber)) &&
           Succeeded("SCD40 altitude", _scd40.setSensorAltitude(_settings.altitudeMeters)) &&
           Succeeded("SCD40 self calibration", _scd40.setAutomaticSelfCalibrationEnabled(_settings.automaticSelfCalibration ? 1 : 0)) &&
           Succeeded("SCD40 start", _scd40.startPeriodicMeasurement());
  }

  static bool ApplySen55Settings()
  {
    return Succeeded("SEN55 cleaning interval", _sen55.setFanAutoCleaningInterval(_settings.fanCleaningIntervalSeconds)) &&
           Succeeded("SEN55 temperature offset", _sen55.setTemperatureOffsetSimple(_settings.temperatureOffset));
  }

  static bool ReadSen55Information()
  {
    bool firmwareDebug = false;
    return Succeeded("SEN55 product name", _sen55.getProductName((unsigned char *)_information.productName, sizeof(_information.productName))) &&
           Succeeded("SEN55 serial number", _sen55.getSerialNumber((unsigned char *)_information.serialNumber, sizeof(_information.serialNumber))) &&
           Succeeded("SEN55 version", _sen55.getVersion(_information.firmwareMajor, _information.firmwareMinor, firmwareDebug, _information.hardwareMajor, _information.hardwareMinor, _information.protocolMajor, _information.protocolMinor));
  }

  static bool StartSen55()
  {
    if (!Succeeded("SEN55 reset", _sen55.deviceReset()) || !ReadSen55Information() || !ApplySen55Settings())
      return false;

    if (_hasVocState && (millis() - _vocStateSavedMs) < VOC_STATE_MAX_AGE_MS)
      Succeeded("SEN55 restore gas state", _sen55.setVocAlgorithmState(_vocState, VOC_STATE_LEN));

    return Succeeded("SEN55 start", _sen55.startMeasurement());
  }

  static bool ReadScd40()
  {
    bool ready = false;
    if (!Succeeded("SCD40 data ready", _scd40.getDataReadyStatus(ready)))
      return false;
    if (!ready)
      return true;

    uint16_t carbonDioxide = 0;
    if (!Succeeded("SCD40 read", _scd40.readMeasurement(carbonDioxide, _scd40Temperature, _scd40Humidity)))
      return false;

    _latest.carbonDioxide = carbonDioxide;
    _scd40State.hasReading = true;
    _scd40State.lastReadingMs = millis();
    return true;
  }

  static void SaveVocState()
  {
    uint8_t state[VOC_STATE_LEN];
    if (!Succeeded("SEN55 gas state", _sen55.getVocAlgorithmState(state, VOC_STATE_LEN)))
      return;

    memcpy(_vocState, state, VOC_STATE_LEN);
    _hasVocState = true;
    _vocStateSavedMs = millis();
  }

  static bool ReadSen55()
  {
    bool ready = false;
    if (!Succeeded("SEN55 data ready", _sen55.readDataReady(ready)) ||
        !Succeeded("SEN55 status", _sen55.readDeviceStatus(_latest.sen55Status)))
      return false;
    // No new data arrives while the fan is being cleaned.
    if (!ready)
      return true;

    EnvironmentReading reading = _latest;

    if (!Succeeded("SEN55 particles", _sen55.readMeasuredPmValues(reading.massPm1, reading.massPm2p5, reading.massPm4, reading.massPm10, reading.countPm0p5, reading.countPm1, reading.countPm2p5, reading.countPm4, reading.countPm10, reading.typicalParticleSize)) ||
        !Succeeded("SEN55 read", _sen55.readMeasuredValues(reading.massPm1, reading.massPm2p5, reading.massPm4, reading.massPm10, reading.humidity, reading.temperature, reading.vocIndex, reading.noxIndex)))
      return false;

    _latest = reading;
    _sen55State.hasReading = true;
    _sen55State.lastReadingMs = millis();
    SaveVocState();
    return true;
  }

  static void Poll(SensorState &state, bool (*start)(), bool (*read)())
  {
    const uint32_t interval = state.started ? SENSOR_POLL_INTERVAL_MS : SENSOR_RESTART_INTERVAL_MS;
    if (millis() - state.lastPollMs < interval)
      return;
    state.lastPollMs = millis();

    if (!state.started)
    {
      state.started = start();
      state.failures = 0;
      return;
    }

    if (read())
    {
      state.failures = 0;
      return;
    }

    // A restart discards what the gas index algorithm has learned, so one bad
    // transfer is not enough to cause it.
    if (++state.failures >= SENSOR_MAX_FAILURES)
      state.started = false;
  }

  static bool IsFresh(const SensorState &state)
  {
    return state.hasReading && (millis() - state.lastReadingMs) < SENSOR_READING_MAX_AGE_MS;
  }

  void Begin(const EnvironmentSettings &settings)
  {
    _settings = settings;

    Wire.begin(I2C_SDA_PIN, I2C_SCL_PIN, I2C_CLOCK_HZ);
    delay(SENSOR_BOOT_MS);

    _scd40.begin(Wire, SCD40_I2C_ADDR_62);
    _sen55.begin(Wire);

    _scd40State.started = StartScd40();
    _sen55State.started = StartSen55();
    _scd40State.lastPollMs = millis();
    _sen55State.lastPollMs = millis();
  }

  void Tick()
  {
    Poll(_scd40State, StartScd40, ReadScd40);
    Poll(_sen55State, StartSen55, ReadSen55);
  }

  static void RestartScd40()
  {
    _scd40State.started = StartScd40();
    _scd40State.lastPollMs = millis();
  }

  const SensorInformation &GetInformation()
  {
    return _information;
  }

  void ApplySettings(const EnvironmentSettings &settings)
  {
    _settings = settings;

    if (_sen55State.started && !ApplySen55Settings())
      _sen55State.started = false;

    RestartScd40();
  }

  bool StartFanCleaning()
  {
    return _sen55State.started && Succeeded("SEN55 fan cleaning", _sen55.startFanCleaning());
  }

  bool ClearSen55Faults()
  {
    uint32_t statusBeforeClearing = 0;
    return Succeeded("SEN55 clear status", _sen55.readAndClearDeviceStatus(statusBeforeClearing)) &&
           Succeeded("SEN55 status", _sen55.readDeviceStatus(_latest.sen55Status));
  }

  void RestartSensors()
  {
    RestartScd40();
    _sen55State.started = StartSen55();
    _sen55State.lastPollMs = millis();
  }

  // Blocks for about 10 seconds.
  bool RunScd40SelfTest()
  {
    uint16_t sensorStatus = 0;
    const bool completed = Succeeded("SCD40 stop", _scd40.stopPeriodicMeasurement()) &&
                           Succeeded("SCD40 self test", _scd40.performSelfTest(sensorStatus));

    _information.scd40SelfTest = (completed && sensorStatus == 0) ? SelfTestResult::Passed : SelfTestResult::Failed;

    RestartScd40();
    return completed;
  }

  EnvironmentReading GetReading()
  {
    const bool scd40Fresh = IsFresh(_scd40State);

    EnvironmentReading reading;
    if (IsFresh(_sen55State))
    {
      reading = _latest;
      reading.sen55Available = true;
    }

    reading.scd40Available = scd40Fresh;
    reading.carbonDioxide = scd40Fresh ? _latest.carbonDioxide : NAN;

    if (scd40Fresh && (isnan(reading.temperature) || isnan(reading.humidity)))
    {
      reading.temperature = _scd40Temperature;
      reading.humidity = _scd40Humidity;
      reading.usesBackupTemperature = true;
    }

    return reading;
  }
}
