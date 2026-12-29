#include "fan_jam_detector.h"
#include "config.h"
#include "fan_relay.h"
#include "fan_tachometer.h"

namespace fan_jam_detector
{
  static bool _isJammed = false;

  void Tick()
  {
    if (!fan_relay::IsActive())
    {
      return;
    }

    // Read before the clock: a pulse arriving in between would otherwise look like it came from the future.
    const unsigned long lastPulseAt = fan_tachometer::LastPulseAt();
    const unsigned long now = millis();
    const unsigned long activeDuration = now - fan_relay::ActiveSince();
    const unsigned long pulseAge = now - lastPulseAt;

    if (min(activeDuration, pulseAge) >= FAN_JAM_DETECTION_MS)
    {
      _isJammed = true;
      return;
    }

    if (pulseAge < activeDuration)
    {
      _isJammed = false;
    }
  }

  bool IsJammed()
  {
    return _isJammed;
  }
}
