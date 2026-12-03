using UnityEngine;
using UnityEngine.InputSystem;

namespace TowerDefense.Gameplay
{
    /// <summary>
    /// Auto-fits the entire wide map to any screen aspect ratio (zero cropping, zero PixelPerfect warning),
    /// while supporting smooth scroll-wheel zoom, right/middle-drag or WASD panning, and Home to reset.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class TDCameraController : MonoBehaviour
    {
        public float minOrthoSize = 7.5f;
        public float maxOrthoSize = 16f;
        public float defaultOrthoSize = 14.5f;
        public float zoomSpeed = 1.6f;
        public float keyPanSpeed = 16f;
        public Vector2 mapHalfBounds = new Vector2(22f, 12f);
        public bool autoFitFullMapOnStart = true;

        private Camera cam;
        private bool isDragging;
        private Vector3 dragOriginWorld;
        private float lastAspect;
        private float computedFitSize;
        private float prevPinchDist;
        private Vector2 prevTwoFingerMid;
        private bool wasPinching;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            RecalculateFit(true);
        }

        private void RecalculateFit(bool snapToFit)
        {
            if (cam == null) return;
            float aspect = Mathf.Max(0.5f, cam.aspect);
            lastAspect = aspect;

            // Reserve space at top for the 64px HUD bar so the top row of tiles is NEVER covered!
            float hudFrac = Mathf.Clamp((68f * TDLoc.GetHudScale()) / Mathf.Max(200f, Screen.height), 0.06f, 0.20f);
            float fitByHeight = (mapHalfBounds.y + 0.5f) / Mathf.Max(0.70f, 1f - hudFrac);
            float fitByWidth = (mapHalfBounds.x + 0.4f) / aspect;
            computedFitSize = Mathf.Max(fitByHeight, fitByWidth);

            // Shift camera slightly UP (+Y) so the map moves DOWN below the top HUD bar
            float topOffsetY = computedFitSize * hudFrac;

            maxOrthoSize = Mathf.Max(minOrthoSize + 1f, computedFitSize);
            if (snapToFit && autoFitFullMapOnStart)
            {
                cam.orthographicSize = computedFitSize;
                transform.position = new Vector3(0f, topOffsetY, transform.position.z);
            }
            else
            {
                cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minOrthoSize, maxOrthoSize);
            }
        }

        private void Update()
        {
            if (cam == null) return;

            if (Mathf.Abs(cam.aspect - lastAspect) > 0.01f)
            {
                bool wasAtFullFit = Mathf.Abs(cam.orthographicSize - computedFitSize) < 0.25f;
                RecalculateFit(wasAtFullFit);
            }

            if (TDArBridge.Active) return; // AR: the player moves the phone instead of panning the camera

            float dt = Time.unscaledDeltaTime;
            var touch = Touchscreen.current;
            var mouse = Mouse.current;
            var kb = Keyboard.current;

            // Android / Mobile: 2-finger pinch zoom & 2-finger pan
            if (touch != null)
            {
                Vector2 p0 = Vector2.zero, p1 = Vector2.zero;
                int pressedCount = 0;
                foreach (var t in touch.touches)
                {
                    if (!t.press.isPressed) continue;
                    if (pressedCount == 0) p0 = t.position.ReadValue();
                    else if (pressedCount == 1) p1 = t.position.ReadValue();
                    pressedCount++;
                    if (pressedCount >= 2) break;
                }

                if (pressedCount >= 2)
                {
                    float dist = Vector2.Distance(p0, p1);
                    Vector2 mid = (p0 + p1) * 0.5f;
                    if (wasPinching && dist > 1f)
                    {
                        float deltaPinch = prevPinchDist - dist;
                        cam.orthographicSize = Mathf.Clamp(cam.orthographicSize + deltaPinch * 0.02f, minOrthoSize, maxOrthoSize);

                        Vector3 prevW = cam.ScreenToWorldPoint(new Vector3(prevTwoFingerMid.x, prevTwoFingerMid.y, -cam.transform.position.z));
                        Vector3 curW = cam.ScreenToWorldPoint(new Vector3(mid.x, mid.y, -cam.transform.position.z));
                        Vector3 diff = prevW - curW;
                        transform.position += new Vector3(diff.x, diff.y, 0f);
                    }
                    prevPinchDist = dist;
                    prevTwoFingerMid = mid;
                    wasPinching = true;
                }
                else
                {
                    wasPinching = false;
                }
            }

            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    float delta = -Mathf.Sign(scroll) * zoomSpeed;
                    cam.orthographicSize = Mathf.Clamp(cam.orthographicSize + delta, minOrthoSize, maxOrthoSize);
                }

                bool dragPressed = mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame;
                bool dragHeld = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
                if (dragPressed)
                {
                    isDragging = true;
                    Vector2 sp = mouse.position.ReadValue();
                    dragOriginWorld = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, -cam.transform.position.z));
                }
                else if (!dragHeld)
                {
                    isDragging = false;
                }

                if (isDragging)
                {
                    Vector2 sp = mouse.position.ReadValue();
                    Vector3 curWorld = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, -cam.transform.position.z));
                    Vector3 diff = dragOriginWorld - curWorld;
                    transform.position += new Vector3(diff.x, diff.y, 0f);
                }
            }

            if (kb != null)
            {
                Vector2 move = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (move.sqrMagnitude > 0.01f)
                {
                    transform.position += (Vector3)(move.normalized * (keyPanSpeed * dt));
                }

                if (kb.homeKey.wasPressedThisFrame)
                {
                    RecalculateFit(true);
                }
            }

            ClampToBounds();
        }

        private void ClampToBounds()
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float hudFrac = Mathf.Clamp((68f * TDLoc.GetHudScale()) / Mathf.Max(200f, Screen.height), 0.06f, 0.20f);
            float topOffsetY = halfH * hudFrac;

            float maxX = Mathf.Max(0f, mapHalfBounds.x - halfW);
            float minY = -Mathf.Max(0f, mapHalfBounds.y - halfH);
            float maxY = Mathf.Max(topOffsetY, mapHalfBounds.y + topOffsetY * 2f - halfH);

            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, -maxX, maxX);
            p.y = Mathf.Clamp(p.y, minY, maxY);
            transform.position = p;
        }
    }
}
