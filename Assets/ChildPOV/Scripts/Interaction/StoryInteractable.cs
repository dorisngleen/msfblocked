using UnityEngine;
using UnityEngine.Events;

namespace ChildPOV
{
    /// <summary>
    /// Something the player can use: look at it (keyboard) or point at it (VR) and press E / the trigger.
    /// Needs a collider. A beat set to "Player Interacts" waits until this has been used.
    /// </summary>
    public class StoryInteractable : MonoBehaviour
    {
        [Tooltip("Shown on screen when the player looks at it, e.g. 'Pick up the old shoes'.")]
        public string prompt = "Interact";
        [Tooltip("Pick it up into the player's hand (needs a StoryProp on the same object).")]
        public bool holdWhenUsed = false;
        [Tooltip("Can be used more than once.")]
        public bool reusable = false;
        public float maxDistance = 2.2f;
        public UnityEvent onInteract = new UnityEvent();

        public bool WasUsed { get; private set; }
        public bool CanUse => isActiveAndEnabled && (reusable || !WasUsed);

        /// <summary>Lets it be used again (the story calls this when a beat starts).</summary>
        public void ResetUse() => WasUsed = false;

        public void Interact()
        {
            if (!CanUse) return;
            WasUsed = true;
            if (holdWhenUsed && TryGetComponent<StoryProp>(out var prop)) prop.Hold();
            onInteract.Invoke();
        }
    }
}
