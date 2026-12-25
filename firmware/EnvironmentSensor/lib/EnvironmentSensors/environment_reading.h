#pragma once

#include <Arduino.h>

struct EnvironmentReading
{
  bool scd40Available = false;
  bool sen55Available = false;
  bool usesBackupTemperature = false;
  uint32_t sen55Status = 0;

  float carbonDioxide = NAN;
  float temperature = NAN;
  float humidity = NAN;

  float massPm1 = NAN;
  float massPm2p5 = NAN;
  float massPm4 = NAN;
  float massPm10 = NAN;

  float countPm0p5 = NAN;
  float countPm1 = NAN;
  float countPm2p5 = NAN;
  float countPm4 = NAN;
  float countPm10 = NAN;
  float typicalParticleSize = NAN;

  float vocIndex = NAN;
  float noxIndex = NAN;
};
