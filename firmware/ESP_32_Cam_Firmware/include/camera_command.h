#pragma once

#include <Arduino.h>

enum class CameraCommand : uint8_t
{
  None = 0,
  SaveNewConfig = 3,
  RunDeviceSpecificCommand = 5
};
