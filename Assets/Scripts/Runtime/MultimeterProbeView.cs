using BridgeStone.Simulation.Core;
using UnityEngine;

namespace BridgeStone.Simulation.Runtime
{
    /// <summary>
    /// Presentation controller for a single draggable multimeter probe.
    /// Smoothly interpolates toward its target pose without per-frame allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MultimeterProbeView : MonoBehaviour
    {
        [SerializeField] private ProbeId probeId = ProbeId.Red;
        [SerializeField] private Transform tipTransform;
        [SerializeField] private Transform cableAnchor;
        [SerializeField, Min(1f)] private float followSharpness = 18f;
        [SerializeField] private Vector3 dragRotationEuler = new Vector3(35f, 0f, 0f);

        private Vector3 _targetPosition;
        private Quaternion _targetRotation;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private Vector3 _tipOffsetLocal;
        private bool _isDragging;

        /// <summary>Identifier of this probe (Red or Black).</summary>
        public ProbeId ProbeId => probeId;

        /// <summary>World position of the metallic probe tip.</summary>
        public Vector3 TipPosition => tipTransform != null ? tipTransform.position : transform.position;

        /// <summary>Anchor transform where the flexible multimeter cable attaches.</summary>
        public Transform CableAnchor => cableAnchor != null ? cableAnchor : transform;

        /// <summary>True while actively held by a finger or pointer.</summary>
        public bool IsDragging => _isDragging;

        /// <summary>Currently connected contact point, if any.</summary>
        public WireContactPoint ConnectedContact { get; private set; }

        private void Awake()
        {
            if (tipTransform != null)
            {
                _tipOffsetLocal = transform.InverseTransformPoint(tipTransform.position);
            }

            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _targetPosition = _initialPosition;
            _targetRotation = _initialRotation;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                return;
            }

            float alpha = 1f - Mathf.Exp(-followSharpness * dt);
            transform.position = Vector3.Lerp(transform.position, _targetPosition, alpha);
            transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, alpha);
        }

        /// <summary>
        /// Begins a drag interaction on this probe.
        /// </summary>
        public void BeginDrag()
        {
            _isDragging = true;
            ConnectedContact = null;
            _targetRotation = Quaternion.Euler(dragRotationEuler);
        }

        /// <summary>
        /// Updates the desired world position of the probe tip while dragging.
        /// </summary>
        public void SetDragTipWorldPosition(Vector3 tipWorldPosition)
        {
            if (float.IsNaN(tipWorldPosition.x) || float.IsNaN(tipWorldPosition.y) || float.IsNaN(tipWorldPosition.z))
            {
                return;
            }

            _targetRotation = Quaternion.Euler(dragRotationEuler);
            Vector3 rotatedOffset = _targetRotation * _tipOffsetLocal;
            _targetPosition = tipWorldPosition - rotatedOffset;
        }

        /// <summary>
        /// Ends the drag and either snaps to <paramref name="contact"/> or returns to rest.
        /// </summary>
        public void EndDrag(WireContactPoint contact)
        {
            _isDragging = false;
            ConnectedContact = contact;

            if (contact != null)
            {
                _targetRotation = contact.SnapRotation;
                Vector3 rotatedOffset = _targetRotation * _tipOffsetLocal;
                _targetPosition = contact.SnapPosition - rotatedOffset;
            }
            else
            {
                ReturnToRest();
            }
        }

        /// <summary>
        /// Moves the probe back to its placed resting pose on the workbench.
        /// </summary>
        public void ReturnToRest()
        {
            _isDragging = false;
            ConnectedContact = null;
            _targetPosition = _initialPosition;
            _targetRotation = _initialRotation;
        }
    }
}
