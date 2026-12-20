using UnityEngine;

namespace BridgeStone.Simulation.Runtime
{
    /// <summary>
    /// Renders a flexible quadratic Bezier cable between a multimeter port and its probe.
    /// Pre-allocates its point buffer and skips updates when endpoints are stationary.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class ProbeCableRenderer : MonoBehaviour
    {
        [SerializeField] private Transform portAnchor;
        [SerializeField] private Transform probeAnchor;
        [SerializeField, Range(4, 32)] private int segments = 16;
        [SerializeField] private float sagAmount = 0.08f;

        private LineRenderer _lineRenderer;
        private Vector3[] _points;
        private Vector3 _lastPortPos;
        private Vector3 _lastProbePos;
        private bool _initialized;

        private void Awake()
        {
            _lineRenderer = GetComponent<LineRenderer>();
            int count = segments + 1;
            _points = new Vector3[count];
            _lineRenderer.positionCount = count;
            _lineRenderer.useWorldSpace = true;
        }

        private void LateUpdate()
        {
            if (portAnchor == null || probeAnchor == null)
            {
                return;
            }

            Vector3 p0 = portAnchor.position;
            Vector3 p2 = probeAnchor.position;

            if (_initialized &&
                (p0 - _lastPortPos).sqrMagnitude < 1e-6f &&
                (p2 - _lastProbePos).sqrMagnitude < 1e-6f)
            {
                return;
            }

            _lastPortPos = p0;
            _lastProbePos = p2;
            _initialized = true;

            Vector3 mid = (p0 + p2) * 0.5f;
            mid.y -= sagAmount;

            float invSegments = 1f / segments;
            for (int i = 0; i <= segments; i++)
            {
                float t = i * invSegments;
                float u = 1f - t;
                _points[i] = (u * u) * p0 + (2f * u * t) * mid + (t * t) * p2;
            }

            _lineRenderer.SetPositions(_points);
        }
    }
}
