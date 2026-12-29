#pragma once

#include <Arduino.h>

namespace fan_jam_detector
{
  void Tick();

  bool IsJammed();
}
