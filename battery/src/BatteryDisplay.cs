namespace FifineTools.Battery
{
    internal enum BatteryDevice
    {
        Mouse,
        Keyboard,
        Gamepad
    }

    internal enum BatteryLevel
    {
        Empty,
        Critical,
        Low,
        Medium,
        Full,
        OneBar,
        TwoBars,
        ThreeBars,
        FourBars
    }

    internal struct BatteryReading
    {
        internal readonly int? Percent;
        internal readonly BatteryLevel? Level;
        internal readonly bool Charging;

        internal BatteryReading(int percent, bool charging)
        {
            Percent = percent;
            Level = null;
            Charging = charging;
        }

        internal BatteryReading(BatteryLevel level, bool charging)
        {
            Percent = null;
            Level = level;
            Charging = charging;
        }
    }

    internal struct BatteryDisplay
    {
        internal readonly int? Percent;
        internal readonly BatteryLevel? Level;
        internal readonly bool LastKnown;
        internal readonly bool Charging;

        internal BatteryDisplay(BatteryReading? reading, BatteryReading? lastKnown)
        {
            BatteryReading? displayed = reading ?? lastKnown;
            Percent = displayed.HasValue ? displayed.Value.Percent : null;
            Level = displayed.HasValue ? displayed.Value.Level : null;
            LastKnown = !reading.HasValue && lastKnown.HasValue;
            Charging = reading.HasValue && reading.Value.Charging;
        }
    }
}
