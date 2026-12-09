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
            BiomePropsFactory.AddContactShadow(transform, new Vector3(0.02f, -0.01f, 0f), new Vector2(2.65f, 0.36f), WorldDepth.JumpRamp - 1);

            // Colisor alinhado ao instante em que a roda dianteira (+0.84u à frente do centro) alcança a crista da rampa
            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.95f, 1.25f);
            col.offset = new Vector2(0.18f, 0.45f);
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
                if (lx < -1.09f || lx > 1.45f) continue;
                if (lx <= 1.07f)
                {
                    float t = Mathf.Clamp01((lx + 1.09f) / 2.16f);
                    float h = (4f / 88f) + Mathf.Pow(t, 1.28f) * (66f / 88f);
                    if (h > best) best = h;
                }
                else
                {
                    // Descida suave após a crista para a roda nunca atravessar o canto traseiro da rampa em baixa velocidade
                    float dropT = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((lx - 1.07f) / 0.38f));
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

            // Rampa rústica de madeira estilo livro ilustrado (estrutura com prancha superior, pilares e mão-francesa)
            Color ink = new Color(0.24f, 0.13f, 0.08f, 0.90f);
            Color innerBackDark = new Color(0.32f, 0.18f, 0.09f, 1f);
            Color innerBackMid = new Color(0.42f, 0.24f, 0.12f, 1f);
            Color postDark = new Color(0.46f, 0.26f, 0.13f, 1f);
            Color postMid = new Color(0.64f, 0.39f, 0.19f, 1f);
            Color postLight = new Color(0.80f, 0.55f, 0.30f, 1f);
            Color deckEdge = new Color(0.56f, 0.33f, 0.16f, 1f);
            Color deckMid = new Color(0.76f, 0.51f, 0.27f, 1f);
            Color deckSun = new Color(0.92f, 0.72f, 0.42f, 1f);
            Color contactShadow = new Color(0.16f, 0.12f, 0.07f, 0.36f);
            Color dirtWedge = new Color(0.79f, 0.64f, 0.40f, 0.85f);
            Color rivet = new Color(0.30f, 0.23f, 0.19f, 0.92f);
            Color rivetHi = new Color(0.62f, 0.56f, 0.50f, 0.85f);

            int xStart = 14 * S;
            int xEnd = w - 16 * S;
            int span = xEnd - xStart;
            int deckThickness = 8 * S;

            // 1. Transição suave de terra batida na entrada (esquerda) e aterro com pedrinha na base traseira (direita)
            Color roadDirtMid = new Color(0.84f, 0.69f, 0.41f, 0.92f);
            Color roadDirtShade = new Color(0.68f, 0.52f, 0.30f, 0.88f);
            for (int x = 4 * S; x < xStart + 18 * S; x++)
            {
                float u = Mathf.Clamp01((x - 4f * S) / (26f * S));
                int topY = Mathf.RoundToInt((10f + u * u * 7f) * S);
                for (int y = 9 * S; y <= topY; y++)
                {
                    float a = Mathf.Sin(u * Mathf.PI * 0.85f) * 0.90f;
                    Color dc = Color.Lerp(roadDirtShade, roadDirtMid, (y - 9f * S) / Mathf.Max(1f, topY - 9f * S));
                    tex.SetPixel(x, y, new Color(dc.r, dc.g, dc.b, a));
                }
            }

            // 2. Painel recuado + pilares verticais + viga inferior + travessa diagonal + prancha superior iluminada
            int post1X = xStart + Mathf.RoundToInt(span * 0.56f);
            int post2X = xEnd - 8 * S;
            int postHalfW = 6 * S;

            for (int x = xStart; x < xEnd; x++)
            {
                float t = (x - (float)xStart) / span;
                float curve = Mathf.Pow(t, 1.28f);
                // Entrada esquerda afinada rente ao solo (sem degrau vertical duro na ponta de entrada!)
                float entryTaper = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.08f));
                int maxY = Mathf.RoundToInt((10f + entryTaper * 4f + curve * (96f - 30f)) * S);
                int deckBotY = Mathf.Max(10 * S, maxY - Mathf.RoundToInt(deckThickness * Mathf.Lerp(0.35f, 1f, entryTaper)));
                int localX = x - xStart;

                bool inPost1 = Mathf.Abs(x - post1X) <= postHalfW;
                bool inPost2 = Mathf.Abs(x - post2X) <= postHalfW;
                bool isPostBorder = Mathf.Abs(Mathf.Abs(x - post1X) - postHalfW) <= 1
                                 || Mathf.Abs(Mathf.Abs(x - post2X) - postHalfW) <= 1;

                // Travessa diagonal rústica ligando o pé do pilar 1 ao topo do pilar 2
                float braceT = Mathf.Clamp01((x - (float)post1X) / Mathf.Max(1f, post2X - post1X));
                int braceY = Mathf.RoundToInt(Mathf.Lerp(17f * S, 64f * S, braceT));
                bool onBraceArea = x >= post1X + postHalfW - 2 && x <= post2X - postHalfW + 2;

                for (int y = 10 * S; y <= maxY + 2 * S; y++)
                {
                    // Contorno externo superior e lateral direita (entrada esquerda funde suavemente na terra!)
                    if (y <= 11 * S || y >= maxY + 1 * S || x >= xEnd - 2)
                    {
                        Color edgeCol = (y <= 11 * S) ? new Color(ink.r, ink.g, ink.b, 0.55f) : ink;
                        tex.SetPixel(x, y, edgeCol);
                        continue;
                    }

                    // Prancha superior espessa onde os pneus realmente rodam (madeira mel iluminada)
                    if (y >= deckBotY)
                    {
                        if (y <= deckBotY + 1)
                        {
                            tex.SetPixel(x, y, ink);
                        }
                        else if ((localX % (22 * S) < 2) && y > deckBotY + 2)
                        {
                            tex.SetPixel(x, y, deckEdge);
                        }
                        else
                        {
                            float dt = (y - (float)deckBotY) / Mathf.Max(1f, maxY - deckBotY);
                            Color dc = Color.Lerp(deckEdge, deckMid, Mathf.SmoothStep(0.05f, 0.45f, dt));
                            if (dt > 0.50f) dc = Color.Lerp(dc, deckSun, Mathf.SmoothStep(0.50f, 0.95f, dt));
                            tex.SetPixel(x, y, dc);
                        }
                        continue;
                    }

                    // Viga horizontal na base + pilares verticais robustos
                    bool inBottomBeam = y <= 17 * S;
                    bool inBrace = onBraceArea && Mathf.Abs(y - braceY) <= 4 * S;

                    if (inPost1 || inPost2)
                    {
                        if (isPostBorder)
                        {
                            tex.SetPixel(x, y, ink);
                        }
                        else
                        {
                            int pxCenter = inPost1 ? post1X : post2X;
                            float pxNorm = (x - (pxCenter - postHalfW)) / (float)(postHalfW * 2);
                            Color pc = pxNorm < 0.30f ? postDark : (pxNorm > 0.72f ? postLight : postMid);
                            if (y > deckBotY - 5 * S) pc = Color.Lerp(pc, postDark, 0.45f); // Sombra sob a prancha
                            tex.SetPixel(x, y, pc);
                        }
                    }
                    else if (inBottomBeam)
                    {
                        if (y >= 16 * S) tex.SetPixel(x, y, ink);
                        else tex.SetPixel(x, y, y < 13 * S ? postDark : postMid);
                    }
                    else if (inBrace)
                    {
                        if (Mathf.Abs(y - braceY) >= 4 * S - 1) tex.SetPixel(x, y, ink);
                        else tex.SetPixel(x, y, y > braceY ? postLight : postMid);
                    }
                    else
                    {
                        // Fundo recuado em madeira sombreada (dá profundidade 3D sem parecer triângulo chapado)
                        float grain = Mathf.Sin(x * 0.04f + y * 0.22f);
                        bool plankGap = (y % (12 * S) < 2);
                        Color bc = plankGap ? ink : (grain < -0.55f ? innerBackDark : innerBackMid);
                        if (y > deckBotY - 6 * S) bc = Color.Lerp(bc, innerBackDark, 0.55f);
                        tex.SetPixel(x, y, bc);
                    }
                }

                // Rebites metálicos discretos fixando a prancha nos pilares
                if ((x == post1X || x == post2X) && maxY > 34 * S)
                {
                    int ry = maxY - 4 * S;
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            if (dx * dx + dy * dy <= 5)
                                tex.SetPixel(x + dx, ry + dy, (dx < 0 && dy > 0) ? rivetHi : rivet);
                }

                // Sombra de contato limpa junto à base da rampa
                float edgeFade = Mathf.Sin(t * Mathf.PI);
                for (int y = 4 * S; y < 10 * S; y++)
                {
                    float u = (y - 4f * S) / (6f * S);
                    float a = contactShadow.a * edgeFade * Mathf.SmoothStep(0f, 1f, u);
                    if (a > 0.02f) tex.SetPixel(x, y, new Color(contactShadow.r, contactShadow.g, contactShadow.b, a));
                }
            }

            // 3. Aterro suave de terra batida ancorando o pé direito da rampa à estrada (elimina corte vertical seco na saída!)
            for (int x = xEnd - 4 * S; x < w - 4 * S; x++)
            {
                float u = Mathf.Clamp01((x - (xEnd - 4f * S)) / (16f * S));
                int topY = Mathf.RoundToInt((10f + (1f - u) * (1f - u) * 14f) * S);
                for (int y = 9 * S; y <= topY; y++)
                {
                    float v = (y - 9f * S) / Mathf.Max(1f, topY - 9f * S);
                    float a = (1f - u) * 0.88f;
                    Color dc = Color.Lerp(roadDirtShade, roadDirtMid, v);
                    tex.SetPixel(x, y, new Color(dc.r, dc.g, dc.b, a));
                }
            }

            tex.Apply();
            cachedSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 10f / 96f), 88f * S);
            return cachedSprite;
        }
    }
}
