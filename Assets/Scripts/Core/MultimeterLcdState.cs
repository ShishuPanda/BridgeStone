using System;

namespace BridgeStone.Simulation.Core
{
    /// <summary>
    /// Operating modes supported by the digital multimeter.
    /// </summary>
    public enum MultimeterMode
    {
        Off = 0,
        Resistance = 1,
        Continuity = 2,
        DcVoltage = 3,
        AcVoltage = 4,
        DcCurrent = 5,
        AcCurrent = 6,
        Diode = 7,
        Temperature = 8,
        Ncv = 9,
        Hfe = 10
    }

    /// <summary>
    /// Immutable snapshot of every segment and annunciator icon on the multimeter LCD.
    /// </summary>
    public readonly struct MultimeterLcdState : IEquatable<MultimeterLcdState>
    {
        public static readonly MultimeterLcdState Blank = new MultimeterLcdState(
            false, "    ", false, false, false, false, false,
            false, false, false, false, false, false, false,
            false, false, false, false, false, false);

        public bool IsPowered { get; }
        public string DigitsText { get; }
        public bool Hold { get; }
        public bool Dc { get; }
        public bool Ac { get; }
        public bool Negative { get; }
        public bool LowBattery { get; }
        public bool Celsius { get; }
        public bool Fahrenheit { get; }
        public bool Hfe { get; }
        public bool Ncv { get; }
        public bool Diode { get; }
        public bool Continuity { get; }
        public bool Kilo { get; }
        public bool Mega { get; }
        public bool Ohm { get; }
        public bool Milli { get; }
        public bool Volt { get; }
        public bool Amp { get; }
        public bool PowerIcon { get; }

        public MultimeterLcdState(
            bool isPowered,
            string digitsText,
            bool hold,
            bool dc,
            bool ac,
            bool negative,
            bool lowBattery,
            bool celsius,
            bool fahrenheit,
            bool hfe,
            bool ncv,
            bool diode,
            bool continuity,
            bool kilo,
            bool mega,
            bool ohm,
            bool milli,
            bool volt,
            bool amp,
            bool powerIcon)
        {
            IsPowered = isPowered;
            DigitsText = digitsText ?? "    ";
            Hold = hold;
            Dc = dc;
            Ac = ac;
            Negative = negative;
            LowBattery = lowBattery;
            Celsius = celsius;
            Fahrenheit = fahrenheit;
            Hfe = hfe;
            Ncv = ncv;
            Diode = diode;
            Continuity = continuity;
            Kilo = kilo;
            Mega = mega;
            Ohm = ohm;
            Milli = milli;
            Volt = volt;
            Amp = amp;
            PowerIcon = powerIcon;
        }

        /// <summary>
        /// Builds the LCD state for a given multimeter <paramref name="mode"/>, <paramref name="reading"/>, and <paramref name="hold"/> flag.
        /// </summary>
        public static MultimeterLcdState FromModeAndReading(MultimeterMode mode, ResistanceReading reading, bool hold)
        {
            if (mode == MultimeterMode.Off)
            {
                return Blank;
            }

            string digits = "0000";
            bool kilo = false;
            bool mega = false;
            bool ohm = false;
            bool continuity = false;
            bool dc = false;
            bool ac = false;
            bool volt = false;
            bool amp = false;
            bool diode = false;
            bool celsius = false;
            bool ncv = false;
            bool hfe = false;

            switch (mode)
            {
                case MultimeterMode.Resistance:
                    ohm = true;
                    if (reading.IsValid)
                    {
                        if (reading.Ohms >= 1_000_000f)
                        {
                            mega = true;
                            digits = FormatFourCharNumber(reading.Ohms / 1_000_000f);
                        }
                        else if (reading.Ohms >= 1_000f)
                        {
                            kilo = true;
                            digits = FormatFourCharNumber(reading.Ohms / 1_000f);
                        }
                        else
                        {
                            digits = FormatFourCharNumber(reading.Ohms);
                        }
                    }
                    break;

                case MultimeterMode.Continuity:
                    ohm = true;
                    continuity = true;
                    digits = reading.IsValid ? FormatFourCharNumber(reading.Ohms) : " 0.L";
                    break;

                case MultimeterMode.DcVoltage:
                    dc = true;
                    volt = true;
                    digits = "00.00";
                    break;

                case MultimeterMode.AcVoltage:
                    ac = true;
                    volt = true;
                    digits = "00.00";
                    break;

                case MultimeterMode.DcCurrent:
                    dc = true;
                    amp = true;
                    digits = "0.000";
                    break;

                case MultimeterMode.AcCurrent:
                    ac = true;
                    amp = true;
                    digits = "0.000";
                    break;

                case MultimeterMode.Diode:
                    diode = true;
                    volt = true;
                    digits = " 0.L";
                    break;

                case MultimeterMode.Temperature:
                    celsius = true;
                    digits = "  25";
                    break;

                case MultimeterMode.Ncv:
                    ncv = true;
                    digits = "----";
                    break;

                case MultimeterMode.Hfe:
                    hfe = true;
                    digits = " 000";
                    break;
            }

            return new MultimeterLcdState(
                isPowered: true,
                digitsText: digits,
                hold: hold,
                dc: dc,
                ac: ac,
                negative: false,
                lowBattery: false,
                celsius: celsius,
                fahrenheit: false,
                hfe: hfe,
                ncv: ncv,
                diode: diode,
                continuity: continuity,
                kilo: kilo,
                mega: mega,
                ohm: ohm,
                milli: false,
                volt: volt,
                amp: amp,
                powerIcon: true);
        }

        private static string FormatFourCharNumber(float value)
        {
            int rounded = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            if (rounded < 0) rounded = 0;
            if (rounded > 9999) rounded = 9999;

            if (rounded >= 1000) return rounded.ToString();
            if (rounded >= 100) return " " + rounded.ToString();
            if (rounded >= 10) return "  " + rounded.ToString();
            return "   " + rounded.ToString();
        }

        public bool Equals(MultimeterLcdState other) =>
            IsPowered == other.IsPowered &&
            string.Equals(DigitsText, other.DigitsText, StringComparison.Ordinal) &&
            Hold == other.Hold &&
            Dc == other.Dc &&
            Ac == other.Ac &&
            Negative == other.Negative &&
            LowBattery == other.LowBattery &&
            Celsius == other.Celsius &&
            Fahrenheit == other.Fahrenheit &&
            Hfe == other.Hfe &&
            Ncv == other.Ncv &&
            Diode == other.Diode &&
            Continuity == other.Continuity &&
            Kilo == other.Kilo &&
            Mega == other.Mega &&
            Ohm == other.Ohm &&
            Milli == other.Milli &&
            Volt == other.Volt &&
            Amp == other.Amp &&
            PowerIcon == other.PowerIcon;

        public override bool Equals(object obj) => obj is MultimeterLcdState other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = IsPowered.GetHashCode();
                hash = (hash * 397) ^ (DigitsText != null ? StringComparer.Ordinal.GetHashCode(DigitsText) : 0);
                hash = (hash * 397) ^ Hold.GetHashCode();
                hash = (hash * 397) ^ Ohm.GetHashCode();
                hash = (hash * 397) ^ Volt.GetHashCode();
                hash = (hash * 397) ^ Amp.GetHashCode();
                return hash;
            }
        }
    }
}
