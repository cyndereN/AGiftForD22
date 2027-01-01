using UnityEngine;
using UnityEngine.InputSystem;

namespace D22
{
    // Scans have no collision mesh. Preserve the web prototype's bounded free camera.
    public sealed class D22ScanWalk : MonoBehaviour
    {
        public Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 20);
        public float speed = 1.2f;
        private float yaw = 180, pitch;

        // Keep the scan's optical centre to avoid exposing holes behind the crowd.
        public void FrameAudience(int seat)
        {
            if (seat != 0 && seat != 1) return;
            var camera = GetComponent<Camera>();
            bool front = seat == 0;
            float vertical = front ? 27f : 44f;
            float horizontal = Camera.VerticalToHorizontalFieldOfView(vertical, 16f / 9f);
            camera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(horizontal, Mathf.Max(16f / 9f, camera.aspect));
            pitch = front ? -9.5f : -5.5f;
            transform.localRotation = Quaternion.Euler(pitch, yaw, 0);
        }

        void Update()
        {
            if (D22GameFlow.InputBlocked)
            {
                D22Look.Unlock();
                return;
            }
            var k = Keyboard.current;
            if (k == null) return;
            D22Feel.Release(transform);
            D22Look.ApplyFree(transform, ref yaw, ref pitch, D22GameFlow.UiBlocksLook);
            D22Feel.NotePose(transform);
            Vector3 input = new Vector3((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), 0, (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            if (input.sqrMagnitude > .0001f) D22GameFlow.Instance?.NoteWalk();
            var next = transform.position + transform.TransformDirection(Vector3.ClampMagnitude(input, 1)) * speed * 1.45f * Time.deltaTime;
            transform.position = bounds.ClosestPoint(next);
        }
    }
}
