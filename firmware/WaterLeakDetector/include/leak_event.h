#pragma once

#include <Arduino.h>

enum class LeakEvent : uint8_t
{
  None = 0,
  LeakDetected = 1,
  LeakCleared = 2,
  BatteryWelfare = 3,
  BatteryCharging = 4,
};
