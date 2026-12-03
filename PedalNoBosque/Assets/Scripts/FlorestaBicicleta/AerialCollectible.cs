using UnityEngine;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Estrela dourada flutuando no ar acima das rampas para recompensar saltos!
    /// </summary>
    public class AerialCollectible : MonoBehaviour
    {
        public int bonusPoints = 50;
        private Vector3 basePos;
        private float phase;
        private bool collected = false;
        private SpriteRenderer glowSR;

        public void Setup(int points = 50)
        {
            bonusPoints = points;
            basePos = transform.position;
            phase = Random.Range(0f, Mathf.PI * 2f);

            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = CreateStarSprite();
            sr.sortingOrder = 14;

            // Halo dourado suave atrás da estrela para presença luminosa e viva sobre a encosta
            GameObject glowObj = new GameObject("StarGlow");
            glowObj.transform.SetParent(transform, false);
            glowObj.transform.localPosition = Vector3.zero;
            glowObj.transform.localScale = Vector3.one * 1.45f;
            glowSR = glowObj.AddComponent<SpriteRenderer>();
            glowSR.sprite = CreateGlowSprite();
            glowSR.sortingOrder = 13;

            CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;
        }

        private void Update()
        {
            float t = Time.time * 3.4f + phase;
            float bob = Mathf.Sin(t) * 0.16f;
            float swayX = Mathf.Cos(t * 0.55f) * 0.05f;
            transform.position = basePos + new Vector3(swayX, bob, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.85f) * 11f);
            float pulse = 0.90f + 0.10f * Mathf.Sin(t * 1.5f);
            transform.localScale = new Vector3(pulse, pulse, 1f);

            if (glowSR != null)
            {
                float ga = 0.28f + 0.20f * (0.5f + 0.5f * Mathf.Sin(t * 1.5f));
                glowSR.color = new Color(1f, 0.92f, 0.45f, ga);
            }
        }

        public bool Collect()
        {
            if (collected) return false;
            collected = true;
            gameObject.SetActive(false);
            return true;
        }

        private static Sprite cachedStar;
        private static Sprite cachedGlow;
        private static Sprite CreateStarSprite()
        {
            if (cachedStar != null) return cachedStar;
            cachedStar = StorybookUISpriteFactory.GetIcon(StorybookUISpriteFactory.UIIconKind.Star);
            return cachedStar;
        }

        private static Sprite CreateGlowSprite()
        {
            if (cachedGlow != null) return cachedGlow;
            const int s = 48;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            cachedGlow = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
            return cachedGlow;
        }
    }
}
