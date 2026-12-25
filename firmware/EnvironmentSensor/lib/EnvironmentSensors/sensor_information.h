#pragma once

#include "self_test_result.h"
#include <Arduino.h>

struct SensorInformation
{
  char productName[32] = {};
  char serialNumber[32] = {};
  uint8_t firmwareMajor = 0;
  uint8_t firmwareMinor = 0;
  uint8_t hardwareMajor = 0;
  uint8_t hardwareMinor = 0;
  uint8_t protocolMajor = 0;
  uint8_t protocolMinor = 0;
  uint64_t scd40SerialNumber = 0;
  SelfTestResult scd40SelfTest = SelfTestResult::NotRun;
};
