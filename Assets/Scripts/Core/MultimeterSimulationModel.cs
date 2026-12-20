using System;
using System.Collections.Generic;

namespace BridgeStone.Simulation.Core
{
    /// <summary>
    /// Pure C# state machine governing probe connections, sequential resistance measurements,
    /// notepad logging, and assessment submission.
    /// </summary>
    public sealed class MultimeterSimulationModel
    {
        private readonly IResistanceLookupStrategy _lookup;
        private readonly List<string> _notepadEntries = new List<string>(2);
        private readonly AssessmentChoice _expectedChoice;

        private bool _firstStepCompleted;
        private bool _secondStepCompleted;

        /// <summary>Current wire contacted by the red probe.</summary>
        public WireId RedWire { get; private set; }

        /// <summary>Current wire contacted by the black probe.</summary>
        public WireId BlackWire { get; private set; }

        /// <summary>Current reading shown on the multimeter LCD.</summary>
        public ResistanceReading CurrentReading { get; private set; } = ResistanceReading.Idle;

        /// <summary>Current operating mode of the multimeter dial.</summary>
        public MultimeterMode ActiveMode { get; private set; } = MultimeterMode.Resistance;

        /// <summary>Whether the HOLD button has frozen the current LCD readout.</summary>
        public bool IsHoldEnabled { get; private set; }

        /// <summary>Full segment and annunciator state for the multimeter LCD.</summary>
        public MultimeterLcdState CurrentLcdState { get; private set; } =
            MultimeterLcdState.FromModeAndReading(MultimeterMode.Resistance, ResistanceReading.Idle, false);

        /// <summary>Current sequential state of the simulation.</summary>
        public SimulationState CurrentState { get; private set; } = SimulationState.AwaitingFirstMeasurement;

        /// <summary>Currently selected assessment choice (Pass or Fail).</summary>
        public AssessmentChoice SelectedChoice { get; private set; } = AssessmentChoice.None;

        /// <summary>Final outcome once submitted.</summary>
        public AssessmentOutcome Outcome { get; private set; } = AssessmentOutcome.Empty;

        /// <summary>Ordered notepad entries recorded so far.</summary>
        public IReadOnlyList<string> NotepadEntries => _notepadEntries;

        /// <summary>Fired whenever the multimeter reading updates (valid or idle).</summary>
        public event Action<ResistanceReading> ReadingChanged;

        /// <summary>Fired whenever the full multimeter LCD state updates.</summary>
        public event Action<MultimeterLcdState> LcdStateChanged;

        /// <summary>Fired when a valid measurement triggers an audio beep.</summary>
        public event Action<ResistanceReading> ValidMeasurementTriggered;

        /// <summary>Fired when the notepad entry list changes.</summary>
        public event Action<IReadOnlyList<string>> NotepadUpdated;

        /// <summary>Fired when the simulation state transitions.</summary>
        public event Action<SimulationState> StateChanged;

        /// <summary>Fired when the learner selects PASS or FAIL.</summary>
        public event Action<AssessmentChoice> AssessmentChoiceChanged;

        /// <summary>Fired when the learner submits their assessment.</summary>
        public event Action<AssessmentOutcome> AssessmentSubmitted;

        /// <summary>Fired when the simulation is reset.</summary>
        public event Action SimulationReset;

        /// <summary>
        /// Creates a new <see cref="MultimeterSimulationModel"/>.
        /// </summary>
        /// <param name="lookup">Strategy resolving wire pairs to resistance readings.</param>
        /// <param name="expectedChoice">Expected correct assessment answer (defaults to <see cref="AssessmentChoice.Pass"/>).</param>
        public MultimeterSimulationModel(
            IResistanceLookupStrategy lookup,
            AssessmentChoice expectedChoice = AssessmentChoice.Pass,
            MultimeterMode initialMode = MultimeterMode.Resistance)
        {
            _lookup = lookup ?? throw new ArgumentNullException(nameof(lookup));
            if (expectedChoice != AssessmentChoice.Pass && expectedChoice != AssessmentChoice.Fail)
            {
                throw new ArgumentOutOfRangeException(nameof(expectedChoice), "Expected choice must be Pass or Fail.");
            }

            _expectedChoice = expectedChoice;
            ActiveMode = initialMode;
            CurrentLcdState = MultimeterLcdState.FromModeAndReading(ActiveMode, CurrentReading, false);
        }

        /// <summary>
        /// Updates the wire contacted by <paramref name="probe"/> and evaluates the circuit.
        /// </summary>
        public void SetProbeConnection(ProbeId probe, WireId wire)
        {
            if (!Enum.IsDefined(typeof(ProbeId), probe))
            {
                throw new ArgumentOutOfRangeException(nameof(probe));
            }

            if (!Enum.IsDefined(typeof(WireId), wire))
            {
                throw new ArgumentOutOfRangeException(nameof(wire));
            }

            if (probe == ProbeId.Red)
            {
                if (RedWire == wire)
                {
                    return;
                }

                RedWire = wire;
            }
            else
            {
                if (BlackWire == wire)
                {
                    return;
                }

                BlackWire = wire;
            }

            EvaluateConnection();
        }

        /// <summary>
        /// Registers the learner's PASS or FAIL selection prior to submission.
        /// </summary>
        public bool SelectAssessment(AssessmentChoice choice)
        {
            if (CurrentState != SimulationState.ReadyForAssessment)
            {
                return false;
            }

            if (choice != AssessmentChoice.Pass && choice != AssessmentChoice.Fail)
            {
                return false;
            }

            if (SelectedChoice == choice)
            {
                return true;
            }

            SelectedChoice = choice;
            AssessmentChoiceChanged?.Invoke(SelectedChoice);
            return true;
        }

        /// <summary>
        /// Submits the currently selected assessment choice and produces feedback.
        /// </summary>
        public bool SubmitAssessment()
        {
            if (CurrentState != SimulationState.ReadyForAssessment || SelectedChoice == AssessmentChoice.None)
            {
                return false;
            }

            bool isCorrect = SelectedChoice == _expectedChoice;
            string feedback = isCorrect ? "Good Job!" : "Not Correct!";

            Outcome = new AssessmentOutcome(true, SelectedChoice, isCorrect, feedback);
            CurrentState = SimulationState.Submitted;

            StateChanged?.Invoke(CurrentState);
            AssessmentSubmitted?.Invoke(Outcome);
            return true;
        }

        /// <summary>
        /// Changes the multimeter's active dial <paramref name="mode"/> and refreshes the LCD.
        /// </summary>
        public void SetMode(MultimeterMode mode)
        {
            if (!Enum.IsDefined(typeof(MultimeterMode), mode) || ActiveMode == mode)
            {
                return;
            }

            ActiveMode = mode;
            if (mode == MultimeterMode.Off)
            {
                IsHoldEnabled = false;
            }

            UpdateLcdState();
        }

        /// <summary>
        /// Toggles the multimeter HOLD state when powered on.
        /// </summary>
        public void ToggleHold()
        {
            if (ActiveMode == MultimeterMode.Off)
            {
                return;
            }

            IsHoldEnabled = !IsHoldEnabled;
            UpdateLcdState();
        }

        /// <summary>
        /// Resets all probe connections, readings, notepad entries, and assessment state.
        /// </summary>
        public void Reset()
        {
            RedWire = WireId.None;
            BlackWire = WireId.None;
            CurrentReading = ResistanceReading.Idle;
            IsHoldEnabled = false;
            CurrentLcdState = MultimeterLcdState.FromModeAndReading(ActiveMode, CurrentReading, false);
            _firstStepCompleted = false;
            _secondStepCompleted = false;
            _notepadEntries.Clear();
            SelectedChoice = AssessmentChoice.None;
            Outcome = AssessmentOutcome.Empty;
            CurrentState = SimulationState.AwaitingFirstMeasurement;

            ReadingChanged?.Invoke(CurrentReading);
            LcdStateChanged?.Invoke(CurrentLcdState);
            NotepadUpdated?.Invoke(_notepadEntries);
            AssessmentChoiceChanged?.Invoke(SelectedChoice);
            StateChanged?.Invoke(CurrentState);
            SimulationReset?.Invoke();
        }

        private void UpdateLcdState()
        {
            if (IsHoldEnabled && CurrentLcdState.IsPowered)
            {
                MultimeterLcdState held = new MultimeterLcdState(
                    CurrentLcdState.IsPowered,
                    CurrentLcdState.DigitsText,
                    true,
                    CurrentLcdState.Dc,
                    CurrentLcdState.Ac,
                    CurrentLcdState.Negative,
                    CurrentLcdState.LowBattery,
                    CurrentLcdState.Celsius,
                    CurrentLcdState.Fahrenheit,
                    CurrentLcdState.Hfe,
                    CurrentLcdState.Ncv,
                    CurrentLcdState.Diode,
                    CurrentLcdState.Continuity,
                    CurrentLcdState.Kilo,
                    CurrentLcdState.Mega,
                    CurrentLcdState.Ohm,
                    CurrentLcdState.Milli,
                    CurrentLcdState.Volt,
                    CurrentLcdState.Amp,
                    CurrentLcdState.PowerIcon);
                if (!CurrentLcdState.Equals(held))
                {
                    CurrentLcdState = held;
                    LcdStateChanged?.Invoke(CurrentLcdState);
                }
                return;
            }

            MultimeterLcdState next = MultimeterLcdState.FromModeAndReading(ActiveMode, CurrentReading, IsHoldEnabled);
            if (!CurrentLcdState.Equals(next))
            {
                CurrentLcdState = next;
                LcdStateChanged?.Invoke(CurrentLcdState);
            }
        }

        private void EvaluateConnection()
        {
            WirePair pair = new WirePair(RedWire, BlackWire);
            ResistanceReading nextReading = _lookup.TryGetReading(pair, out ResistanceReading validReading)
                ? validReading
                : ResistanceReading.Idle;

            bool readingChanged = !CurrentReading.Equals(nextReading);
            CurrentReading = nextReading;

            bool notepadChanged = false;
            bool stateChanged = false;

            if (nextReading.IsValid)
            {
                if (!_firstStepCompleted && pair.RedWire == WireId.WireA && pair.BlackWire == WireId.WireB)
                {
                    _firstStepCompleted = true;
                    _notepadEntries.Add(nextReading.NotepadEntry);
                    notepadChanged = true;

                    if (CurrentState == SimulationState.AwaitingFirstMeasurement)
                    {
                        CurrentState = SimulationState.AwaitingSecondMeasurement;
                        stateChanged = true;
                    }
                }
                else if (_firstStepCompleted && !_secondStepCompleted && pair.RedWire == WireId.WireA && pair.BlackWire == WireId.WireC)
                {
                    _secondStepCompleted = true;
                    _notepadEntries.Add(nextReading.NotepadEntry);
                    notepadChanged = true;

                    if (CurrentState == SimulationState.AwaitingSecondMeasurement)
                    {
                        CurrentState = SimulationState.ReadyForAssessment;
                        stateChanged = true;
                    }
                }
            }

            // State is finalized before firing events so re-entrant listeners observe consistent state.
            if (readingChanged)
            {
                ReadingChanged?.Invoke(CurrentReading);
                UpdateLcdState();
            }

            if (nextReading.IsValid && readingChanged && (ActiveMode == MultimeterMode.Resistance || ActiveMode == MultimeterMode.Continuity))
            {
                ValidMeasurementTriggered?.Invoke(CurrentReading);
            }

            if (notepadChanged)
            {
                NotepadUpdated?.Invoke(_notepadEntries);
            }

            if (stateChanged)
            {
                StateChanged?.Invoke(CurrentState);
            }
        }
    }
}
