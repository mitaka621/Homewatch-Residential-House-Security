#include "rope_sensor.h"
#include "config.h"
#include "driver/gpio.h"
#include "driver/rtc_io.h"

namespace
{
  bool _sensePinCharged = false;

  void StopDriving()
  {
    digitalWrite(ROPE_EXCITE_PIN, LOW);
    digitalWrite(ROPE_RETURN_PIN, LOW);
    _sensePinCharged = false;
  }

  void HoldDrivePins()
  {
    gpio_hold_en((gpio_num_t)ROPE_EXCITE_PIN);
    gpio_hold_en((gpio_num_t)ROPE_RETURN_PIN);
  }

  uint32_t AverageMillivolts(adc_attenuation_t attenuation)
  {
    analogSetPinAttenuation(ROPE_SENSE_PIN, attenuation);

    uint32_t sum = 0;
    for (int i = 0; i < ROPE_SAMPLE_COUNT; i++)
    {
      sum += analogReadMilliVolts(ROPE_SENSE_PIN);
      delayMicroseconds(200);
    }

    return sum / ROPE_SAMPLE_COUNT;
  }

  uint32_t ReadSenseMillivolts()
  {
    const uint32_t millivolts = AverageMillivolts(ADC_11db);

    if (millivolts >= ROPE_LOW_RANGE_LIMIT_MILLIVOLTS)
      return millivolts;

    return AverageMillivolts(ADC_0db);
  }

  float MillivoltsToOhms(uint32_t millivolts)
  {
    if (millivolts >= ROPE_OPEN_CIRCUIT_MILLIVOLTS)
      return INFINITY;

    return max(0.0f, ROPE_PULL_UP_OHMS * millivolts / (ROPE_EXCITE_MILLIVOLTS - millivolts) - 2.0f * ROPE_SERIES_OHMS);
  }
}

namespace rope_sensor
{
  void Begin(bool armed)
  {
    // The drive pins come out of deep sleep still held. Setting the same levels
    // before releasing the hold keeps the filter capacitor charged.
    digitalWrite(ROPE_EXCITE_PIN, armed ? HIGH : LOW);
    digitalWrite(ROPE_RETURN_PIN, LOW);
    pinMode(ROPE_EXCITE_PIN, OUTPUT);
    pinMode(ROPE_RETURN_PIN, OUTPUT);
    gpio_hold_dis((gpio_num_t)ROPE_EXCITE_PIN);
    gpio_hold_dis((gpio_num_t)ROPE_RETURN_PIN);

    rtc_gpio_hold_dis((gpio_num_t)ROPE_SENSE_PIN);
    rtc_gpio_deinit((gpio_num_t)ROPE_SENSE_PIN);
    pinMode(ROPE_SENSE_PIN, INPUT);
    _sensePinCharged = armed;

    analogReadResolution(12);
  }

  RopeReading Measure()
  {
    const uint32_t forwardStart = millis();

    digitalWrite(ROPE_RETURN_PIN, LOW);
    digitalWrite(ROPE_EXCITE_PIN, HIGH);
    delay(ROPE_SETTLE_MS);

    pinMode(ROPE_SENSE_PIN, INPUT);

    RopeReading reading;
    reading.wet = digitalRead(ROPE_SENSE_PIN) == LOW;
    reading.senseMillivolts = ReadSenseMillivolts();
    reading.ropeOhms = MillivoltsToOhms(reading.senseMillivolts);

    const uint32_t forwardMs = millis() - forwardStart;

    // Reversing for as long as the forward measurement lasted leaves no net direct current through the water.
    digitalWrite(ROPE_EXCITE_PIN, LOW);
    digitalWrite(ROPE_RETURN_PIN, HIGH);
    delay(forwardMs);

    StopDriving();

    return reading;
  }

  uint16_t ToKiloohms(const RopeReading &reading)
  {
    if (isinf(reading.ropeOhms))
      return 0xFFFF;

    return (uint16_t)min(lroundf(reading.ropeOhms / 1000.0f), 0xFFFEL);
  }

  bool ArmForSleep()
  {
    digitalWrite(ROPE_RETURN_PIN, LOW);
    digitalWrite(ROPE_EXCITE_PIN, HIGH);
    pinMode(ROPE_SENSE_PIN, INPUT);

    // The wake is level triggered, so sleeping while the filter capacitor is only
    // just past the high threshold lets the smallest dip wake the chip again.
    if (!_sensePinCharged)
    {
      delay(ROPE_SETTLE_MS);
      _sensePinCharged = true;
    }

    const bool dry = digitalRead(ROPE_SENSE_PIN) == HIGH;

    rtc_gpio_pullup_dis((gpio_num_t)ROPE_SENSE_PIN);
    rtc_gpio_pulldown_dis((gpio_num_t)ROPE_SENSE_PIN);

    HoldDrivePins();

    return dry;
  }

  void DisarmForSleep()
  {
    StopDriving();
    HoldDrivePins();
  }
}
