using BridgeStone.Simulation.Core;
using UnityEngine;

namespace BridgeStone.Simulation.Runtime
{
    /// <summary>
    /// Marks a motor wire terminal collider, provides the exact snap pose for a multimeter probe tip,
    /// and supports zero-allocation hover highlighting via <see cref="MaterialPropertyBlock"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WireContactPoint : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private WireId wireId = WireId.None;
        [SerializeField] private Transform snapAnchor;
        [SerializeField] private Renderer highlightRenderer;
        [SerializeField] private Color normalColor = new Color(0.85f, 0.55f, 0.25f, 1f);
        [SerializeField] private Color highlightColor = new Color(0.25f, 0.95f, 0.45f, 1f);

        private MaterialPropertyBlock _propertyBlock;
        private bool _isHighlighted;

        /// <summary>Logical wire identifier associated with this contact point.</summary>
        public WireId WireId => wireId;

        /// <summary>World-space position where a connected probe tip should rest.</summary>
        public Vector3 SnapPosition => snapAnchor != null ? snapAnchor.position : transform.position;

        /// <summary>World-space rotation for a connected probe.</summary>
        public Quaternion SnapRotation => snapAnchor != null ? snapAnchor.rotation : transform.rotation;

        private void Reset()
        {
            snapAnchor = transform;
            highlightRenderer = GetComponentInChildren<Renderer>();
        }

        private void Awake()
        {
            if (highlightRenderer == null)
            {
                highlightRenderer = GetComponentInChildren<Renderer>();
            }

            _propertyBlock = new MaterialPropertyBlock();
            ApplyHighlightColor(false);
        }

        /// <summary>
        /// Updates the visual highlight state without allocating a new material instance.
        /// </summary>
        public void SetHighlighted(bool highlighted)
        {
            if (_isHighlighted == highlighted)
            {
                return;
            }

            _isHighlighted = highlighted;
            ApplyHighlightColor(highlighted);
        }

        private void ApplyHighlightColor(bool highlighted)
        {
            if (highlightRenderer == null)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            Color target = highlighted ? highlightColor : normalColor;
            highlightRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(BaseColorId, target);
            _propertyBlock.SetColor(ColorId, target);
            highlightRenderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
