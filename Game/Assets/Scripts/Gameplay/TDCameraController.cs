using UnityEngine;

namespace TowerDefense.Gameplay
{
    /// <summary>
    /// Fixed camera: always shows the whole map at a size that fits the screen, with no zoom or pan
    /// (like most tower defense games). Placement of the floating HUD is done by TDHudLayout; the
    /// layout is solved again whenever the screen size changes (rotation, window resize, AR on/off).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class TDCameraController : MonoBehaviour
    {
        // Kept so existing scenes still deserialize; the map size is now measured from the tilemap.
        public float minOrthoSize = 7.5f;
        public float maxOrthoSize = 16f;
        public float defaultOrthoSize = 14.5f;
        public float zoomSpeed = 1.6f;
        public float keyPanSpeed = 16f;
        public Vector2 mapHalfBounds = new Vector2(22f, 12f);
        public bool autoFitFullMapOnStart = true;

        private Camera cam;
        private TDGameManager gm;
        private int lastW, lastH, lastNpc = -1;
        private bool lastAr;

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            if (gm == null) gm = FindAnyObjectByType<TDGameManager>();
            if (gm == null) return;

            var support = gm.SupportManager;
            int npc = support != null ? support.ActiveSlotCount : 0;
            bool ar = TDArBridge.Active;
            int w = cam.pixelWidth, h = cam.pixelHeight;
            if (w == lastW && h == lastH && npc == lastNpc && ar == lastAr) return;
            lastW = w; lastH = h; lastNpc = npc; lastAr = ar;

            TDHudLayout.Solve(cam, gm, gm.Lanes, npc, gm.ShowsAiChip, ar);
        }
    }
}
