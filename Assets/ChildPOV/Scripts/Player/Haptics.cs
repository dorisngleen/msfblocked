using System.Collections;
using UnityEngine;
using UnityEngine.XR;

namespace ChildPOV
{
    public enum HandSide { Left, Right, Both }

    /// <summary>Controller rumble. Used for Daddy gripping the child's arm.</summary>
    public static class Haptics
    {
        public static void Pulse(HandSide side, float amplitude, float seconds)
        {
            if (side == HandSide.Left || side == HandSide.Both) Send(XRNode.LeftHand, amplitude, seconds);
            if (side == HandSide.Right || side == HandSide.Both) Send(XRNode.RightHand, amplitude, seconds);
        }

        static void Send(XRNode node, float amplitude, float seconds)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.isValid && device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                device.SendHapticImpulse(0, Mathf.Clamp01(amplitude), seconds);
        }

        /// <summary>Uneven tugging rumble for a set time.</summary>
        public static IEnumerator Tugging(HandSide side, float amplitude, float totalSeconds)
        {
            float t = 0f;
            while (t < totalSeconds)
            {
                float burst = Random.Range(0.08f, 0.2f);
                Pulse(side, amplitude * Random.Range(0.6f, 1f), burst);
                float wait = burst + Random.Range(0.05f, 0.35f);
                t += wait;
                yield return new WaitForSeconds(wait);
            }
        }
    }
}
