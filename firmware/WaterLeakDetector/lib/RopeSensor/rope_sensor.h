#pragma once

#include "rope_reading.h"
#include <Arduino.h>

namespace rope_sensor
{
  void Begin(bool armed);

  RopeReading Measure();

  uint16_t ToKiloohms(const RopeReading &reading);

  bool ArmForSleep();

  void DisarmForSleep();
}
