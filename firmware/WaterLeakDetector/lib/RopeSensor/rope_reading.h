#pragma once

#include <Arduino.h>

struct RopeReading
{
  bool wet;
  uint32_t senseMillivolts;
  float ropeOhms;
};
