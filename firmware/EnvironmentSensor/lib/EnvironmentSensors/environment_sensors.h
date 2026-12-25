#pragma once

#include "environment_reading.h"
#include "environment_settings.h"
#include "sensor_information.h"

namespace environment_sensors
{
  void Begin(const EnvironmentSettings &settings);

  void Tick();

  EnvironmentReading GetReading();

  const SensorInformation &GetInformation();

  void ApplySettings(const EnvironmentSettings &settings);

  bool StartFanCleaning();

  bool ClearSen55Faults();

  void RestartSensors();

  bool RunScd40SelfTest();
}
