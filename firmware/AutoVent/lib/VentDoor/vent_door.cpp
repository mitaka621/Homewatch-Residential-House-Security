#include "vent_door.h"
#include "config.h"
#include <AccelStepper.h>

namespace vent_door
{
  static AccelStepper _stepper1(AccelStepper::FULL4WIRE, DOOR_M1_IN1_PIN, DOOR_M1_IN3_PIN, DOOR_M1_IN2_PIN, DOOR_M1_IN4_PIN);
  static AccelStepper _stepper2(AccelStepper::FULL4WIRE, DOOR_M2_IN1_PIN, DOOR_M2_IN3_PIN, DOOR_M2_IN2_PIN, DOOR_M2_IN4_PIN);
  static VentState _state = VentState::Unknown;
  static bool _isPositionAbnormal = false;
  static MovementHandler _movementHandler = nullptr;

  static void AnnounceMovement(VentState movement)
  {
    _state = movement;

    if (_movementHandler != nullptr)
    {
      _movementHandler();
    }
  }

  static void Engage(float maxSpeed, float acceleration)
  {
    _stepper1.enableOutputs();
    _stepper2.enableOutputs();
    _stepper1.setMaxSpeed(maxSpeed);
    _stepper1.setAcceleration(acceleration);
    _stepper2.setMaxSpeed(maxSpeed);
    _stepper2.setAcceleration(acceleration);
  }

  static void Release()
  {
    _stepper1.disableOutputs();
    _stepper2.disableOutputs();
  }

  static void MoveUp(long steps)
  {
    _stepper1.moveTo(-steps);
    _stepper2.moveTo(steps);
  }

  static void MoveDown(long steps)
  {
    _stepper1.moveTo(steps);
    _stepper2.moveTo(-steps);
  }

  bool IsLimitSwitchPressed()
  {
    return digitalRead(DOOR_LIMIT_SWITCH_PIN) == LOW;
  }

  void Begin()
  {
    pinMode(DOOR_LIMIT_SWITCH_PIN, INPUT_PULLUP);
    Release();
  }

  void SetMovementHandler(MovementHandler handler)
  {
    _movementHandler = handler;
  }

  bool Close()
  {
    if (_state == VentState::Closed)
    {
      return true;
    }

    AnnounceMovement(VentState::Closing);
    Engage(DOOR_CLOSE_MAX_SPEED, DOOR_CLOSE_ACCELERATION);
    MoveDown(DOOR_MAX_CLOSE_STEPS);

    while (_stepper1.distanceToGo() != 0 || _stepper2.distanceToGo() != 0)
    {
      _stepper1.run();
      _stepper2.run();

      if (!IsLimitSwitchPressed())
      {
        continue;
      }

      Release();
      _stepper1.setCurrentPosition(0);
      _stepper2.setCurrentPosition(0);
      _state = VentState::Closed;
      _isPositionAbnormal = false;

      DEBUG_PRINT("Door closed and calibrated");
      return true;
    }

    Release();
    _stepper1.setCurrentPosition(0);
    _stepper2.setCurrentPosition(0);
    _state = VentState::Unknown;
    _isPositionAbnormal = true;

    DEBUG_PRINT("Failsafe reached, the door never touched the limit switch");
    return false;
  }

  bool Open()
  {
    if (_state == VentState::Open)
    {
      return true;
    }

    if (_state == VentState::Unknown && !Close())
    {
      return false;
    }

    AnnounceMovement(VentState::Opening);
    Engage(DOOR_OPEN_MAX_SPEED, DOOR_OPEN_ACCELERATION);
    MoveUp(DOOR_OPEN_STEPS);

    while (_stepper1.distanceToGo() != 0 || _stepper2.distanceToGo() != 0)
    {
      _stepper1.run();
      _stepper2.run();
    }

    Release();
    _isPositionAbnormal = IsLimitSwitchPressed();

    if (_isPositionAbnormal)
    {
      _state = VentState::Unknown;

      DEBUG_PRINT("The door still touches the limit switch after opening");
      return false;
    }

    _state = VentState::Open;

    DEBUG_PRINT("Door opened");
    return true;
  }

  VentState State()
  {
    return _state;
  }

  bool IsPositionAbnormal()
  {
    return _isPositionAbnormal;
  }
}
