using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using BridgeStone.Simulation.Core;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace BridgeStone.Simulation.Runtime
{
    /// <summary>
    /// Manages the notepad readout (with character-by-character typewriter + writing audio),
    /// instruction prompt, PASS/FAIL/SUBMIT buttons, and submission feedback UI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NotepadAssessmentView : MonoBehaviour
    {
        [Header("Notepad & Instructions")]
        [SerializeField] private GameObject notepadRoot;
        [SerializeField] private TMP_Text notepadText;
        [SerializeField] private RectTransform instructionBannerRect;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField, Min(0.01f)] private float charRevealInterval = 0.035f;
        [SerializeField] private AudioSource writeAudioSource;
        [SerializeField] private AudioClip writeClip;

        [Header("Idle Reminder (DOTween)")]
        [SerializeField, Min(0.5f)] private float initialShowDuration = 2.5f;
        [SerializeField, Min(0.5f)] private float idleReminderDelay = 3.0f;
        [SerializeField] private float instructionHiddenOffsetY = 90f;

        [Header("Assessment Controls")]
        [SerializeField] private GameObject assessmentButtonsRoot;
        [SerializeField] private Button passButton;
        [SerializeField] private Button failButton;
        [SerializeField] private Button submitButton;
        [SerializeField] private Image passHighlight;
        [SerializeField] private Image failHighlight;

        [Header("Feedback & Retry")]
        [SerializeField] private GameObject feedbackRoot;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private TMP_Text feedbackSubtitleText;
        [SerializeField] private Image feedbackAccentBar;
        [SerializeField] private Button retryButton;

        [Header("UI Audio")]
        [SerializeField] private AudioSource sfxAudioSource;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioClip successChimeClip;
        [SerializeField] private AudioClip errorToneClip;

        [Header("Visual Colors")]
        [SerializeField] private Color selectedOutlineColor = new Color(1f, 0.92f, 0.25f, 1f);
        [SerializeField] private Color unselectedOutlineColor = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color passFeedbackColor = new Color(0.16f, 0.72f, 0.28f, 1f);
        [SerializeField] private Color failFeedbackColor = new Color(0.84f, 0.22f, 0.22f, 1f);

        [Header("Animation")]
        [SerializeField, Min(0.05f)] private float panelAnimDuration = 0.28f;
        [SerializeField] private float notepadSlideOffsetX = -60f;

        private readonly StringBuilder _notepadBuilder = new StringBuilder(64);
        private Coroutine _typingCoroutine;
        private Coroutine _notepadAnimCoroutine;
        private WaitForSeconds _charWait;
        private RectTransform _notepadRect;
        private CanvasGroup _notepadCanvasGroup;
        private CanvasGroup _instructionCanvasGroup;
        private CanvasGroup _feedbackCanvasGroup;
        private Vector2 _notepadRestAnchoredPos;
        private Vector2 _instructionShownPos;
        private Tween _instructionPosTween;
        private Tween _instructionFadeTween;
        private Tween _feedbackScaleTween;
        private Tween _feedbackFadeTween;
        private SimulationState _currentState = SimulationState.AwaitingFirstMeasurement;
        private float _idleTimer;
        private float _initialHideTimer;
        private bool _instructionVisible;
        private bool _notepadVisible;
        private int _lastEntryCount;
        private int _revealedCharCount;

        /// <summary>Raised when the learner taps PASS.</summary>
        public event Action PassClicked;

        /// <summary>Raised when the learner taps FAIL.</summary>
        public event Action FailClicked;

        /// <summary>Raised when the learner taps SUBMIT.</summary>
        public event Action SubmitClicked;

        /// <summary>Raised when the learner taps Retry/Replace.</summary>
        public event Action RetryClicked;

        private void Awake()
        {
            _charWait = new WaitForSeconds(charRevealInterval);
            if (notepadRoot != null)
            {
                _notepadRect = notepadRoot.GetComponent<RectTransform>();
                _notepadCanvasGroup = GetOrAddCanvasGroup(notepadRoot);
                if (_notepadRect != null)
                {
                    _notepadRestAnchoredPos = _notepadRect.anchoredPosition;
                }
            }

            if (instructionBannerRect == null && instructionText != null && instructionText.transform.parent != null)
            {
                instructionBannerRect = instructionText.transform.parent as RectTransform;
            }

            if (instructionBannerRect != null)
            {
                _instructionCanvasGroup = GetOrAddCanvasGroup(instructionBannerRect.gameObject);
                _instructionShownPos = instructionBannerRect.anchoredPosition;
                _instructionVisible = true;
            }

            if (feedbackRoot != null)
            {
                _feedbackCanvasGroup = GetOrAddCanvasGroup(feedbackRoot);
            }
        }

        private void Update()
        {
            if (_currentState == SimulationState.Submitted || instructionBannerRect == null)
            {
                return;
            }

            if (IsPointerActive())
            {
                NotifyUserActivity();
                return;
            }

            if (_initialHideTimer > 0f)
            {
                _initialHideTimer -= Time.unscaledDeltaTime;
                if (_initialHideTimer <= 0f && _instructionVisible)
                {
                    SetInstructionVisible(false, true);
                }
                return;
            }

            if (!_instructionVisible)
            {
                _idleTimer += Time.unscaledDeltaTime;
                if (_idleTimer >= idleReminderDelay)
                {
                    SetInstructionVisible(true, true);
                }
            }
        }

        private void OnEnable()
        {
            if (passButton != null)
            {
                passButton.onClick.AddListener(OnPassButtonClicked);
            }

            if (failButton != null)
            {
                failButton.onClick.AddListener(OnFailButtonClicked);
            }

            if (submitButton != null)
            {
                submitButton.onClick.AddListener(OnSubmitButtonClicked);
            }

            if (retryButton != null)
            {
                retryButton.onClick.AddListener(OnRetryButtonClicked);
            }
        }

        private void OnDisable()
        {
            StopTyping();
            StopPanelAnimations();
            KillTweens();
            if (passButton != null)
            {
                passButton.onClick.RemoveListener(OnPassButtonClicked);
            }

            if (failButton != null)
            {
                failButton.onClick.RemoveListener(OnFailButtonClicked);
            }

            if (submitButton != null)
            {
                submitButton.onClick.RemoveListener(OnSubmitButtonClicked);
            }

            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(OnRetryButtonClicked);
            }
        }

        /// <summary>
        /// Updates the notepad lines from the recorded readings list, revealing new lines
        /// one character at a time with writing audio.
        /// </summary>
        public void SetNotepadEntries(IReadOnlyList<string> entries)
        {
            bool hasEntries = entries != null && entries.Count > 0;
            SetNotepadVisible(hasEntries);

            if (notepadText == null)
            {
                return;
            }

            if (!hasEntries)
            {
                StopTyping();
                _lastEntryCount = 0;
                _revealedCharCount = 0;
                notepadText.text = string.Empty;
                notepadText.maxVisibleCharacters = 0;
                return;
            }

            _notepadBuilder.Clear();
            for (int i = 0; i < entries.Count; i++)
            {
                if (i > 0)
                {
                    _notepadBuilder.Append('\n');
                }

                _notepadBuilder.Append(entries[i]);
            }

            string fullText = _notepadBuilder.ToString();
            int totalChars = fullText.Length;

            if (entries.Count <= _lastEntryCount)
            {
                StopTyping();
                _revealedCharCount = totalChars;
                notepadText.text = fullText;
                notepadText.maxVisibleCharacters = totalChars;
                return;
            }

            int startFrom = Mathf.Clamp(_revealedCharCount, 0, totalChars);
            _lastEntryCount = entries.Count;

            StopTyping();
            notepadText.text = fullText;
            notepadText.maxVisibleCharacters = startFrom;

            if (isActiveAndEnabled && startFrom < totalChars)
            {
                _typingCoroutine = StartCoroutine(RevealTextRoutine(startFrom, totalChars));
            }
            else
            {
                _revealedCharCount = totalChars;
                notepadText.maxVisibleCharacters = totalChars;
            }
        }

        private IEnumerator RevealTextRoutine(int startChar, int totalChars)
        {
            if (writeAudioSource != null && writeClip != null)
            {
                writeAudioSource.clip = writeClip;
                writeAudioSource.loop = true;
                writeAudioSource.Play();
            }

            for (int count = startChar + 1; count <= totalChars; count++)
            {
                _revealedCharCount = count;
                notepadText.maxVisibleCharacters = count;
                yield return _charWait;
            }

            if (writeAudioSource != null && writeAudioSource.isPlaying)
            {
                writeAudioSource.Stop();
            }

            _typingCoroutine = null;
        }

        private void StopTyping()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }

            if (writeAudioSource != null && writeAudioSource.isPlaying)
            {
                writeAudioSource.Stop();
            }
        }

        /// <summary>
        /// Updates visible controls and instruction prompt for the current simulation state.
        /// </summary>
        public void SetSimulationState(SimulationState state, AssessmentChoice currentChoice)
        {
            _currentState = state;
            bool showAssessmentControls = state == SimulationState.ReadyForAssessment;
            if (assessmentButtonsRoot != null)
            {
                assessmentButtonsRoot.SetActive(showAssessmentControls);
            }

            if (submitButton != null)
            {
                submitButton.gameObject.SetActive(showAssessmentControls);
                submitButton.interactable = showAssessmentControls && currentChoice != AssessmentChoice.None;
            }

            if (feedbackRoot != null && state != SimulationState.Submitted)
            {
                feedbackRoot.SetActive(false);
            }

            if (instructionText != null)
            {
                instructionText.text = GetInstructionForState(state);
            }

            if (state == SimulationState.Submitted)
            {
                SetInstructionVisible(false, true);
            }
            else
            {
                _idleTimer = 0f;
                _initialHideTimer = initialShowDuration;
                SetInstructionVisible(true, true);
            }

            SetSelectedChoice(currentChoice);
        }

        /// <summary>
        /// Resets the idle reminder timer and hides the reminder popup when the learner interacts.
        /// </summary>
        public void NotifyUserActivity()
        {
            _idleTimer = 0f;
            if (_initialHideTimer <= 0f && _instructionVisible && _currentState != SimulationState.Submitted)
            {
                SetInstructionVisible(false, true);
            }
        }

        /// <summary>
        /// Highlights the selected PASS or FAIL option and updates SUBMIT interactability.
        /// </summary>
        public void SetSelectedChoice(AssessmentChoice choice)
        {
            if (passHighlight != null)
            {
                passHighlight.color = choice == AssessmentChoice.Pass ? selectedOutlineColor : unselectedOutlineColor;
            }

            if (failHighlight != null)
            {
                failHighlight.color = choice == AssessmentChoice.Fail ? selectedOutlineColor : unselectedOutlineColor;
            }

            if (submitButton != null && submitButton.gameObject.activeSelf)
            {
                submitButton.interactable = choice != AssessmentChoice.None;
            }
        }

        /// <summary>
        /// Displays final submission feedback and hides the pre-submit notepad/buttons.
        /// </summary>
        public void ShowOutcome(AssessmentOutcome outcome)
        {
            SetNotepadVisible(false);

            if (assessmentButtonsRoot != null)
            {
                assessmentButtonsRoot.SetActive(false);
            }

            if (submitButton != null)
            {
                submitButton.gameObject.SetActive(false);
            }

            if (feedbackRoot != null)
            {
                feedbackRoot.SetActive(true);
                if (isActiveAndEnabled)
                {
                    AnimateFeedbackWithDoTween();
                }
            }

            if (feedbackText != null)
            {
                feedbackText.text = outcome.FeedbackMessage;
                feedbackText.color = outcome.IsCorrect ? passFeedbackColor : failFeedbackColor;
            }

            if (feedbackSubtitleText != null)
            {
                feedbackSubtitleText.text = outcome.IsCorrect
                    ? "Motor winding resistance verified."
                    : "Review your measurements and tap RETRY.";
            }

            if (feedbackAccentBar != null)
            {
                feedbackAccentBar.color = outcome.IsCorrect ? passFeedbackColor : failFeedbackColor;
            }

            if (sfxAudioSource != null)
            {
                AudioClip outcomeClip = outcome.IsCorrect ? successChimeClip : errorToneClip;
                if (outcomeClip != null)
                {
                    sfxAudioSource.PlayOneShot(outcomeClip);
                }
            }
        }

        private void SetNotepadVisible(bool visible)
        {
            if (notepadRoot == null || _notepadVisible == visible)
            {
                return;
            }

            _notepadVisible = visible;
            if (!visible)
            {
                if (_notepadAnimCoroutine != null)
                {
                    StopCoroutine(_notepadAnimCoroutine);
                    _notepadAnimCoroutine = null;
                }
                notepadRoot.SetActive(false);
                return;
            }

            notepadRoot.SetActive(true);
            if (isActiveAndEnabled)
            {
                if (_notepadAnimCoroutine != null)
                {
                    StopCoroutine(_notepadAnimCoroutine);
                }
                _notepadAnimCoroutine = StartCoroutine(AnimateNotepadInRoutine());
            }
        }

        private IEnumerator AnimateNotepadInRoutine()
        {
            float elapsed = 0f;
            Vector2 startPos = _notepadRestAnchoredPos + new Vector2(notepadSlideOffsetX, 0f);

            while (elapsed < panelAnimDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / panelAnimDuration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                float back = 1f + 0.08f * Mathf.Sin(t * Mathf.PI);

                if (_notepadRect != null)
                {
                    _notepadRect.anchoredPosition = Vector2.LerpUnclamped(startPos, _notepadRestAnchoredPos, ease);
                    _notepadRect.localScale = new Vector3(back, back, 1f);
                }
                if (_notepadCanvasGroup != null)
                {
                    _notepadCanvasGroup.alpha = ease;
                }

                yield return null;
            }

            if (_notepadRect != null)
            {
                _notepadRect.anchoredPosition = _notepadRestAnchoredPos;
                _notepadRect.localScale = Vector3.one;
            }
            if (_notepadCanvasGroup != null)
            {
                _notepadCanvasGroup.alpha = 1f;
            }
            _notepadAnimCoroutine = null;
        }

        private void StopPanelAnimations()
        {
            if (_notepadAnimCoroutine != null)
            {
                StopCoroutine(_notepadAnimCoroutine);
                _notepadAnimCoroutine = null;
            }
        }

        private void SetInstructionVisible(bool visible, bool animate)
        {
            if (instructionBannerRect == null || _instructionVisible == visible)
            {
                return;
            }

            _instructionVisible = visible;
            _instructionPosTween?.Kill();
            _instructionFadeTween?.Kill();

            Vector2 targetPos = visible
                ? _instructionShownPos
                : _instructionShownPos + new Vector2(0f, instructionHiddenOffsetY);
            float targetAlpha = visible ? 1f : 0f;

            if (!animate || !isActiveAndEnabled)
            {
                instructionBannerRect.anchoredPosition = targetPos;
                if (_instructionCanvasGroup != null)
                {
                    _instructionCanvasGroup.alpha = targetAlpha;
                    _instructionCanvasGroup.blocksRaycasts = visible;
                }
                return;
            }

            Ease moveEase = visible ? Ease.OutCubic : Ease.InCubic;
            _instructionPosTween = DOTween
                .To(() => instructionBannerRect.anchoredPosition, x => instructionBannerRect.anchoredPosition = x, targetPos, 0.30f)
                .SetEase(moveEase)
                .SetUpdate(true);

            if (_instructionCanvasGroup != null)
            {
                _instructionCanvasGroup.blocksRaycasts = visible;
                _instructionFadeTween = DOTween
                    .To(() => _instructionCanvasGroup.alpha, x => _instructionCanvasGroup.alpha = x, targetAlpha, 0.25f)
                    .SetUpdate(true);
            }
        }

        private void AnimateFeedbackWithDoTween()
        {
            _feedbackScaleTween?.Kill();
            _feedbackFadeTween?.Kill();

            RectTransform rt = feedbackRoot.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = new Vector3(0.78f, 0.78f, 1f);
                _feedbackScaleTween = rt.DOScale(Vector3.one, 0.34f).SetEase(Ease.OutBack).SetUpdate(true);
            }

            if (_feedbackCanvasGroup != null)
            {
                _feedbackCanvasGroup.alpha = 0f;
                _feedbackFadeTween = DOTween
                    .To(() => _feedbackCanvasGroup.alpha, x => _feedbackCanvasGroup.alpha = x, 1f, 0.24f)
                    .SetUpdate(true);
            }
        }

        private void KillTweens()
        {
            _instructionPosTween?.Kill();
            _instructionFadeTween?.Kill();
            _feedbackScaleTween?.Kill();
            _feedbackFadeTween?.Kill();
        }

        private static CanvasGroup GetOrAddCanvasGroup(GameObject go)
        {
            CanvasGroup cg = go.GetComponent<CanvasGroup>();
            return cg != null ? cg : go.AddComponent<CanvasGroup>();
        }

        private static bool IsPointerActive()
        {
            if (Touch.activeTouches.Count > 0)
            {
                return true;
            }

            Mouse mouse = Mouse.current;
            return mouse != null && mouse.leftButton.isPressed;
        }

        private void PlayUiClick()
        {
            if (sfxAudioSource != null && uiClickClip != null)
            {
                sfxAudioSource.PlayOneShot(uiClickClip);
            }
        }

        private void OnPassButtonClicked() { PlayUiClick(); NotifyUserActivity(); PassClicked?.Invoke(); }
        private void OnFailButtonClicked() { PlayUiClick(); NotifyUserActivity(); FailClicked?.Invoke(); }
        private void OnSubmitButtonClicked() { PlayUiClick(); NotifyUserActivity(); SubmitClicked?.Invoke(); }
        private void OnRetryButtonClicked() { PlayUiClick(); NotifyUserActivity(); RetryClicked?.Invoke(); }

        private static string GetInstructionForState(SimulationState state)
        {
            switch (state)
            {
                case SimulationState.AwaitingFirstMeasurement:
                    return "Step 1: Drag Red probe to Wire A and Black probe to Wire B.";
                case SimulationState.AwaitingSecondMeasurement:
                    return "Step 2: Keep Red probe on Wire A and move Black probe to Wire C.";
                case SimulationState.ReadyForAssessment:
                    return "Review readings on the notepad, select PASS or FAIL, then tap SUBMIT.";
                case SimulationState.Submitted:
                    return "Assessment submitted. Tap RETRY to repeat.";
                default:
                    return string.Empty;
            }
        }
    }
}
