using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace TowerDefense.Gameplay
{
    /// <summary>
    /// AR table mode. The 2D game camera renders into a RenderTexture that is shown on a board
    /// placed on a real table (AR Foundation plane detection + tap to place). Taps on the board are
    /// converted back into game coordinates by TDArBridge, so the normal gameplay code keeps working.
    /// The rig survives scene loads, so the board stays on the table from stage to stage.
    /// </summary>
    public class TDArMode : MonoBehaviour
    {
        public const int BoardLayer = 31;
        const float BoardWidthMeters = 0.8f;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt("TD_ArMode", 0) == 1;
            set { PlayerPrefs.SetInt("TD_ArMode", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static TDArMode Instance { get; private set; }
        public bool Placed { get; private set; }
        public Camera ArCamera { get; private set; }
        public Camera GameCamera { get; private set; }
        public Transform Board { get; private set; }
        public RenderTexture Texture { get; private set; }
        public static bool ArSupported => ARSession.state >= ARSessionState.Ready;

        GameObject sessionGo, originGo;
        ARRaycastManager raycaster;
        ARPlaneManager planes;
        static readonly List<ARRaycastHit> hits = new();

        /// <summary>Called by TDGameManager when a stage starts.</summary>
        public static void EnsureForStage(Camera gameCam)
        {
            if (!Enabled || gameCam == null) return;
            if (Instance == null)
            {
                var go = new GameObject("TD_AR_Mode");
                DontDestroyOnLoad(go);
                Instance = go.AddComponent<TDArMode>();
                Instance.BuildRig();
            }
            Instance.AttachGameCamera(gameCam);
        }

        public static void Shutdown()
        {
            if (Instance == null) return;
            if (Instance.GameCamera != null) Instance.GameCamera.targetTexture = null;
            Destroy(Instance.gameObject);
            Instance = null;
            Time.timeScale = 1f;
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            // Hide the AR view outside of stages (main menu); the stage calls EnsureForStage again.
            bool stage = FindAnyObjectByType<TDGameManager>() != null;
            SetRigActive(stage && Enabled);
            if (!Enabled) Shutdown();
        }

        void SetRigActive(bool on)
        {
            if (sessionGo) sessionGo.SetActive(on);
            if (originGo) originGo.SetActive(on);
        }

        void BuildRig()
        {
            sessionGo = new GameObject("AR Session");
            sessionGo.transform.SetParent(transform);
            sessionGo.AddComponent<ARSession>();
            sessionGo.AddComponent<ARInputManager>();

            originGo = new GameObject("XR Origin");
            originGo.transform.SetParent(transform);
            var origin = originGo.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform, false);
            var camGo = new GameObject("AR Camera"); // NOT tagged MainCamera: Camera.main stays the game camera
            camGo.transform.SetParent(offset.transform, false);
            ArCamera = camGo.AddComponent<Camera>();
            ArCamera.clearFlags = CameraClearFlags.SolidColor;
            ArCamera.backgroundColor = Color.black;
            ArCamera.nearClipPlane = 0.01f;
            ArCamera.farClipPlane = 30f;
            ArCamera.cullingMask = 1 << BoardLayer;
            ArCamera.depth = -10;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            var idx = Resources.Load<TextAsset>("AR/ar_renderer_index");
            if (idx != null && int.TryParse(idx.text.Trim(), out int rendererIndex)) camData.SetRenderer(rendererIndex);
            camGo.AddComponent<ARCameraManager>();
            camGo.AddComponent<ARCameraBackground>();
            var tpd = camGo.AddComponent<TrackedPoseDriver>();
            tpd.positionInput = new InputActionProperty(new InputAction("Pos", binding: "<HandheldARInputDevice>/devicePosition"));
            tpd.rotationInput = new InputActionProperty(new InputAction("Rot", binding: "<HandheldARInputDevice>/deviceRotation"));
            origin.Camera = ArCamera;
            origin.CameraFloorOffsetObject = offset;

            planes = originGo.AddComponent<ARPlaneManager>();
            planes.planePrefab = Resources.Load<GameObject>("AR/ARPlane");
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            raycaster = originGo.AddComponent<ARRaycastManager>();

            Texture = new RenderTexture(1280, 720, 24) { name = "TD_AR_Board" };

            Board = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            Board.name = "AR Board";
            Board.SetParent(transform);
            Destroy(Board.GetComponent<Collider>());
            Board.gameObject.layer = BoardLayer;
            var mat = new Material(Resources.Load<Material>("AR/BoardMat")) { mainTexture = Texture };
            mat.SetTexture("_BaseMap", Texture);
            Board.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Board.localScale = new Vector3(BoardWidthMeters, BoardWidthMeters * 9f / 16f, 1f);
            Board.gameObject.SetActive(false);
        }

        void AttachGameCamera(Camera gameCam)
        {
            GameCamera = gameCam;
            gameCam.targetTexture = Texture;
            gameCam.cullingMask &= ~(1 << BoardLayer);
            SetRigActive(true);
            if (!Placed) Time.timeScale = 0f; // wait until the board is on the table
            if (!CameraAllowed) UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera);
        }

        void Update()
        {
            if (GameCamera == null) return;
            if (Placed) { HandleGestures(); return; }
            Time.timeScale = 0f; // the stage's own Start() resets time scale; hold the game until the board is placed
            var ts = Touchscreen.current;
            if (ts == null || !ts.primaryTouch.press.wasPressedThisFrame) return;
            var pos = ts.primaryTouch.position.ReadValue();
            if (pos.y < Screen.height * 0.25f) return; // bottom panel buttons
            if (raycaster.Raycast(pos, hits, TrackableType.PlaneWithinPolygon))
                PlaceAt(hits[0].pose.position, planes.GetPlane(hits[0].trackableId));
        }

        // Two fingers: twist to rotate the board, pinch to resize it.
        float gestureAngle, gestureDist;
        bool gestureActive;
        public static bool GestureInProgress => Instance != null && Instance.gestureActive;

        void HandleGestures()
        {
            var ts = Touchscreen.current;
            if (ts == null) return;
            var down = new List<Vector2>(2);
            foreach (var t in ts.touches)
                if (t.press.isPressed) { down.Add(t.position.ReadValue()); if (down.Count == 2) break; }
            if (down.Count < 2) { gestureActive = false; return; }

            Vector2 d = down[1] - down[0];
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, dist = d.magnitude;
            if (!gestureActive) { gestureActive = true; gestureAngle = angle; gestureDist = dist; return; }

            // Screen twist counter-clockwise turns the board counter-clockwise seen from above.
            Board.Rotate(Vector3.up, -Mathf.DeltaAngle(gestureAngle, angle), Space.World);
            if (gestureDist > 1f) SetBoardWidth(Board.localScale.x * dist / gestureDist);
            gestureAngle = angle; gestureDist = dist;
        }

        void SetBoardWidth(float w)
        {
            w = Mathf.Clamp(w, 0.25f, 2.5f);
            Board.localScale = new Vector3(w, w * 9f / 16f, 1f);
        }

        /// <summary>
        /// Fits a rectangle to the detected table outline (smallest-area box over 0-90 degrees).
        /// Gives the table's centre, its two edge directions (world) and their lengths.
        /// </summary>
        static bool FitTable(ARPlane plane, out Vector3 center, out Vector3 axisA, out float lenA, out Vector3 axisB, out float lenB)
        {
            center = axisA = axisB = Vector3.zero; lenA = lenB = 0f;
            if (plane == null) return false;
            var pts = plane.boundary;
            if (!pts.IsCreated || pts.Length < 3) return false;
            float bestArea = float.MaxValue, bestDeg = 0f, bMinX = 0, bMaxX = 0, bMinY = 0, bMaxY = 0;
            for (int deg = 0; deg < 90; deg++)
            {
                float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                for (int i = 0; i < pts.Length; i++)
                {
                    var p = pts[i];
                    float x = p.x * c + p.y * s, y = -p.x * s + p.y * c;
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                }
                float area = (maxX - minX) * (maxY - minY);
                if (area < bestArea) { bestArea = area; bestDeg = deg; bMinX = minX; bMaxX = maxX; bMinY = minY; bMaxY = maxY; }
            }
            float br = bestDeg * Mathf.Deg2Rad, bc = Mathf.Cos(br), bs = Mathf.Sin(br);
            // Boundary points are in the plane's local XZ plane (x, z) -> (x, y) here.
            Vector2 ax = new Vector2(bc, bs), ay = new Vector2(-bs, bc);
            Vector2 mid = ax * ((bMinX + bMaxX) * 0.5f) + ay * ((bMinY + bMaxY) * 0.5f);
            var t = plane.transform;
            center = t.TransformPoint(new Vector3(mid.x, 0f, mid.y));
            axisA = Vector3.ProjectOnPlane(t.TransformDirection(new Vector3(ax.x, 0f, ax.y)), Vector3.up).normalized;
            axisB = Vector3.ProjectOnPlane(t.TransformDirection(new Vector3(ay.x, 0f, ay.y)), Vector3.up).normalized;
            lenA = bMaxX - bMinX; lenB = bMaxY - bMinY;
            return lenA > 0.05f && lenB > 0.05f;
        }

        public void PlaceAt(Vector3 position, ARPlane plane = null)
        {
            var toCam = Vector3.ProjectOnPlane(ArCamera.transform.position - position, Vector3.up);
            if (toCam.sqrMagnitude < 1e-4f) toCam = Vector3.back;
            toCam.Normalize();
            float width = BoardWidthMeters;

            if (FitTable(plane, out var center, out var axisA, out float lenA, out var axisB, out float lenB))
            {
                // Snap to the table edge that faces the player, and fill most of the table.
                Vector3 facing; float depth, across;
                if (Mathf.Abs(Vector3.Dot(axisA, toCam)) >= Mathf.Abs(Vector3.Dot(axisB, toCam)))
                { facing = axisA * Mathf.Sign(Vector3.Dot(axisA, toCam)); depth = lenA; across = lenB; }
                else
                { facing = axisB * Mathf.Sign(Vector3.Dot(axisB, toCam)); depth = lenB; across = lenA; }
                toCam = facing;
                width = Mathf.Min(across * 0.9f, depth * 0.9f * 16f / 9f);
                position = center;
            }

            Board.position = position + Vector3.up * 0.005f;
            // Lie flat; the bottom edge of the map faces the player.
            Board.rotation = Quaternion.LookRotation(Vector3.down, -toCam);
            SetBoardWidth(Mathf.Max(width, 0.4f));
            Board.gameObject.SetActive(true);
            Placed = true;
            planes.enabled = false;
            foreach (var p in planes.trackables) p.gameObject.SetActive(false);
            Time.timeScale = 1f;
        }

        /// <summary>Without AR support (Editor / old phones): float the board in front of the camera.</summary>
        public void PlaceInFrontOfCamera()
        {
            ArCamera.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            var fwd = Vector3.ProjectOnPlane(ArCamera.transform.forward, Vector3.up).normalized;
            PlaceAt(ArCamera.transform.position + fwd * 0.55f + Vector3.down * 0.55f);
        }

        static bool CameraAllowed =>
            Application.platform != RuntimePlatform.Android ||
            UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera);

        /// <summary>Why AR is not ready, in words the player can act on.</summary>
        static string StatusText()
        {
            if (Application.isEditor)
                return TDLoc.T("Đang chạy trong Editor: không có AR thật.", "Running in the Editor: no real AR.");
            if (!CameraAllowed)
                return TDLoc.T("Game chưa được cấp quyền Camera. Vào Cài đặt > Ứng dụng > TowerDefense > Quyền > Camera, rồi bấm Thử lại AR.",
                    "Camera permission is off. Allow it in Settings > Apps > Permissions, then tap Retry AR.");
            switch (ARSession.state)
            {
                case ARSessionState.None:
                case ARSessionState.CheckingAvailability:
                case ARSessionState.Installing:
                case ARSessionState.SessionInitializing:
                    return TDLoc.T($"Đang khởi động AR... ({ARSession.state})", $"Starting AR... ({ARSession.state})");
                case ARSessionState.NeedsInstall:
                    return TDLoc.T("Cần cài/cập nhật \"Google Play Services for AR\" trên CH Play, rồi bấm Thử lại AR.",
                        "Install/update \"Google Play Services for AR\" from Play Store, then tap Retry AR.");
                default:
                    return TDLoc.T($"Máy không hỗ trợ AR ({ARSession.state}).", $"AR not available on this device ({ARSession.state}).");
            }
        }

        void RetrySession()
        {
            if (!CameraAllowed) UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera);
            StartCoroutine(RetryRoutine());
        }

        System.Collections.IEnumerator RetryRoutine()
        {
            if (ARSession.state == ARSessionState.NeedsInstall) yield return ARSession.Install();
            yield return ARSession.CheckAvailability();
            sessionGo.SetActive(false);
            yield return null;
            sessionGo.SetActive(true);
            sessionGo.GetComponent<ARSession>().Reset();
        }

        public void Replace()
        {
            Placed = false;
            Board.gameObject.SetActive(false);
            planes.enabled = true;
            foreach (var p in planes.trackables) p.gameObject.SetActive(true);
            Time.timeScale = 0f;
        }

        void OnGUI()
        {
            if (GameCamera == null || !originGo.activeSelf) return;
            float s = TDLoc.GetHudScale();
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;
            if (!Placed)
            {
                GUI.Box(new Rect(0, h * 0.75f, w, h * 0.25f), "", TDUiTheme.PanelBox);
                var style = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 16, wordWrap = true };
                GUI.Label(new Rect(20, h * 0.75f + 8, w - 40, 40), ArSupported
                    ? TDLoc.T("Quét chậm mặt bàn. Khi thấy lưới, chạm vào đó để đặt bản đồ.", "Scan the table slowly, then tap the grid to place the map.")
                    : StatusText(), style);
                if (!ArSupported && Application.platform == RuntimePlatform.Android &&
                    GUI.Button(new Rect(w - 170, h * 0.75f - 54, 160, 44), TDLoc.T("Thử lại AR", "Retry AR"), TDUiTheme.SmallButton))
                    RetrySession();
                float bw = 300f, by = h * 0.75f + 56f;
                if (GUI.Button(new Rect(w / 2 - bw - 10, by, bw, 46), TDLoc.T("Đặt trước camera", "Place in front of camera"), TDUiTheme.Button))
                    PlaceInFrontOfCamera();
                if (GUI.Button(new Rect(w / 2 + 10, by, bw, 46), TDLoc.T("Tắt AR, chơi thường", "Turn AR off"), TDUiTheme.Button))
                {
                    Enabled = false; Shutdown();
                }
            }
            else
            {
                if (GUI.Button(new Rect(w - 150, h * 0.5f - 22, 140, 44), TDLoc.T("Đặt lại bàn", "Re-place"), TDUiTheme.SmallButton))
                    Replace();
                var hint = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 12, wordWrap = true };
                GUI.Label(new Rect(w - 160, h * 0.5f + 26, 160, 50), TDLoc.T("2 ngón: xoay / thu phóng", "2 fingers: rotate / zoom"), hint);
            }
        }
    }

    /// <summary>Maps between the phone screen and the game camera while the AR board is used.</summary>
    public static class TDArBridge
    {
        public static bool Active => TDArMode.Instance != null && TDArMode.Instance.GameCamera != null && TDArMode.Enabled;

        /// <summary>Phone screen position -> game world position (z = 0). False when the tap misses the board.</summary>
        public static bool ScreenToWorld(Camera gameCam, Vector2 screenPos, out Vector3 world)
        {
            if (!Active)
            {
                world = gameCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -gameCam.transform.position.z));
                world.z = 0f;
                return true;
            }
            world = Vector3.zero;
            var ar = TDArMode.Instance;
            if (!ar.Placed) return false;
            var ray = ar.ArCamera.ScreenPointToRay(screenPos);
            var plane = new Plane(ar.Board.forward, ar.Board.position);
            if (!plane.Raycast(ray, out float dist)) return false;
            var local = ar.Board.InverseTransformPoint(ray.GetPoint(dist)); // quad spans -0.5..0.5
            var uv = new Vector2(local.x + 0.5f, local.y + 0.5f);
            if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return false;
            var px = new Vector3(uv.x * gameCam.pixelWidth, uv.y * gameCam.pixelHeight, -gameCam.transform.position.z);
            world = gameCam.ScreenToWorldPoint(px);
            world.z = 0f;
            return true;
        }

        /// <summary>Game world -> phone screen (for IMGUI labels such as floating damage text).</summary>
        public static Vector3 WorldToScreen(Camera gameCam, Vector3 world)
        {
            if (!Active) return gameCam.WorldToScreenPoint(world);
            var ar = TDArMode.Instance;
            if (!ar.Placed) return new Vector3(0, 0, -1);
            var p = gameCam.WorldToViewportPoint(world);
            var onBoard = ar.Board.TransformPoint(new Vector3(p.x - 0.5f, p.y - 0.5f, 0f));
            return ar.ArCamera.WorldToScreenPoint(onBoard);
        }
    }
}
