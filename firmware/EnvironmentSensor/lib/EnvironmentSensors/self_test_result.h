#pragma once

#include <Arduino.h>

enum class SelfTestResult : uint8_t
{
  NotRun = 0,
  Passed = 1,
  Failed = 2
};
