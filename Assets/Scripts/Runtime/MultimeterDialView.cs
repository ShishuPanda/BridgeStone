using System;
using System.Collections;
using BridgeStone.Simulation.Core;
using UnityEngine;
namespace BridgeStone.Simulation.Runtime
{
    /// <summary>
    /// Rotates the multimeter's 3D selector knob around its local Z-axis to match
    /// the active <see cref="MultimeterMode"/> and cycles modes when tapped/clicked.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MultimeterDialView : MonoBehaviour
    {
        [Serializable]
        private struct DialDetent
        {
            public MultimeterMode Mode;
            public float ZAngle;
        }

        [SerializeField] private Transform knobTransform;
        [SerializeField, Min(1f)] private float rotateSharpness = 24f;
        [SerializeField, Min(1f)] private float detentStepDegrees = 18f;
        [SerializeField, Min(0.02f)] private float detentStepInterval = 0.055f;
        [SerializeField] private AudioSource dialAudioSource;
        [SerializeField] private AudioClip dialClickClip;
        [SerializeField] private DialDetent[] detents =
        {
            new DialDetent { Mode = MultimeterMode.Resistance, ZAngle = 162f },   // 2K Ohm (clockwise)
            new DialDetent { Mode = MultimeterMode.Continuity, ZAngle = -162f },  // Continuity / Diode
            new DialDetent { Mode = MultimeterMode.DcVoltage, ZAngle = 54f },     // 20V DC (clockwise)
            new DialDetent { Mode = MultimeterMode.AcVoltage, ZAngle = -36f },    // 600V AC
            new DialDetent { Mode = MultimeterMode.DcCurrent, ZAngle = -108f },   // 200mA DC
            new DialDetent { Mode = MultimeterMode.Hfe, ZAngle = -144f },         // hFE
            new DialDetent { Mode = MultimeterMode.Ncv, ZAngle = -18f },          // NCV
            new DialDetent { Mode = MultimeterMode.Off, ZAngle = 0f }             // OFF
        };

        private int _currentIndex;
        private float _currentZ;
        private Quaternion _targetRotation = Quaternion.identity;
        private Coroutine _stepCoroutine;
        private WaitForSeconds _stepWait;

        /// <summary>Raised when the user taps the dial to select a new mode.</summary>
        public event Action<MultimeterMode> ModeSelected;

        private void Reset()
        {
            knobTransform = transform;
        }

        private void Awake()
        {
            _stepWait = new WaitForSeconds(detentStepInterval);
            if (knobTransform == null)
            {
                knobTransform = transform;
            }

            ApplyInstant(MultimeterMode.Off);
        }

        private void OnDisable()
        {
            if (_stepCoroutine != null)
            {
                StopCoroutine(_stepCoroutine);
                _stepCoroutine = null;
            }
        }

        private void Update()
        {
            if (knobTransform == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                return;
            }

            float alpha = 1f - Mathf.Exp(-rotateSharpness * dt);
            knobTransform.localRotation = Quaternion.Slerp(knobTransform.localRotation, _targetRotation, alpha);
        }

        /// <summary>
        /// Advances the dial to the next configured mode and notifies listeners.
        /// </summary>
        public void CycleNextMode()
        {
            if (detents == null || detents.Length == 0)
            {
                return;
            }

            _currentIndex = (_currentIndex + 1) % detents.Length;
            MultimeterMode nextMode = detents[_currentIndex].Mode;
            SetMode(nextMode);
            if (dialAudioSource != null && dialClickClip != null)
            {
                dialAudioSource.PlayOneShot(dialClickClip);
            }
            ModeSelected?.Invoke(nextMode);
        }

        /// <summary>
        /// Steps the dial one detent at a time (18 degrees per click) until reaching <paramref name="mode"/>,
        /// playing the mechanical click sound on each detent.
        /// </summary>
        public void SetModeWithClick(MultimeterMode mode)
        {
            int idx = FindDetentIndex(mode);
            if (idx < 0)
            {
                return;
            }

            _currentIndex = idx;
            float targetZ = detents[idx].ZAngle;

            if (!isActiveAndEnabled)
            {
                _currentZ = targetZ;
                _targetRotation = Quaternion.Euler(0f, 0f, _currentZ);
                if (knobTransform != null)
                {
                    knobTransform.localRotation = _targetRotation;
                }
                return;
            }

            if (_stepCoroutine != null)
            {
                StopCoroutine(_stepCoroutine);
            }

            _stepCoroutine = StartCoroutine(StepToAngleRoutine(targetZ));
        }

        private IEnumerator StepToAngleRoutine(float targetZ)
        {
            float delta = Mathf.DeltaAngle(_currentZ, targetZ);
            if (Mathf.Abs(delta) < 1f)
            {
                _currentZ = targetZ;
                _targetRotation = Quaternion.Euler(0f, 0f, _currentZ);
                _stepCoroutine = null;
                yield break;
            }

            int steps = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(delta) / detentStepDegrees));
            float dir = Mathf.Sign(delta);

            for (int i = 0; i < steps; i++)
            {
                _currentZ = (i == steps - 1) ? targetZ : _currentZ + dir * detentStepDegrees;
                _targetRotation = Quaternion.Euler(0f, 0f, _currentZ);

                if (dialAudioSource != null && dialClickClip != null)
                {
                    dialAudioSource.PlayOneShot(dialClickClip);
                }

                yield return _stepWait;
            }

            _stepCoroutine = null;
        }

        /// <summary>
        /// Sets the target Z-axis rotation for <paramref name="mode"/>.
        /// </summary>
        public void SetMode(MultimeterMode mode)
        {
            int idx = FindDetentIndex(mode);
            if (idx >= 0)
            {
                _currentIndex = idx;
                _currentZ = detents[idx].ZAngle;
                _targetRotation = Quaternion.Euler(0f, 0f, _currentZ);
            }
        }

        private void ApplyInstant(MultimeterMode mode)
        {
            SetMode(mode);
            if (knobTransform != null)
            {
                knobTransform.localRotation = _targetRotation;
            }
        }

        private int FindDetentIndex(MultimeterMode mode)
        {
            if (detents == null)
            {
                return -1;
            }

            for (int i = 0; i < detents.Length; i++)
            {
                if (detents[i].Mode == mode)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
