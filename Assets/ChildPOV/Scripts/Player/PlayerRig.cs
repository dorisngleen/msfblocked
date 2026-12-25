using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace ChildPOV
{
    /// <summary>
    /// Wraps the XR Origin so the story can move the player around and keep their eyes at a child's height.
    /// Works with any rig: assign the rig root (XR Origin), its Camera Offset child and the head camera.
    /// Without a headset (pressing Play in the editor) it falls back to a mouse-look desktop camera.
    /// </summary>
    public class PlayerRig : MonoBehaviour
    {
        [Header("Rig parts")]
        [Tooltip("The XR Origin (root of the rig). Moving this moves the player.")]
        public Transform rigRoot;
        [Tooltip("The 'Camera Offset' child of the XR Origin. Its height is adjusted to make the player child-sized.")]
        public Transform cameraOffset;
        [Tooltip("The head camera (Main Camera under Camera Offset).")]
        public Transform head;
        [Tooltip("Right controller / hand. Props the child holds (the plush) attach here.")]
        public Transform rightHand;

        [Header("Child height")]
        [Tooltip("Eye height of a ~6 year old, in metres. Adults are ~1.6.")]
        public float childEyeHeight = 1.1f;
        [Tooltip("Re-measure the player's real head height and shrink them to child height when the scene starts.")]
        public bool calibrateOnStart = true;

        [Header("Desktop testing (no headset)")]
        public bool desktopMouseLook = true;
        public float mouseSensitivity = 0.15f;

        float _yaw, _pitch;

        public bool HeadsetActive => XRSettings.isDeviceActive;

        void Reset()
        {
            rigRoot = transform;
        }

        IEnumerator Start()
        {
            if (!calibrateOnStart) yield break;
            // Give the headset a moment to start tracking before measuring.
            yield return new WaitForSeconds(0.5f);
            CalibrateHeight();
        }

        /// <summary>Change how tall the player is (child in the memory, teenager in the present).</summary>
        public void SetEyeHeight(float metres)
        {
            if (_eyeMove != null) { StopCoroutine(_eyeMove); _eyeMove = null; }
            childEyeHeight = metres;
            CalibrateHeight();
        }

        /// <summary>Smoothly change eye height (kneeling down, standing back up).</summary>
        public void SetEyeHeight(float metres, float seconds)
        {
            if (seconds <= 0f || Mathf.Abs(metres - childEyeHeight) < 0.01f) { SetEyeHeight(metres); return; }
            if (_eyeMove != null) StopCoroutine(_eyeMove);
            _eyeMove = StartCoroutine(MoveEye(metres, seconds));
        }

        Coroutine _eyeMove;
        IEnumerator MoveEye(float to, float seconds)
        {
            float from = childEyeHeight, t = 0;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / seconds);
                childEyeHeight = Mathf.Lerp(from, to, t * t * (3f - 2f * t));
                CalibrateHeight();
                yield return null;
            }
            _eyeMove = null;
        }

        /// <summary>Shifts the Camera Offset so the player's eyes sit at childEyeHeight, whatever their real height.</summary>
        public void CalibrateHeight()
        {
            if (cameraOffset == null || head == null) return;
            float realHeadHeight = HeadsetActive ? head.localPosition.y : 0f;
            var p = cameraOffset.localPosition;
            p.y = childEyeHeight - realHeadHeight;
            cameraOffset.localPosition = p;
        }

        void Update()
        {
            if (HeadsetActive || !desktopMouseLook || head == null) return;
            var mouse = Mouse.current;
            if (mouse == null) return;
            // Hold right mouse button to look around in the editor.
            if (mouse.rightButton.isPressed)
            {
                Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
                _yaw += d.x;
                _pitch = Mathf.Clamp(_pitch - d.y, -85f, 85f);
                head.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }
        }

        /// <summary>Instantly places the player's head over the anchor, facing the anchor's forward.</summary>
        public void TeleportTo(Transform anchor)
        {
            if (anchor == null || rigRoot == null || head == null) return;

            // Rotate the rig around the head so the head faces the anchor's yaw.
            float headYaw = Vector3.SignedAngle(Vector3.forward, Flat(head.forward), Vector3.up);
            float targetYaw = anchor.eulerAngles.y;
            rigRoot.RotateAround(head.position, Vector3.up, Mathf.DeltaAngle(headYaw, targetYaw));

            // Then shift it so the head is above the anchor (keep the rig on the anchor's floor height).
            Vector3 headOffset = head.position - rigRoot.position;
            headOffset.y = 0f;
            rigRoot.position = new Vector3(anchor.position.x, anchor.position.y, anchor.position.z) - headOffset;

            // Keyboard view: look straight ahead (level) after a teleport, never at the ceiling or floor.
            if (!HeadsetActive) { _pitch = 0f; head.localRotation = Quaternion.Euler(_pitch, _yaw, 0f); }
        }

        /// <summary>Instantly turn the player to face a point, looking level (used when a beat starts).</summary>
        public void FaceNow(Vector3 worldPoint)
        {
            if (head == null || rigRoot == null) return;
            Vector3 d = worldPoint - head.position; d.y = 0;
            if (d.sqrMagnitude < 1e-4f) return;
            float headYaw = Vector3.SignedAngle(Vector3.forward, Flat(head.forward), Vector3.up);
            float targetYaw = Vector3.SignedAngle(Vector3.forward, d, Vector3.up);
            rigRoot.RotateAround(head.position, Vector3.up, Mathf.DeltaAngle(headYaw, targetYaw));
            if (!HeadsetActive) { _pitch = 0f; head.localRotation = Quaternion.Euler(_pitch, _yaw, 0f); }
        }

        /// <summary>Moves the player through the points at a fixed speed (used when Daddy drags the child along).</summary>
        public IEnumerator GlideAlong(IList<Transform> path, float speed, bool faceDirection = false)
        {
            if (path == null || rigRoot == null || head == null) yield break;
            foreach (var point in path)
            {
                if (point == null) continue;
                while (true)
                {
                    Vector3 headFlat = head.position; headFlat.y = 0;
                    Vector3 target = point.position; target.y = 0;
                    Vector3 to = target - headFlat;
                    float step = speed * Time.deltaTime;
                    if (to.magnitude <= step) { rigRoot.position += to; break; }
                    Vector3 move = to.normalized * step;
                    rigRoot.position += move;
                    if (faceDirection) LookTowards(head.position + to.normalized * 3f + Vector3.down * 0.3f);
                    yield return null;
                }
            }
        }

        /// <summary>
        /// Keyboard view only: smoothly turns the camera towards a point (e.g. Daddy while he pulls you).
        /// Never turns a VR player's view for them, which causes motion sickness.
        /// </summary>
        bool _spinning;
        /// <summary>Desktop: turns the view to the right (clockwise) until it faces worldPoint, however far round that is.</summary>
        public System.Collections.IEnumerator TurnClockwiseTo(Vector3 worldPoint, float degreesPerSecond = 220f)
        {
            if (HeadsetActive || head == null || rigRoot == null) yield break;
            _spinning = true;
            float turned = 0f;
            while (turned < 360f)
            {
                Vector3 local = Quaternion.Inverse(rigRoot.rotation) * (worldPoint - head.position);
                float targetYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                float left = Mathf.Repeat(targetYaw - _yaw, 360f);        // how far still to go, turning right
                if (left < 3f || left > 357f) break;
                float k = Mathf.Clamp01(left / 40f);                        // ease in at the end
                float step = Mathf.Min(left, degreesPerSecond * Mathf.Max(0.25f, k) * Time.deltaTime);
                _yaw += step; turned += step;
                float targetPitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                _pitch = Mathf.Clamp(Mathf.LerpAngle(_pitch, targetPitch, 1f - Mathf.Exp(-4f * Time.deltaTime)), -60f, 60f);
                head.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
                yield return null;
            }
            _spinning = false;
        }

        public void LookTowards(Vector3 worldPoint, float sharpness = 2.5f)
        {
            if (HeadsetActive || head == null || rigRoot == null) return;
            if (_spinning) return;
            Vector3 d = worldPoint - head.position;
            if (d.sqrMagnitude < 1e-4f) return;
            // The camera's rotation is local to the rig, so take the rig's own turn off the world direction.
            Vector3 local = Quaternion.Inverse(rigRoot.rotation) * d;
            float targetYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
            float k = 1f - Mathf.Exp(-sharpness * Time.deltaTime);
            _yaw = Mathf.LerpAngle(_yaw, targetYaw, k);
            _pitch = Mathf.Clamp(Mathf.LerpAngle(_pitch, targetPitch, k), -60f, 60f);
            head.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        /// <summary>How far the player is looking down: 1 = straight down, 0 = level.</summary>
        public float LookDownAmount => head == null ? 0f : Mathf.Clamp01(-head.forward.y);

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; }
    }
}
