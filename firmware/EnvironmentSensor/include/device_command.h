#pragma once

#include <Arduino.h>

enum class DeviceCommand : uint8_t
{
  None = 0,
  SaveNewConfig = 3,
  RunDeviceSpecificCommand = 5
};
