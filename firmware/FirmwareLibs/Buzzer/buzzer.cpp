#include "buzzer.h"
#include "config.h"

namespace buzzer
{
  static volatile bool _active = false;

  void begin()
  {
    pinMode(BUZZER_PIN, OUTPUT);
    digitalWrite(BUZZER_PIN, LOW);
  }

  void setActive(bool active)
  {
    _active = active;
    digitalWrite(BUZZER_PIN, active ? HIGH : LOW);
  }

  bool isActive()
  {
    return _active;
  }
}
