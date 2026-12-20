using System;

namespace BridgeStone.Simulation.Core
{
    /// <summary>
    /// Identifies one of the two independent multimeter probes.
    /// </summary>
    public enum ProbeId
    {
        Red = 0,
        Black = 1
    }

    /// <summary>
    /// Identifies a motor terminal wire contact point.
    /// </summary>
    public enum WireId
    {
        None = 0,
        WireA = 1,
        WireB = 2,
        WireC = 3
    }

    /// <summary>
    /// Represents the learner's assessment selection.
    /// </summary>
    public enum AssessmentChoice
    {
        None = 0,
        Pass = 1,
        Fail = 2
    }

    /// <summary>
    /// Represents the sequential state of the motor resistance assessment.
    /// </summary>
    public enum SimulationState
    {
        AwaitingFirstMeasurement = 0,
        AwaitingSecondMeasurement = 1,
        ReadyForAssessment = 2,
        Submitted = 3
    }

    /// <summary>
    /// Immutable key representing a specific Red-to-Black probe wire combination.
    /// </summary>
    public readonly struct WirePair : IEquatable<WirePair>
    {
        /// <summary>Wire contacted by the red probe.</summary>
        public WireId RedWire { get; }

        /// <summary>Wire contacted by the black probe.</summary>
        public WireId BlackWire { get; }

        /// <summary>
        /// Creates a new <see cref="WirePair"/>.
        /// </summary>
        public WirePair(WireId redWire, WireId blackWire)
        {
            RedWire = redWire;
            BlackWire = blackWire;
        }

        /// <inheritdoc />
        public bool Equals(WirePair other) =>
            RedWire == other.RedWire && BlackWire == other.BlackWire;

        /// <inheritdoc />
        public override bool Equals(object obj) =>
            obj is WirePair other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() =>
            ((int)RedWire * 397) ^ (int)BlackWire;

        public static bool operator ==(WirePair left, WirePair right) => left.Equals(right);
        public static bool operator !=(WirePair left, WirePair right) => !left.Equals(right);
    }

    /// <summary>
    /// Immutable resistance measurement result for a probe connection.
    /// </summary>
    public readonly struct ResistanceReading : IEquatable<ResistanceReading>
    {
        /// <summary>Default idle reading when no valid wire pair is connected.</summary>
        public static readonly ResistanceReading Idle = new ResistanceReading(false, 0f, "0000", string.Empty);

        /// <summary>Whether the probe pair represents a valid motor winding measurement.</summary>
        public bool IsValid { get; }

        /// <summary>Measured resistance in Ohms.</summary>
        public float Ohms { get; }

        /// <summary>Formatted text shown on the multimeter LCD.</summary>
        public string DisplayText { get; }

        /// <summary>Formatted line recorded on the learner's notepad.</summary>
        public string NotepadEntry { get; }

        /// <summary>
        /// Creates a validated <see cref="ResistanceReading"/>.
        /// </summary>
        public ResistanceReading(bool isValid, float ohms, string displayText, string notepadEntry)
        {
            if (float.IsNaN(ohms) || float.IsInfinity(ohms) || ohms < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(ohms), "Resistance must be finite and non-negative.");
            }

            IsValid = isValid;
            Ohms = ohms;
            DisplayText = displayText ?? string.Empty;
            NotepadEntry = notepadEntry ?? string.Empty;
        }

        /// <inheritdoc />
        public bool Equals(ResistanceReading other) =>
            IsValid == other.IsValid &&
            Ohms.Equals(other.Ohms) &&
            string.Equals(DisplayText, other.DisplayText, StringComparison.Ordinal) &&
            string.Equals(NotepadEntry, other.NotepadEntry, StringComparison.Ordinal);

        /// <inheritdoc />
        public override bool Equals(object obj) =>
            obj is ResistanceReading other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                int hash = IsValid.GetHashCode();
                hash = (hash * 397) ^ Ohms.GetHashCode();
                hash = (hash * 397) ^ (DisplayText != null ? StringComparer.Ordinal.GetHashCode(DisplayText) : 0);
                hash = (hash * 397) ^ (NotepadEntry != null ? StringComparer.Ordinal.GetHashCode(NotepadEntry) : 0);
                return hash;
            }
        }

        public static bool operator ==(ResistanceReading left, ResistanceReading right) => left.Equals(right);
        public static bool operator !=(ResistanceReading left, ResistanceReading right) => !left.Equals(right);
    }

    /// <summary>
    /// Immutable result produced when the learner submits their assessment.
    /// </summary>
    public readonly struct AssessmentOutcome : IEquatable<AssessmentOutcome>
    {
        /// <summary>Empty outcome before submission.</summary>
        public static readonly AssessmentOutcome Empty = new AssessmentOutcome(false, AssessmentChoice.None, false, string.Empty);

        /// <summary>True once the learner has submitted.</summary>
        public bool IsSubmitted { get; }

        /// <summary>Choice submitted by the learner.</summary>
        public AssessmentChoice Choice { get; }

        /// <summary>True if the submitted choice matches the expected answer.</summary>
        public bool IsCorrect { get; }

        /// <summary>User-facing feedback string.</summary>
        public string FeedbackMessage { get; }

        /// <summary>
        /// Creates a new <see cref="AssessmentOutcome"/>.
        /// </summary>
        public AssessmentOutcome(bool isSubmitted, AssessmentChoice choice, bool isCorrect, string feedbackMessage)
        {
            IsSubmitted = isSubmitted;
            Choice = choice;
            IsCorrect = isCorrect;
            FeedbackMessage = feedbackMessage ?? string.Empty;
        }

        /// <inheritdoc />
        public bool Equals(AssessmentOutcome other) =>
            IsSubmitted == other.IsSubmitted &&
            Choice == other.Choice &&
            IsCorrect == other.IsCorrect &&
            string.Equals(FeedbackMessage, other.FeedbackMessage, StringComparison.Ordinal);

        /// <inheritdoc />
        public override bool Equals(object obj) =>
            obj is AssessmentOutcome other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                int hash = IsSubmitted.GetHashCode();
                hash = (hash * 397) ^ (int)Choice;
                hash = (hash * 397) ^ IsCorrect.GetHashCode();
                hash = (hash * 397) ^ (FeedbackMessage != null ? StringComparer.Ordinal.GetHashCode(FeedbackMessage) : 0);
                return hash;
            }
        }
    }
}
