#pragma once

#include <Arduino.h>

enum class AlarmCommand : uint8_t
{
  ResetSecurityAlarm = 1,
  TriggerSecurityAlarm = 2
};
