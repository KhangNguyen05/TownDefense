using UnityEngine;

namespace TowerDefense.VerticalSlice
{
    public class SpeedToggleUI : MonoBehaviour
    {
        private readonly float[] speeds = { 1f, 2f, 3f };
        private int speedIndex;

        private void OnDisable()
        {
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void CycleSpeed()
        {
            speedIndex = (speedIndex + 1) % speeds.Length;
            Time.timeScale = speeds[speedIndex];
        }

        private void OnGUI()
        {
            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };

            float w = 130f;
            float h = 40f;
            Rect rect = new Rect(Screen.width - w - 16f, 16f, w, h);

            if (GUI.Button(rect, $"Speed: {speeds[speedIndex]:0}x", btnStyle))
            {
                CycleSpeed();
            }
        }
    }
}
