using System.Collections.Generic;
using UnityEngine;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Rampa / lombada na pista que acompanha o contato real das rodas na madeira
    /// e impulsiona a bicicleta para um salto suave no topo da rampa!
    /// </summary>
    public class JumpRamp : MonoBehaviour
    {
        public static readonly List<JumpRamp> ActiveRamps = new List<JumpRamp>();

        public float launchVelocity = 9.2f;
        private float lastTriggerTime = -2f;

        private void OnEnable()
        {
            if (!ActiveRamps.Contains(this)) ActiveRamps.Add(this);
        }

        private void OnDisable()
        {
            ActiveRamps.Remove(this);
        }

        public void Setup()
        {
            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = CreateRampSprite();
            sr.sortingOrder = WorldDepth.JumpRamp;

            // Sombra de contato natural ancorando a rampa à trilha de terra (sem alterar colisor/física do salto)
            BiomePropsFactory.AddContactShadow(transform, new Vector3(0.02f, 0.01f, 0f), new Vector2(2.38f, 0.30f), WorldDepth.JumpRamp - 1);

            // Colisor concentrado na crista de saída da rampa para a bike subir pela madeira
            // com as rodas apoiadas antes de saltar (em vez de decolar 1m antes da rampa!).
            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.82f, 1.15f);
            col.offset = new Vector2(0.48f, 0.35f);
        }

        /// <summary>
        /// Retorna a altura visual exata (em unidades de mundo acima da trilha) da superfície
        /// de madeira da rampa mais próxima sob uma roda em worldX.
        /// </summary>
        public static float EvaluateActiveRampSurfaceAtX(float worldX)
        {
            float best = 0f;
            for (int i = 0; i < ActiveRamps.Count; i++)
            {
                JumpRamp r = ActiveRamps[i];
                if (r == null) continue;
                float lx = worldX - r.transform.position.x;
                // No sprite (220x96 @ 88 PPU), a madeira sobe de x=14 (-1.09u) até x=204 (+1.07u), altura 66/88 = 0.75u
                if (lx < -1.09f || lx > 1.12f) continue;
                if (lx <= 1.05f)
                {
                    float t = Mathf.Clamp01((lx + 1.09f) / 2.14f);
                    float h = (4f / 88f) + Mathf.Pow(t, 1.28f) * (66f / 88f);
                    if (h > best) best = h;
                }
                else
                {
                    // Queda suave no degrau traseiro para quem passar bem devagar sem saltar
                    float dropT = 1f - Mathf.Clamp01((lx - 1.05f) / 0.07f);
                    float h = dropT * (70f / 88f);
                    if (h > best) best = h;
                }
            }
            return best;
        }

        public bool CanTrigger()
        {
            if (Time.time - lastTriggerTime < 0.6f) return false;
            lastTriggerTime = Time.time;
            return true;
        }

        private static Sprite cachedSprite;
        private static Sprite CreateRampSprite()
        {
            if (cachedSprite != null) return cachedSprite;
            const int S = 2;
            int w = 220 * S, h = 96 * S;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);

            // Rampa de madeira de carvalho detalhada em resolução 2x (mesma geometria exata da superfície física!)
            Color ink = new Color(0.26f, 0.15f, 0.09f, 0.84f);
            Color woodShadow = new Color(0.40f, 0.22f, 0.11f, 1f);
            Color woodDark = new Color(0.53f, 0.30f, 0.15f, 1f);
            Color woodMid = new Color(0.71f, 0.45f, 0.23f, 1f);
            Color woodLight = new Color(0.88f, 0.65f, 0.37f, 1f);
            Color contactShadow = new Color(0.18f, 0.13f, 0.08f, 0.38f);
            Color dirtBlend = new Color(0.76f, 0.62f, 0.40f, 0.64f);
            Color rivet = new Color(0.32f, 0.24f, 0.20f, 0.85f);

            for (int x = 14 * S; x < w - 16 * S; x++)
            {
                float t = (x - 14f * S) / (w - 30f * S);
                float curve = Mathf.Pow(t, 1.28f);
                int maxY = Mathf.RoundToInt((14f + curve * (96f - 30f)) * S);
                int localX = x - 14 * S;
                bool isPlankSep = (localX % (28 * S) < 2);

                for (int y = 10 * S; y <= maxY + 3 * S; y++)
                {
                    if (y <= 11 * S || y >= maxY + 1 * S || x <= 15 * S || x >= w - 17 * S || isPlankSep)
                    {
                        tex.SetPixel(x, y, ink);
                    }
                    else if (y >= maxY - 5 * S)
                    {
                        float dt = (y - (maxY - 5f * S)) / (6f * S);
                        tex.SetPixel(x, y, Color.Lerp(woodMid, woodLight, Mathf.Clamp01(dt)));
                    }
                    else if (y <= 17 * S)
                    {
                        float bt = (y - 11f * S) / (6f * S);
                        tex.SetPixel(x, y, Color.Lerp(woodShadow, woodDark, Mathf.Clamp01(bt)));
                    }
                    else
                    {
                        float grain = Mathf.Sin(x * 0.03f + y * 0.18f) + Mathf.Sin(x * 0.018f - y * 0.11f) * 0.4f;
                        Color wc = grain < -0.60f ? woodDark : woodMid;
                        tex.SetPixel(x, y, wc);
                    }
                }

                // Rebites discretos no centro de cada tábua
                if (localX % (28 * S) == 14 * S && maxY > 28 * S)
                {
                    int ry = maxY - 9 * S;
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            if (dx * dx + dy * dy <= 4) tex.SetPixel(x + dx, ry + dy, rivet);
                }

                // Sombra de contato limpa e transição suave de terra compactada junto à base da rampa
                float edgeFade = Mathf.Sin(t * Mathf.PI);
                for (int y = 5 * S; y < 11 * S; y++)
                {
                    float u = (y - 5f * S) / (6f * S);
                    Color baseCol = u < 0.55f ? contactShadow : dirtBlend;
                    float a = baseCol.a * edgeFade * Mathf.SmoothStep(0f, 1f, u);
                    if (a > 0.02f) tex.SetPixel(x, y, new Color(baseCol.r, baseCol.g, baseCol.b, a));
                }
            }

            tex.Apply();
            cachedSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 10f / 96f), 88f * S);
            return cachedSprite;
        }
    }
}
