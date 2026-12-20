using BridgeStone.Simulation.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BridgeStone.Simulation.Runtime
{
    /// <summary>
    /// Full digital multimeter LCD controller matching the physical 4-digit 7-segment
    /// and annunciator layout, toggling every icon between active ink and faint LCD ghost.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MultimeterDisplayView : MonoBehaviour
    {
        [Header("7-Segment Digits (Left to Right)")]
        [SerializeField] private SevenSegmentDigitView[] digits = new SevenSegmentDigitView[4];

        [Header("Left Column Annunciators")]
        [SerializeField] private Graphic holdIcon;
        [SerializeField] private Graphic dcIcon;
        [SerializeField] private Graphic minusIcon;
        [SerializeField] private Graphic acIcon;
        [SerializeField] private Graphic batteryIcon;

        [Header("Right Column Annunciators")]
        [SerializeField] private Graphic celsiusIcon;
        [SerializeField] private Graphic powerIcon;
        [SerializeField] private Graphic fahrenheitIcon;
        [SerializeField] private Graphic hfeIcon;
        [SerializeField] private Graphic ncvIcon;
        [SerializeField] private Graphic diodeIcon;
        [SerializeField] private Graphic continuityIcon;
        [SerializeField] private Graphic kiloIcon;
        [SerializeField] private Graphic megaIcon;
        [SerializeField] private Graphic ohmIcon;
        [SerializeField] private Graphic milliIcon;
        [SerializeField] private Graphic voltIcon;
        [SerializeField] private Graphic ampIcon;

        [Header("LCD Ink Colors")]
        [SerializeField] private Color activeInkColor = new Color(0.11f, 0.13f, 0.12f, 1f);
        [SerializeField] private Color ghostInkColor = new Color(0.11f, 0.13f, 0.12f, 0.07f);

        private readonly char[] _digitChars = new char[4];
        private readonly bool[] _digitDots = new bool[4];

        /// <summary>
        /// Applies a full <see cref="MultimeterLcdState"/> to all 7-segment digits and annunciators.
        /// </summary>
        public void SetLcdState(MultimeterLcdState state)
        {
            ParseDigits(state.IsPowered ? state.DigitsText : "    ");

            for (int i = 0; i < digits.Length && i < 4; i++)
            {
                if (digits[i] != null)
                {
                    digits[i].SetCharacter(_digitChars[i], _digitDots[i], activeInkColor, ghostInkColor);
                }
            }

            SetIcon(holdIcon, state.IsPowered && state.Hold);
            SetIcon(dcIcon, state.IsPowered && state.Dc);
            SetIcon(minusIcon, state.IsPowered && state.Negative);
            SetIcon(acIcon, state.IsPowered && state.Ac);
            SetIcon(batteryIcon, state.IsPowered && state.LowBattery);

            SetIcon(celsiusIcon, state.IsPowered && state.Celsius);
            SetIcon(powerIcon, state.IsPowered && state.PowerIcon);
            SetIcon(fahrenheitIcon, state.IsPowered && state.Fahrenheit);
            SetIcon(hfeIcon, state.IsPowered && state.Hfe);
            SetIcon(ncvIcon, state.IsPowered && state.Ncv);
            SetIcon(diodeIcon, state.IsPowered && state.Diode);
            SetIcon(continuityIcon, state.IsPowered && state.Continuity);
            SetIcon(kiloIcon, state.IsPowered && state.Kilo);
            SetIcon(megaIcon, state.IsPowered && state.Mega);
            SetIcon(ohmIcon, state.IsPowered && state.Ohm);
            SetIcon(milliIcon, state.IsPowered && state.Milli);
            SetIcon(voltIcon, state.IsPowered && state.Volt);
            SetIcon(ampIcon, state.IsPowered && state.Amp);
        }

        private void SetIcon(Graphic graphic, bool isOn)
        {
            if (graphic != null)
            {
                graphic.color = isOn ? activeInkColor : ghostInkColor;
            }
        }

        private void ParseDigits(string text)
        {
            for (int i = 0; i < 4; i++)
            {
                _digitChars[i] = ' ';
                _digitDots[i] = false;
            }

            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            int slot = 0;
            for (int i = 0; i < text.Length && slot < 4; i++)
            {
                char c = text[i];
                if (c == '.')
                {
                    if (slot > 0)
                    {
                        _digitDots[slot - 1] = true;
                    }
                    continue;
                }

                _digitChars[slot] = c;
                slot++;
            }
        }
    }
}
