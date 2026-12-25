#pragma once

#include <Arduino.h>

struct EnvironmentSettings
{
  uint32_t fanCleaningIntervalSeconds = 604800;
  float temperatureOffset = 0.0f;
  uint16_t altitudeMeters = 0;
  bool automaticSelfCalibration = true;
};
