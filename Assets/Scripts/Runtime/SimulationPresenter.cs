using System.Collections.Generic;
using BridgeStone.Simulation.Core;
using UnityEngine;

namespace BridgeStone.Simulation.Runtime
{
    /// <summary>
    /// Composition root bridging <see cref="MultimeterSimulationModel"/> with Unity views,
    /// audio feedback, and touch input.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SimulationPresenter : MonoBehaviour
    {
        [Header("Scene Controllers")]
        [SerializeField] private TouchProbeDragController dragController;
        [SerializeField] private MultimeterDisplayView multimeterDisplay;
        [SerializeField] private MultimeterDialView multimeterDial;
        [SerializeField] private NotepadAssessmentView assessmentView;

        [Header("Audio")]
        [SerializeField] private AudioSource beepAudioSource;
        [SerializeField] private AudioClip beepClip;

        private MultimeterSimulationModel _model;

        private void Awake()
        {
            _model = new MultimeterSimulationModel(new DefaultMotorResistanceLookup(), AssessmentChoice.Pass, MultimeterMode.Off);
        }

        private void OnEnable()
        {
            if (_model == null)
            {
                _model = new MultimeterSimulationModel(new DefaultMotorResistanceLookup(), AssessmentChoice.Pass, MultimeterMode.Off);
            }

            _model.LcdStateChanged += HandleLcdStateChanged;
            _model.ValidMeasurementTriggered += HandleValidMeasurement;
            _model.NotepadUpdated += HandleNotepadUpdated;
            _model.StateChanged += HandleStateChanged;
            _model.AssessmentChoiceChanged += HandleAssessmentChoiceChanged;
            _model.AssessmentSubmitted += HandleAssessmentSubmitted;
            _model.SimulationReset += HandleSimulationReset;

            if (dragController != null)
            {
                dragController.ProbePickedUp += HandleProbePickedUp;
                dragController.ProbeWireChanged += HandleProbeWireChanged;
            }

            if (assessmentView != null)
            {
                assessmentView.PassClicked += HandlePassClicked;
                assessmentView.FailClicked += HandleFailClicked;
                assessmentView.SubmitClicked += HandleSubmitClicked;
                assessmentView.RetryClicked += HandleRetryClicked;
            }

            if (multimeterDial != null)
            {
                multimeterDial.ModeSelected += SetMultimeterMode;
            }

            SyncAllViews();
        }

        private void OnDisable()
        {
            if (_model != null)
            {
                _model.LcdStateChanged -= HandleLcdStateChanged;
                _model.ValidMeasurementTriggered -= HandleValidMeasurement;
                _model.NotepadUpdated -= HandleNotepadUpdated;
                _model.StateChanged -= HandleStateChanged;
                _model.AssessmentChoiceChanged -= HandleAssessmentChoiceChanged;
                _model.AssessmentSubmitted -= HandleAssessmentSubmitted;
                _model.SimulationReset -= HandleSimulationReset;
            }

            if (dragController != null)
            {
                dragController.ProbePickedUp -= HandleProbePickedUp;
                dragController.ProbeWireChanged -= HandleProbeWireChanged;
            }

            if (assessmentView != null)
            {
                assessmentView.PassClicked -= HandlePassClicked;
                assessmentView.FailClicked -= HandleFailClicked;
                assessmentView.SubmitClicked -= HandleSubmitClicked;
                assessmentView.RetryClicked -= HandleRetryClicked;
            }

            if (multimeterDial != null)
            {
                multimeterDial.ModeSelected -= SetMultimeterMode;
            }
        }

        private void HandleProbePickedUp(ProbeId probeId)
        {
            if (assessmentView != null)
            {
                assessmentView.NotifyUserActivity();
            }

            if (_model.ActiveMode == MultimeterMode.Off)
            {
                _model.SetMode(MultimeterMode.Resistance);
                if (multimeterDial != null)
                {
                    multimeterDial.SetModeWithClick(MultimeterMode.Resistance);
                }
            }
        }

        private void HandleProbeWireChanged(ProbeId probeId, WireId wireId)
        {
            if (assessmentView != null)
            {
                assessmentView.NotifyUserActivity();
            }
            _model.SetProbeConnection(probeId, wireId);
        }

        private void HandleLcdStateChanged(MultimeterLcdState lcdState)
        {
            if (multimeterDisplay != null)
            {
                multimeterDisplay.SetLcdState(lcdState);
            }
        }

        /// <summary>
        /// Cycles or sets the multimeter dial mode from UI or 3D dial controls.
        /// </summary>
        public void SetMultimeterMode(MultimeterMode mode)
        {
            _model?.SetMode(mode);
        }

        private void HandleValidMeasurement(ResistanceReading reading)
        {
            if (beepAudioSource != null && beepClip != null)
            {
                beepAudioSource.PlayOneShot(beepClip);
            }
        }

        private void HandleNotepadUpdated(IReadOnlyList<string> entries)
        {
            if (assessmentView != null)
            {
                assessmentView.SetNotepadEntries(entries);
            }
        }

        private void HandleStateChanged(SimulationState state)
        {
            if (assessmentView != null)
            {
                assessmentView.SetSimulationState(state, _model.SelectedChoice);
            }

            if (dragController != null)
            {
                dragController.SetInteractionLocked(state == SimulationState.Submitted);
            }
        }

        private void HandleAssessmentChoiceChanged(AssessmentChoice choice)
        {
            if (assessmentView != null)
            {
                assessmentView.SetSelectedChoice(choice);
            }
        }

        private void HandleAssessmentSubmitted(AssessmentOutcome outcome)
        {
            if (assessmentView != null)
            {
                assessmentView.ShowOutcome(outcome);
            }
        }

        private void HandleSimulationReset()
        {
            if (dragController != null)
            {
                dragController.SetInteractionLocked(false);
                dragController.ResetProbes();
            }

            SyncAllViews();
        }

        private void HandlePassClicked()
        {
            _model.SelectAssessment(AssessmentChoice.Pass);
        }

        private void HandleFailClicked()
        {
            _model.SelectAssessment(AssessmentChoice.Fail);
        }

        private void HandleSubmitClicked()
        {
            _model.SubmitAssessment();
        }

        private void HandleRetryClicked()
        {
            _model.Reset();
        }

        private void SyncAllViews()
        {
            if (multimeterDisplay != null)
            {
                multimeterDisplay.SetLcdState(_model.CurrentLcdState);
            }

            if (multimeterDial != null)
            {
                multimeterDial.SetMode(_model.ActiveMode);
            }

            if (assessmentView != null)
            {
                assessmentView.SetNotepadEntries(_model.NotepadEntries);
                assessmentView.SetSimulationState(_model.CurrentState, _model.SelectedChoice);
            }
        }
    }
}
