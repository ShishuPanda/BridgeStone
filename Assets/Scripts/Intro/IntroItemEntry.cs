using System;
using UnityEngine;

namespace BridgeStone.Simulation.Intro
{
    /// <summary>
    /// Designer-configurable metadata and inspection pose for a single equipment item
    /// shown during the pre-simulation product introduction.
    /// </summary>
    [Serializable]
    public sealed class IntroItemEntry
    {
        [SerializeField] private string itemTitle;
        [SerializeField] private string categoryBadge;
        [SerializeField, TextArea(3, 6)] private string description;
        [SerializeField] private Transform targetTransform;
        [SerializeField] private Vector3 inspectOffsetFromCamera = new Vector3(-1.35f, -0.15f, 4.5f);
        [SerializeField] private Vector3 inspectInitialEuler = new Vector3(12f, 20f, 0f);
        [SerializeField, Min(0.1f)] private float inspectScaleMultiplier = 1f;
        [SerializeField] private AudioClip voiceClip;

        /// <summary>Display title of the equipment.</summary>
        public string ItemTitle => itemTitle;

        /// <summary>Short category or step badge text.</summary>
        public string CategoryBadge => categoryBadge;

        /// <summary>Vocational description shown on the glassmorphic info card.</summary>
        public string Description => description;

        /// <summary>Scene transform of the 3D object to lift and inspect.</summary>
        public Transform TargetTransform => targetTransform;

        /// <summary>Offset in camera local space where the object floats during inspection.</summary>
        public Vector3 InspectOffsetFromCamera => inspectOffsetFromCamera;

        /// <summary>Initial Euler angles when presented to the learner.</summary>
        public Vector3 InspectInitialEuler => inspectInitialEuler;

        /// <summary>Uniform scale multiplier applied during inspection so large/small items frame cleanly.</summary>
        public float InspectScaleMultiplier => inspectScaleMultiplier;

        /// <summary>Optional narration audio clip recited while inspecting this item.</summary>
        public AudioClip VoiceClip => voiceClip;

        /// <summary>Updates the saved inspection pose fields (used by Inspector pose capture).</summary>
        public void SetInspectPose(Vector3 offsetFromCamera, Vector3 initialEuler, float scaleMultiplier)
        {
            inspectOffsetFromCamera = offsetFromCamera;
            inspectInitialEuler = initialEuler;
            inspectScaleMultiplier = Mathf.Max(0.05f, scaleMultiplier);
        }
    }
}
