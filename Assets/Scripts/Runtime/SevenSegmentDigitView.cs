using UnityEngine;
using UnityEngine.UI;

namespace BridgeStone.Simulation.Runtime
{
    /// <summary>
    /// Renders a single 7-segment LCD digit (segments A-G plus decimal point)
    /// using active/ghost LCD ink colors with zero runtime allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SevenSegmentDigitView : MonoBehaviour
    {
        // Bitmask order: bit 0=A (top), 1=B (top-right), 2=C (bottom-right),
        // 3=D (bottom), 4=E (bottom-left), 5=F (top-left), 6=G (middle).
        private const byte SegA = 1 << 0;
        private const byte SegB = 1 << 1;
        private const byte SegC = 1 << 2;
        private const byte SegD = 1 << 3;
        private const byte SegE = 1 << 4;
        private const byte SegF = 1 << 5;
        private const byte SegG = 1 << 6;

        [SerializeField] private Image[] segments = new Image[7];
        [SerializeField] private Image decimalDot;

        /// <summary>
        /// Displays <paramref name="character"/> and optional <paramref name="showDot"/> using the provided ink colors.
        /// </summary>
        public void SetCharacter(char character, bool showDot, Color activeColor, Color ghostColor)
        {
            byte mask = GetSegmentMask(character);
            for (int i = 0; i < segments.Length && i < 7; i++)
            {
                if (segments[i] != null)
                {
                    segments[i].color = (mask & (1 << i)) != 0 ? activeColor : ghostColor;
                }
            }

            if (decimalDot != null)
            {
                decimalDot.color = showDot ? activeColor : ghostColor;
            }
        }

        private static byte GetSegmentMask(char c)
        {
            switch (c)
            {
                case '0': return SegA | SegB | SegC | SegD | SegE | SegF;
                case '1': return SegB | SegC;
                case '2': return SegA | SegB | SegD | SegE | SegG;
                case '3': return SegA | SegB | SegC | SegD | SegG;
                case '4': return SegB | SegC | SegF | SegG;
                case '5': return SegA | SegC | SegD | SegF | SegG;
                case '6': return SegA | SegC | SegD | SegE | SegF | SegG;
                case '7': return SegA | SegB | SegC;
                case '8': return SegA | SegB | SegC | SegD | SegE | SegF | SegG;
                case '9': return SegA | SegB | SegC | SegD | SegF | SegG;
                case '-': return SegG;
                case 'L': return SegD | SegE | SegF;
                case 'O': return SegA | SegB | SegC | SegD | SegE | SegF;
                case 'H': return SegB | SegC | SegE | SegF | SegG;
                case 'E': return SegA | SegD | SegE | SegF | SegG;
                default: return 0;
            }
        }
    }
}
