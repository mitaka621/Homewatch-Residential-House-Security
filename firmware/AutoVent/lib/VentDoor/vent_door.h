#pragma once

#include "vent_state.h"
#include <Arduino.h>

namespace vent_door
{
  typedef void (*MovementHandler)();

  void Begin();

  void SetMovementHandler(MovementHandler handler);

  bool Open();

  bool Close();

  VentState State();

  bool IsLimitSwitchPressed();

  bool IsPositionAbnormal();
}
