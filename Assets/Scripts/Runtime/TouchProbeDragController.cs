using System;
using BridgeStone.Simulation.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace BridgeStone.Simulation.Runtime
{
    /// <summary>
    /// Handles independent touch (and Editor mouse fallback) dragging for red and black probes
    /// on a camera-aligned plane at the wire-contact depth to eliminate 3D parallax deviation,
    /// with magnetic snap-assist and zero-allocation physics queries.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TouchProbeDragController : MonoBehaviour
    {
        private struct DragSlot
        {
            public bool IsActive;
            public int PointerId;
            public MultimeterProbeView Probe;
            public WireContactPoint HoveredContact;
        }

        [Header("Scene References")]
        [SerializeField] private Camera simulationCamera;
        [SerializeField] private MultimeterProbeView redProbe;
        [SerializeField] private MultimeterProbeView blackProbe;
        [SerializeField] private Transform dragPlaneAnchor;

        [Header("Raycast & Snap Settings")]
        [SerializeField] private LayerMask probeLayerMask = ~0;
        [SerializeField] private LayerMask contactLayerMask = ~0;
        [SerializeField] private LayerMask dialLayerMask = 1;
        [SerializeField] private LayerMask obstacleLayerMask = 0;
        [SerializeField] private float fallbackPlaneDepth = 9.5f;
        [SerializeField, Min(0.01f)] private float contactSnapRadius = 0.95f;
        [SerializeField, Min(0f)] private float surfaceClearance = 0.20f;

        [Header("Audio")]
        [SerializeField] private AudioSource probeAudioSource;
        [SerializeField] private AudioClip probeSnapClip;

        private readonly RaycastHit[] _raycastHits = new RaycastHit[8];
        private readonly Collider[] _overlapColliders = new Collider[8];
        private readonly DragSlot[] _slots = new DragSlot[2];

        private bool _interactionLocked;

        /// <summary>
        /// Raised when the learner picks up a probe to start dragging.
        /// </summary>
        public event Action<ProbeId> ProbePickedUp;

        /// <summary>
        /// Raised whenever a probe connects to or disconnects from a <see cref="WireId"/>.
        /// </summary>
        public event Action<ProbeId, WireId> ProbeWireChanged;

        private void Awake()
        {
            if (simulationCamera == null)
            {
                simulationCamera = Camera.main;
            }
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            CancelAllDrags();
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            if (_interactionLocked || simulationCamera == null)
            {
                return;
            }

            var activeTouches = Touch.activeTouches;
            if (activeTouches.Count > 0)
            {
                ProcessTouches(activeTouches);
            }
            else
            {
                ProcessMouseFallback();
            }
        }

        /// <summary>
        /// Locks or unlocks probe dragging (e.g., after assessment submission).
        /// </summary>
        public void SetInteractionLocked(bool locked)
        {
            _interactionLocked = locked;
            if (locked)
            {
                CancelAllDrags();
            }
        }

        /// <summary>
        /// Resets both probes to their resting poses and clears active drags.
        /// </summary>
        public void ResetProbes()
        {
            CancelAllDrags();
            if (redProbe != null)
            {
                redProbe.ReturnToRest();
            }

            if (blackProbe != null)
            {
                blackProbe.ReturnToRest();
            }
        }

        private void ProcessTouches(UnityEngine.InputSystem.Utilities.ReadOnlyArray<Touch> touches)
        {
            for (int i = 0; i < touches.Count; i++)
            {
                Touch touch = touches[i];
                int fingerId = touch.finger.index;

                switch (touch.phase)
                {
                    case UnityEngine.InputSystem.TouchPhase.Began:
                        if (!IsPointerOverUI(touch.touchId))
                        {
                            TryBeginDrag(fingerId, touch.screenPosition);
                        }
                        break;

                    case UnityEngine.InputSystem.TouchPhase.Moved:
                    case UnityEngine.InputSystem.TouchPhase.Stationary:
                        UpdateDrag(fingerId, touch.screenPosition);
                        break;

                    case UnityEngine.InputSystem.TouchPhase.Ended:
                    case UnityEngine.InputSystem.TouchPhase.Canceled:
                        EndDrag(fingerId);
                        break;
                }
            }
        }

        private void ProcessMouseFallback()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            const int mousePointerId = -1;
            Vector2 screenPos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (!IsPointerOverUI(mousePointerId))
                {
                    TryBeginDrag(mousePointerId, screenPos);
                }
            }
            else if (mouse.leftButton.isPressed)
            {
                UpdateDrag(mousePointerId, screenPos);
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                EndDrag(mousePointerId);
            }
        }

        private void TryBeginDrag(int pointerId, Vector2 screenPos)
        {
            if (FindSlotByPointer(pointerId) >= 0)
            {
                return;
            }

            Ray ray = simulationCamera.ScreenPointToRay(screenPos);
            int hitCount = Physics.RaycastNonAlloc(ray, _raycastHits, 30f, probeLayerMask, QueryTriggerInteraction.Collide);
            if (hitCount <= 0)
            {
                TryTapDial(ray);
                return;
            }

            MultimeterProbeView closestProbe = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _raycastHits[i];
                if (hit.distance >= bestDist)
                {
                    continue;
                }

                MultimeterProbeView candidate = hit.collider.GetComponentInParent<MultimeterProbeView>();
                if (candidate != null && !IsProbeAlreadyDragged(candidate))
                {
                    closestProbe = candidate;
                    bestDist = hit.distance;
                }
            }

            if (closestProbe == null)
            {
                return;
            }

            int freeSlot = FindFreeSlot();
            if (freeSlot < 0)
            {
                return;
            }

            _slots[freeSlot] = new DragSlot
            {
                IsActive = true,
                PointerId = pointerId,
                Probe = closestProbe,
                HoveredContact = null
            };

            closestProbe.BeginDrag();
            ProbePickedUp?.Invoke(closestProbe.ProbeId);
            ProbeWireChanged?.Invoke(closestProbe.ProbeId, WireId.None);
            MoveProbeToScreenPosition(ref _slots[freeSlot], screenPos);
        }

        private void TryTapDial(Ray ray)
        {
            int dialHits = Physics.RaycastNonAlloc(ray, _raycastHits, 30f, dialLayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < dialHits; i++)
            {
                if (_raycastHits[i].collider.TryGetComponent(out MultimeterDialView dial))
                {
                    dial.CycleNextMode();
                    return;
                }
            }
        }

        private void UpdateDrag(int pointerId, Vector2 screenPos)
        {
            int slotIndex = FindSlotByPointer(pointerId);
            if (slotIndex < 0)
            {
                return;
            }

            if (_slots[slotIndex].Probe == null)
            {
                ClearSlotHighlight(ref _slots[slotIndex]);
                _slots[slotIndex] = default;
                return;
            }

            MoveProbeToScreenPosition(ref _slots[slotIndex], screenPos);
        }

        private void EndDrag(int pointerId)
        {
            int slotIndex = FindSlotByPointer(pointerId);
            if (slotIndex < 0)
            {
                return;
            }

            MultimeterProbeView probe = _slots[slotIndex].Probe;
            WireContactPoint hovered = _slots[slotIndex].HoveredContact;
            ClearSlotHighlight(ref _slots[slotIndex]);
            _slots[slotIndex] = default;

            if (probe == null)
            {
                return;
            }

            WireContactPoint targetContact = FindNearestContact(probe.TipPosition, probe);
            probe.EndDrag(targetContact);
            if (targetContact != null && probeAudioSource != null && probeSnapClip != null)
            {
                probeAudioSource.PlayOneShot(probeSnapClip);
            }

            WireId wireId = targetContact != null ? targetContact.WireId : WireId.None;
            ProbeWireChanged?.Invoke(probe.ProbeId, wireId);
        }

        private void MoveProbeToScreenPosition(ref DragSlot slot, Vector2 screenPos)
        {
            Ray ray = simulationCamera.ScreenPointToRay(screenPos);

            // Camera-aligned plane at the wire-contact depth eliminates 3D parallax drift.
            Vector3 planePoint = dragPlaneAnchor != null
                ? dragPlaneAnchor.position
                : simulationCamera.transform.position + simulationCamera.transform.forward * fallbackPlaneDepth;

            Plane cameraPlane = new Plane(-simulationCamera.transform.forward, planePoint);
            if (!cameraPlane.Raycast(ray, out float enter) || enter <= 0f)
            {
                return;
            }

            Vector3 worldPoint = ray.GetPoint(enter);

            // Prevent the probe from clipping inside the fan housing or workbench.
            if (obstacleLayerMask.value != 0)
            {
                int obstacleHits = Physics.RaycastNonAlloc(ray, _raycastHits, enter, obstacleLayerMask, QueryTriggerInteraction.Ignore);
                if (obstacleHits > 0)
                {
                    RaycastHit closestObstacle = _raycastHits[0];
                    for (int i = 1; i < obstacleHits; i++)
                    {
                        if (_raycastHits[i].distance < closestObstacle.distance)
                        {
                            closestObstacle = _raycastHits[i];
                        }
                    }

                    worldPoint = closestObstacle.point + closestObstacle.normal * surfaceClearance;
                }
            }

            slot.Probe.SetDragTipWorldPosition(worldPoint);

            // Detect contact based on the actual probe tip position, not mouse hover.
            WireContactPoint nearbyContact = FindNearestContact(slot.Probe.TipPosition, slot.Probe);
            SetSlotHighlight(ref slot, nearbyContact);
        }

        private WireContactPoint FindNearestContact(Vector3 worldPosition, MultimeterProbeView activeProbe)
        {
            int count = Physics.OverlapSphereNonAlloc(
                worldPosition,
                contactSnapRadius,
                _overlapColliders,
                contactLayerMask,
                QueryTriggerInteraction.Collide);

            MultimeterProbeView otherProbe = activeProbe == redProbe ? blackProbe : redProbe;
            WireContactPoint best = null;
            float bestSqrDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapColliders[i];
                if (col == null || !col.TryGetComponent(out WireContactPoint contact))
                {
                    continue;
                }

                // Prevent two probes from snapping into the exact same contact and clipping inside each other.
                if (otherProbe != null && otherProbe.ConnectedContact == contact)
                {
                    continue;
                }

                float sqrDist = (contact.SnapPosition - worldPosition).sqrMagnitude;
                if (sqrDist < bestSqrDist)
                {
                    bestSqrDist = sqrDist;
                    best = contact;
                }
            }

            return best;
        }

        private void CancelAllDrags()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                ClearSlotHighlight(ref _slots[i]);
                if (_slots[i].IsActive && _slots[i].Probe != null)
                {
                    _slots[i].Probe.ReturnToRest();
                }

                _slots[i] = default;
            }
        }

        private static void SetSlotHighlight(ref DragSlot slot, WireContactPoint nextContact)
        {
            if (slot.HoveredContact == nextContact)
            {
                return;
            }

            if (slot.HoveredContact != null)
            {
                slot.HoveredContact.SetHighlighted(false);
            }

            slot.HoveredContact = nextContact;

            if (slot.HoveredContact != null)
            {
                slot.HoveredContact.SetHighlighted(true);
            }
        }

        private static void ClearSlotHighlight(ref DragSlot slot)
        {
            if (slot.HoveredContact != null)
            {
                slot.HoveredContact.SetHighlighted(false);
                slot.HoveredContact = null;
            }
        }

        private int FindSlotByPointer(int pointerId)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsActive && _slots[i].PointerId == pointerId)
                {
                    return i;
                }
            }

            return -1;
        }

        private int FindFreeSlot()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsActive)
                {
                    return i;
                }
            }

            return -1;
        }

        private bool IsProbeAlreadyDragged(MultimeterProbeView probe)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsActive && _slots[i].Probe == probe)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsPointerOverUI(int pointerId)
        {
            EventSystem current = EventSystem.current;
            return current != null && current.IsPointerOverGameObject(pointerId);
        }
    }
}
