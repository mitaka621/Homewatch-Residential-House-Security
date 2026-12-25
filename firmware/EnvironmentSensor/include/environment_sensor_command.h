#pragma once

#include <Arduino.h>

enum class EnvironmentSensorCommand : uint8_t
{
  StartFanCleaning = 3,
  ClearSensorFaults = 4,
  RestartSensors = 5,
  RunCarbonDioxideSelfTest = 6
};
