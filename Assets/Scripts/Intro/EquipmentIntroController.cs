using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace BridgeStone.Simulation.Intro
{
    /// <summary>
    /// Standalone product introduction controller that lifts each tool/component from the workbench
    /// centered by its visual bounds, blurs the background via URP Depth of Field, allows manual
    /// 360-degree rotation around the object's center, and reveals specs word-by-word on a glassmorphic UI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentIntroController : MonoBehaviour
    {
        [Header("Master Toggle")]
        [SerializeField] private bool playIntroduction = true;

        [Header("Scene & Simulation Hand-Off")]
        [SerializeField] private Camera introCamera;
        [SerializeField] private Camera inspectOverlayCamera;
        [SerializeField] private GameObject blurBackdropCanvas;
        [SerializeField] private string inspectLayerName = "InspectTarget";
        [SerializeField] private VolumeProfile postProcessProfile;
        [SerializeField] private MonoBehaviour[] behavioursToPauseDuringIntro;
        [SerializeField] private GameObject[] objectsToHideDuringIntro;
        [SerializeField] private GameObject[] objectsToHideDuringMultimeter;
        [SerializeField] private int multimeterItemIndex = 0;
        [SerializeField] private GameObject[] objectsToHideDuringFan;
        [SerializeField] private int fanItemIndex = 1;

        [Header("Intro Items")]
        [SerializeField] private IntroItemEntry[] items;
        [SerializeField, Min(0.1f)] private float liftDuration = 0.55f;
        [SerializeField, Min(0.05f)] private float rotationSensitivity = 0.28f;
        [SerializeField, Min(0f)] private float idleTurntableSpeed = 12f;

        [Header("Depth of Field Blur (Active Only During Intro)")]
        [SerializeField] private float dofGaussianStart = 0.1f;
        [SerializeField] private float dofGaussianEnd = 2.0f;
        [SerializeField, Range(0.5f, 1.5f)] private float dofMaxRadius = 1.5f;

        [Header("Glassmorphic Info UI")]
        [SerializeField] private GameObject introHudRoot;
        [SerializeField] private RectTransform infoCardRect;
        [SerializeField] private TMP_Text stepCounterText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField, Min(0.01f)] private float wordRevealInterval = 0.045f;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextButtonLabel;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button skipButton;
        [SerializeField] private Image[] progressDots;
        [SerializeField] private Color activeDotColor = new Color(0.28f, 0.72f, 1f, 1f);
        [SerializeField] private Color inactiveDotColor = new Color(1f, 1f, 1f, 0.28f);

        [Header("Welcome Briefing Card")]
        [SerializeField] private GameObject welcomePanel;
        [SerializeField] private Button beginInspectionButton;
        [SerializeField] private Button skipToLabButton;
        [SerializeField] private AudioClip welcomeVoiceClip;

        [Header("Intro Audio")]
        [SerializeField] private AudioSource introAudioSource;
        [SerializeField] private AudioSource voiceAudioSource;
        [SerializeField] private AudioClip introWhooshClip;
        [SerializeField] private AudioClip uiClickClip;

        private DepthOfField _dof;
        private CanvasGroup _cardCanvasGroup;
        private Tween _moveTween;
        private Tween _rotTween;
        private Tween _scaleTween;
        private Tween _cardFadeTween;
        private Tween _cardSlideTween;
        private Coroutine _wordRevealCoroutine;
        private WaitForSeconds _wordWait;

        private readonly List<(Transform tr, int layer)> _savedLayers = new List<(Transform tr, int layer)>(32);
        private int _inspectLayer = -1;
        private Vector3 _originalPos;
        private Quaternion _originalRot;
        private Vector3 _originalScale;
        private Vector3 _localBoundsCenter;
        private Vector2 _cardShownPos;
        private int _currentIndex = -1;
        private bool _isIntroActive;
        private bool _isTransitioning;
        private bool _isRotating;
        private Vector2 _lastPointerPos;

        private void Awake()
        {
            _wordWait = new WaitForSeconds(wordRevealInterval);
            _inspectLayer = LayerMask.NameToLayer(inspectLayerName);

            if (introCamera == null)
            {
                introCamera = Camera.main;
            }

            if (infoCardRect != null)
            {
                _cardShownPos = infoCardRect.anchoredPosition;
                _cardCanvasGroup = infoCardRect.GetComponent<CanvasGroup>();
                if (_cardCanvasGroup == null)
                {
                    _cardCanvasGroup = infoCardRect.gameObject.AddComponent<CanvasGroup>();
                }
            }

            if (postProcessProfile != null)
            {
                postProcessProfile.TryGet(out _dof);
            }
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();

            if (nextButton != null)
            {
                nextButton.onClick.AddListener(HandleNextClicked);
            }

            if (prevButton != null)
            {
                prevButton.onClick.AddListener(HandlePrevClicked);
            }

            if (skipButton != null)
            {
                skipButton.onClick.AddListener(HandleSkipClicked);
            }

            if (beginInspectionButton != null)
            {
                beginInspectionButton.onClick.AddListener(HandleBeginInspectionClicked);
            }

            if (skipToLabButton != null)
            {
                skipToLabButton.onClick.AddListener(HandleSkipClicked);
            }
        }

        private void Start()
        {
            if (playIntroduction && items != null && items.Length > 0)
            {
                BeginIntroduction();
            }
            else
            {
                SetIsolationOverlayActive(false);
                SetDofActive(false);
                SetMultimeterExtrasHidden(false);
                SetFanExtrasHidden(false);
                if (introHudRoot != null)
                {
                    introHudRoot.SetActive(false);
                }
            }
        }

        private void OnDisable()
        {
            KillAllTweens();
            StopWordReveal();
            StopVoiceOver();
            RestoreSavedLayers();
            SetIsolationOverlayActive(false);
            SetDofActive(false);
            SetMultimeterExtrasHidden(false);
            SetFanExtrasHidden(false);

            if (nextButton != null)
            {
                nextButton.onClick.RemoveListener(HandleNextClicked);
            }

            if (prevButton != null)
            {
                prevButton.onClick.RemoveListener(HandlePrevClicked);
            }

            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(HandleSkipClicked);
            }

            if (beginInspectionButton != null)
            {
                beginInspectionButton.onClick.RemoveListener(HandleBeginInspectionClicked);
            }

            if (skipToLabButton != null)
            {
                skipToLabButton.onClick.RemoveListener(HandleSkipClicked);
            }

            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            if (!_isIntroActive || _isTransitioning || _currentIndex < 0 || _currentIndex >= items.Length)
            {
                return;
            }

            Transform target = items[_currentIndex].TargetTransform;
            if (target == null || introCamera == null)
            {
                return;
            }

            HandleManualRotation(target);

            if (!_isRotating && idleTurntableSpeed > 0f)
            {
                float dt = Time.unscaledDeltaTime;
                if (dt > 0f && !float.IsNaN(dt) && !float.IsInfinity(dt))
                {
                    Vector3 pivotWorld = target.TransformPoint(_localBoundsCenter);
                    target.RotateAround(pivotWorld, Vector3.up, idleTurntableSpeed * dt);
                }
            }
        }

        /// <summary>
        /// Public entry point to replay the equipment showcase from the main HUD.
        /// </summary>
        public void ReplayIntroduction()
        {
            if (_isIntroActive || items == null || items.Length == 0)
            {
                return;
            }

            PlayClip(uiClickClip);
            BeginIntroduction();
        }

        private void BeginIntroduction()
        {
            _isIntroActive = true;
            _currentIndex = -1;
            SetSimulationPaused(true);
            SetIsolationOverlayActive(true);
            SetDofActive(true);

            if (introHudRoot != null)
            {
                introHudRoot.SetActive(true);
            }

            if (welcomePanel != null)
            {
                welcomePanel.SetActive(true);
                if (infoCardRect != null)
                {
                    infoCardRect.gameObject.SetActive(false);
                }
                PlayVoiceOver(welcomeVoiceClip);
            }
            else
            {
                if (infoCardRect != null)
                {
                    infoCardRect.gameObject.SetActive(true);
                }
                ShowItem(0);
            }
        }

        private void HandleBeginInspectionClicked()
        {
            if (!_isIntroActive)
            {
                return;
            }

            PlayClip(uiClickClip);
            StopVoiceOver();

            if (welcomePanel != null)
            {
                welcomePanel.SetActive(false);
            }

            if (infoCardRect != null)
            {
                infoCardRect.gameObject.SetActive(true);
            }

            ShowItem(0);
        }

        private void ShowItem(int index)
        {
            _currentIndex = index;
            IntroItemEntry entry = items[index];
            Transform target = entry.TargetTransform;

            SetMultimeterExtrasHidden(index == multimeterItemIndex);
            SetFanExtrasHidden(index == fanItemIndex);
            UpdateInfoCard(index, entry);

            if (target == null || introCamera == null)
            {
                _isTransitioning = false;
                return;
            }

            _originalPos = target.position;
            _originalRot = target.rotation;
            _originalScale = target.localScale;
            _localBoundsCenter = ComputeLocalBoundsCenter(target);
            MoveToInspectLayer(target);

            Vector3 inspectWorldCenter = introCamera.transform.TransformPoint(entry.InspectOffsetFromCamera);
            Quaternion inspectWorldRot = introCamera.transform.rotation * Quaternion.Euler(entry.InspectInitialEuler);
            Vector3 inspectScale = _originalScale * entry.InspectScaleMultiplier;

            // Offset target.position so its visual bounds center sits exactly at inspectWorldCenter.
            Vector3 scaledLocalCenter = Vector3.Scale(_localBoundsCenter, inspectScale);
            Vector3 invOriginalScale = new Vector3(
                Mathf.Abs(_originalScale.x) > 1e-5f ? 1f / _originalScale.x : 1f,
                Mathf.Abs(_originalScale.y) > 1e-5f ? 1f / _originalScale.y : 1f,
                Mathf.Abs(_originalScale.z) > 1e-5f ? 1f / _originalScale.z : 1f);
            Vector3 worldCenterOffset = inspectWorldRot * Vector3.Scale(scaledLocalCenter, invOriginalScale);
            Vector3 inspectRootPos = inspectWorldCenter - worldCenterOffset;

            KillTransformTweens();
            _isTransitioning = true;
            PlayClip(introWhooshClip);

            _moveTween = target.DOMove(inspectRootPos, liftDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            _rotTween = target.DORotateQuaternion(inspectWorldRot, liftDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            _scaleTween = target.DOScale(inspectScale, liftDuration).SetEase(Ease.OutCubic).SetUpdate(true)
                .OnComplete(() => _isTransitioning = false);
        }

        private void ReturnCurrentItemAndAdvance(Action onReturned)
        {
            if (_currentIndex < 0 || _currentIndex >= items.Length)
            {
                onReturned?.Invoke();
                return;
            }

            Transform target = items[_currentIndex].TargetTransform;
            if (target == null)
            {
                onReturned?.Invoke();
                return;
            }

            KillTransformTweens();
            _isTransitioning = true;
            _isRotating = false;

            float returnDur = liftDuration * 0.8f;
            _moveTween = target.DOMove(_originalPos, returnDur).SetEase(Ease.InOutCubic).SetUpdate(true);
            _rotTween = target.DORotateQuaternion(_originalRot, returnDur).SetEase(Ease.InOutCubic).SetUpdate(true);
            _scaleTween = target.DOScale(_originalScale, returnDur).SetEase(Ease.InOutCubic).SetUpdate(true)
                .OnComplete(() =>
                {
                    RestoreSavedLayers();
                    _isTransitioning = false;
                    onReturned?.Invoke();
                });
        }

        private void HandleNextClicked()
        {
            if (!_isIntroActive || _isTransitioning)
            {
                return;
            }

            PlayClip(uiClickClip);
            int nextIndex = _currentIndex + 1;
            ReturnCurrentItemAndAdvance(() =>
            {
                if (nextIndex < items.Length)
                {
                    ShowItem(nextIndex);
                }
                else
                {
                    CompleteIntroduction();
                }
            });
        }

        private void HandlePrevClicked()
        {
            if (!_isIntroActive || _isTransitioning || _currentIndex <= 0)
            {
                return;
            }

            PlayClip(uiClickClip);
            int prevIndex = _currentIndex - 1;
            ReturnCurrentItemAndAdvance(() => ShowItem(prevIndex));
        }

        private void HandleSkipClicked()
        {
            PlayClip(uiClickClip);
            FinishIntroduction();
        }

        /// <summary>
        /// Immediately returns the active item to the table and hands off to the main simulation.
        /// </summary>
        public void FinishIntroduction()
        {
            if (!_isIntroActive)
            {
                return;
            }

            if (_currentIndex >= 0 && _currentIndex < items.Length)
            {
                Transform target = items[_currentIndex].TargetTransform;
                if (target != null)
                {
                    KillTransformTweens();
                    target.SetPositionAndRotation(_originalPos, _originalRot);
                    target.localScale = _originalScale;
                }
            }

            CompleteIntroduction();
        }

        private void CompleteIntroduction()
        {
            _isIntroActive = false;
            _isTransitioning = false;
            _isRotating = false;

            StopWordReveal();
            StopVoiceOver();
            RestoreSavedLayers();
            SetMultimeterExtrasHidden(false);
            SetFanExtrasHidden(false);
            SetIsolationOverlayActive(false);
            SetDofActive(false);

            if (introHudRoot != null)
            {
                introHudRoot.SetActive(false);
            }

            SetSimulationPaused(false);
        }

        private void HandleManualRotation(Transform target)
        {
            if (Touch.activeTouches.Count > 0)
            {
                Touch touch = Touch.activeTouches[0];
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (!IsPointerOverUI(touch.touchId))
                    {
                        _isRotating = true;
                        _lastPointerPos = touch.screenPosition;
                    }
                }
                else if (_isRotating && (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved || touch.phase == UnityEngine.InputSystem.TouchPhase.Stationary))
                {
                    ApplyDeltaRotation(target, touch.screenPosition - _lastPointerPos);
                    _lastPointerPos = touch.screenPosition;
                }
                else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended || touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    _isRotating = false;
                }
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 pos = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (!IsPointerOverUI(-1))
                {
                    _isRotating = true;
                    _lastPointerPos = pos;
                }
            }
            else if (_isRotating && mouse.leftButton.isPressed)
            {
                ApplyDeltaRotation(target, pos - _lastPointerPos);
                _lastPointerPos = pos;
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                _isRotating = false;
            }
        }

        private void ApplyDeltaRotation(Transform target, Vector2 delta)
        {
            if (delta.sqrMagnitude < 0.01f)
            {
                return;
            }

            Vector3 pivotWorld = target.TransformPoint(_localBoundsCenter);
            Vector3 camUp = introCamera.transform.up;
            Vector3 camRight = introCamera.transform.right;

            target.RotateAround(pivotWorld, camUp, -delta.x * rotationSensitivity);
            target.RotateAround(pivotWorld, camRight, delta.y * rotationSensitivity);
        }

        private static Vector3 ComputeLocalBoundsCenter(Transform target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(false);
            if (renderers == null || renderers.Length == 0)
            {
                return Vector3.zero;
            }

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combined.Encapsulate(renderers[i].bounds);
            }

            return target.InverseTransformPoint(combined.center);
        }

        private void UpdateInfoCard(int index, IntroItemEntry entry)
        {
            if (stepCounterText != null)
            {
                stepCounterText.text = $"EQUIPMENT {index + 1} OF {items.Length}";
            }

            if (titleText != null)
            {
                titleText.text = entry.ItemTitle;
            }

            if (badgeText != null)
            {
                badgeText.text = entry.CategoryBadge;
            }

            if (descriptionText != null)
            {
                StopWordReveal();
                string fullDesc = entry.Description ?? string.Empty;
                descriptionText.text = fullDesc;
                descriptionText.maxVisibleCharacters = 0;

                float revealInterval = wordRevealInterval;
                if (entry.VoiceClip != null)
                {
                    PlayVoiceOver(entry.VoiceClip);
                    int wordCount = CountWords(fullDesc);
                    if (wordCount > 0)
                    {
                        revealInterval = Mathf.Clamp((entry.VoiceClip.length * 0.92f) / wordCount, 0.03f, 0.35f);
                    }
                }
                else
                {
                    StopVoiceOver();
                }

                if (isActiveAndEnabled && fullDesc.Length > 0)
                {
                    _wordRevealCoroutine = StartCoroutine(RevealWordsRoutine(fullDesc, revealInterval));
                }
                else
                {
                    descriptionText.maxVisibleCharacters = fullDesc.Length;
                }
            }

            if (nextButtonLabel != null)
            {
                nextButtonLabel.text = index == items.Length - 1 ? "START TEST" : "NEXT";
            }

            if (prevButton != null)
            {
                prevButton.interactable = index > 0;
            }

            if (progressDots != null)
            {
                for (int i = 0; i < progressDots.Length; i++)
                {
                    if (progressDots[i] != null)
                    {
                        progressDots[i].color = i == index ? activeDotColor : inactiveDotColor;
                    }
                }
            }

            if (infoCardRect != null)
            {
                _cardSlideTween?.Kill();
                _cardFadeTween?.Kill();
                infoCardRect.anchoredPosition = _cardShownPos + new Vector2(45f, 0f);
                _cardSlideTween = DOTween
                    .To(() => infoCardRect.anchoredPosition, x => infoCardRect.anchoredPosition = x, _cardShownPos, 0.35f)
                    .SetEase(Ease.OutCubic)
                    .SetUpdate(true);

                if (_cardCanvasGroup != null)
                {
                    _cardCanvasGroup.alpha = 0f;
                    _cardFadeTween = DOTween
                        .To(() => _cardCanvasGroup.alpha, x => _cardCanvasGroup.alpha = x, 1f, 0.30f)
                        .SetUpdate(true);
                }
            }
        }

        private IEnumerator RevealWordsRoutine(string text, float intervalSeconds)
        {
            int len = text.Length;
            int i = 0;
            WaitForSeconds wait = Mathf.Approximately(intervalSeconds, wordRevealInterval)
                ? _wordWait
                : new WaitForSeconds(intervalSeconds);

            while (i < len)
            {
                while (i < len && char.IsWhiteSpace(text[i]))
                {
                    i++;
                }

                while (i < len && !char.IsWhiteSpace(text[i]))
                {
                    i++;
                }

                descriptionText.maxVisibleCharacters = i;
                yield return wait;
            }

            descriptionText.maxVisibleCharacters = len;
            _wordRevealCoroutine = null;
        }

        private static int CountWords(string text)
        {
            int count = 0;
            bool inWord = false;
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsWhiteSpace(text[i]))
                {
                    inWord = false;
                }
                else if (!inWord)
                {
                    inWord = true;
                    count++;
                }
            }
            return count;
        }

        private void PlayVoiceOver(AudioClip clip)
        {
            if (voiceAudioSource == null)
            {
                return;
            }

            voiceAudioSource.Stop();
            if (clip != null)
            {
                voiceAudioSource.clip = clip;
                voiceAudioSource.loop = false;
                voiceAudioSource.Play();
            }
        }

        private void StopVoiceOver()
        {
            if (voiceAudioSource != null && voiceAudioSource.isPlaying)
            {
                voiceAudioSource.Stop();
            }
        }

        private void StopWordReveal()
        {
            if (_wordRevealCoroutine != null)
            {
                StopCoroutine(_wordRevealCoroutine);
                _wordRevealCoroutine = null;
            }
        }

        private void SetMultimeterExtrasHidden(bool hidden)
        {
            SetObjectsHidden(objectsToHideDuringMultimeter, hidden);
        }

        private void SetFanExtrasHidden(bool hidden)
        {
            SetObjectsHidden(objectsToHideDuringFan, hidden);
        }

        private static void SetObjectsHidden(GameObject[] objects, bool hidden)
        {
            if (objects == null)
            {
                return;
            }

            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i] != null)
                {
                    objects[i].SetActive(!hidden);
                }
            }
        }

        private void SetSimulationPaused(bool paused)
        {
            if (behavioursToPauseDuringIntro != null)
            {
                for (int i = 0; i < behavioursToPauseDuringIntro.Length; i++)
                {
                    if (behavioursToPauseDuringIntro[i] != null)
                    {
                        behavioursToPauseDuringIntro[i].enabled = !paused;
                    }
                }
            }

            if (objectsToHideDuringIntro != null)
            {
                for (int i = 0; i < objectsToHideDuringIntro.Length; i++)
                {
                    if (objectsToHideDuringIntro[i] != null)
                    {
                        objectsToHideDuringIntro[i].SetActive(!paused);
                    }
                }
            }
        }

        private void SetIsolationOverlayActive(bool active)
        {
            if (inspectOverlayCamera != null)
            {
                inspectOverlayCamera.gameObject.SetActive(active);
            }

            if (blurBackdropCanvas != null)
            {
                blurBackdropCanvas.SetActive(active);
            }
        }

        private void MoveToInspectLayer(Transform root)
        {
            RestoreSavedLayers();
            if (_inspectLayer < 0 || root == null)
            {
                return;
            }

            AssignLayerRecursive(root);
        }

        private void AssignLayerRecursive(Transform t)
        {
            _savedLayers.Add((t, t.gameObject.layer));
            t.gameObject.layer = _inspectLayer;
            for (int i = 0; i < t.childCount; i++)
            {
                AssignLayerRecursive(t.GetChild(i));
            }
        }

        private void RestoreSavedLayers()
        {
            for (int i = 0; i < _savedLayers.Count; i++)
            {
                (Transform tr, int layer) = _savedLayers[i];
                if (tr != null)
                {
                    tr.gameObject.layer = layer;
                }
            }

            _savedLayers.Clear();
        }

        private void SetDofActive(bool active)
        {
            if (_dof == null)
            {
                return;
            }

            _dof.active = active;
            if (active)
            {
                _dof.mode.Override(DepthOfFieldMode.Gaussian);
                _dof.gaussianStart.Override(dofGaussianStart);
                _dof.gaussianEnd.Override(dofGaussianEnd);
                _dof.gaussianMaxRadius.Override(dofMaxRadius);
            }
        }

        private void KillTransformTweens()
        {
            _moveTween?.Kill();
            _rotTween?.Kill();
            _scaleTween?.Kill();
        }

        private void KillAllTweens()
        {
            KillTransformTweens();
            _cardFadeTween?.Kill();
            _cardSlideTween?.Kill();
        }

        /// <summary>
        /// Captures the currently inspected object's live Scene-view position, rotation, and scale
        /// into the active <see cref="IntroItemEntry"/>. Use Copy Component -> Paste Component Values
        /// after exiting Play Mode to keep the pose.
        /// </summary>
        [ContextMenu("Capture Active Item Pose")]
        private void CaptureActiveItemPose()
        {
            if (!_isIntroActive || _currentIndex < 0 || _currentIndex >= items.Length || introCamera == null)
            {
                Debug.LogWarning("[EquipmentIntroController] Enter Play Mode while inspecting an item to capture its pose.");
                return;
            }

            IntroItemEntry entry = items[_currentIndex];
            Transform target = entry.TargetTransform;
            if (target == null)
            {
                return;
            }

            Vector3 worldCenter = target.TransformPoint(_localBoundsCenter);
            Vector3 offset = introCamera.transform.InverseTransformPoint(worldCenter);
            Vector3 euler = (Quaternion.Inverse(introCamera.transform.rotation) * target.rotation).eulerAngles;
            float baseScale = Mathf.Abs(_originalScale.x) > 1e-5f ? _originalScale.x : 1f;
            float scaleMult = target.localScale.x / baseScale;

            entry.SetInspectPose(offset, euler, scaleMult);
            Debug.Log($"[EquipmentIntroController] Captured '{entry.ItemTitle}': offset={offset}, euler={euler}, scale={scaleMult:F2}. Now Copy Component -> exit Play -> Paste Component Values.");
        }

        private void PlayClip(AudioClip clip)
        {
            if (introAudioSource != null && clip != null)
            {
                introAudioSource.PlayOneShot(clip);
            }
        }

        private static bool IsPointerOverUI(int pointerId)
        {
            EventSystem current = EventSystem.current;
            return current != null && current.IsPointerOverGameObject(pointerId);
        }
    }
}
