using UnityEngine;

namespace TowerDefense.Gameplay
{
    public class TDBuildSpot : MonoBehaviour
    {
        public TDDefender currentDefender;
        private SpriteRenderer highlightSr;
        private bool isSelected;
        private bool isHovered;

        private static Sprite frameSprite;

        public bool IsOccupied => currentDefender != null;

        private void Awake()
        {
            if (GetComponent<BoxCollider2D>() == null)
            {
                BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.1f, 1.1f);
            }

            CreateHighlight();
            RefreshHighlight();
        }

        public void SetHovered(bool hovered)
        {
            if (isHovered == hovered) return;
            isHovered = hovered;
            RefreshHighlight();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            if (currentDefender != null)
            {
                currentDefender.SetRangeVisible(selected);
            }
            RefreshHighlight();
        }

        public TDDefender BuildDefender(DefenderBlueprint bp)
        {
            if (IsOccupied || bp == null) return null;

            GameObject go = new GameObject($"Defender_{bp.id}");
            go.transform.position = transform.position + new Vector3(0f, -0.15f, 0f);
            TDDefender def = go.AddComponent<TDDefender>();
            def.Initialize(bp);
            currentDefender = def;
            SetSelected(isSelected);
            return def;
        }

        public int SellDefender()
        {
            if (currentDefender == null) return 0;
            int refund = currentDefender.SellValue;
            Destroy(currentDefender.gameObject);
            currentDefender = null;
            RefreshHighlight();
            return refund;
        }

        public void ClearDefenderImmediate()
        {
            if (currentDefender != null)
            {
                Destroy(currentDefender.gameObject);
                currentDefender = null;
            }
            SetSelected(false);
        }

        private void CreateHighlight()
        {
            if (frameSprite == null)
            {
                const int size = 32;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                Color clear = new Color(0, 0, 0, 0);
                Color border = new Color(1f, 1f, 1f, 0.95f);
                Color fill = new Color(1f, 1f, 1f, 0.16f);

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        bool isEdge = x < 2 || x >= size - 2 || y < 2 || y >= size - 2;
                        tex.SetPixel(x, y, isEdge ? border : fill);
                    }
                }
                tex.Apply();
                frameSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            }

            GameObject hl = new GameObject("SpotHighlight");
            hl.transform.SetParent(transform, false);
            highlightSr = hl.AddComponent<SpriteRenderer>();
            highlightSr.sprite = frameSprite;
            highlightSr.sortingOrder = -6;
        }

        private void RefreshHighlight()
        {
            if (highlightSr == null) return;
            if (isSelected)
            {
                highlightSr.enabled = true;
                highlightSr.color = new Color(1f, 0.88f, 0.25f, 0.95f);
            }
            else if (isHovered)
            {
                highlightSr.enabled = true;
                highlightSr.color = new Color(0.55f, 0.95f, 1f, 0.75f);
            }
            else
            {
                highlightSr.enabled = false;
            }
        }
    }
}
