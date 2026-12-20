using System.Collections.Generic;

namespace BridgeStone.Simulation.Core
{
    /// <summary>
    /// Strategy for resolving resistance readings from a pair of connected motor wires.
    /// </summary>
    public interface IResistanceLookupStrategy
    {
        /// <summary>
        /// Attempts to resolve a valid resistance reading for the specified <paramref name="pair"/>.
        /// </summary>
        bool TryGetReading(WirePair pair, out ResistanceReading reading);
    }

    /// <summary>
    /// Default motor winding resistance lookup matching the assessment specification:
    /// Red=WireA + Black=WireB -> 300 Ohm; Red=WireA + Black=WireC -> 400 Ohm.
    /// </summary>
    public sealed class DefaultMotorResistanceLookup : IResistanceLookupStrategy
    {
        private readonly Dictionary<WirePair, ResistanceReading> _readings;

        /// <summary>
        /// Initializes the default lookup table with zero runtime allocation per query.
        /// </summary>
        public DefaultMotorResistanceLookup()
        {
            _readings = new Dictionary<WirePair, ResistanceReading>(2)
            {
                {
                    new WirePair(WireId.WireA, WireId.WireB),
                    new ResistanceReading(true, 300f, "300 \u03A9", "Wire A + Wire B - 300 \u03A9")
                },
                {
                    new WirePair(WireId.WireA, WireId.WireC),
                    new ResistanceReading(true, 400f, "400 \u03A9", "Wire A + Wire C - 400 \u03A9")
                }
            };
        }

        /// <inheritdoc />
        public bool TryGetReading(WirePair pair, out ResistanceReading reading)
        {
            if (pair.RedWire == WireId.None || pair.BlackWire == WireId.None || pair.RedWire == pair.BlackWire)
            {
                reading = ResistanceReading.Idle;
                return false;
            }

            if (_readings.TryGetValue(pair, out reading))
            {
                return true;
            }

            reading = ResistanceReading.Idle;
            return false;
        }
    }
}
