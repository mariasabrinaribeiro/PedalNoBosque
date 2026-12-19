using System.Collections.Generic;
using UnityEngine;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Fábrica procedural com cache para os elementos visuais dos 5 biomas da Etapa 2:
    /// Campo Florido, Colinas, Região do Rio (água + pontes de madeira),
    /// Trilha da Floresta e Pequena Vila (casinhas, postes, placas de km).
    /// </summary>
    public static class BiomePropsFactory
    {
        private static readonly Dictionary<int, Sprite> flowerCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> cottageCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> midTreeCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> fgFlowerCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> organicTreeCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> directionalSignCache = new Dictionary<int, Sprite>();
        private static Sprite cachedHill;
        private static Sprite cachedRiver;
        private static Sprite cachedRiverShimmer;
        private static Sprite cachedBridge;
        private static Sprite cachedRiverBank;
        private static Sprite cachedFish;
        private static Sprite cachedWaterfall;
        private static Sprite cachedBush;
        private static Sprite cachedLamp;
        private static Sprite cachedSign;
        private static Sprite cachedBench;
        private static Sprite cachedBunting;
        private static Sprite cachedFgFern;
        private static Sprite cachedFgMushroom;
        private static Sprite cachedFgStoneRoot;
        private static Sprite cachedWillowTree;
        private static Sprite cachedRiverIslet;
        private static Sprite cachedFruitTree;
        private static Sprite cachedMoonFlower;
        private static Sprite cachedGlowMushroom;
        private static Sprite cachedOakTree;
        private static Sprite cachedMoonTree;
        private static Sprite cachedAncientConifer;
        private static Sprite cachedContactShadow;
        private static Sprite cachedMossyLog;
        private static Sprite cachedMossyStones;
        private static Sprite cachedGentleFence;
        private static Sprite cachedSteepFence;

        public static Sprite GetMountainFenceSprite(float peakHeight)
        {
            CreateMountainHillTrailSprite(peakHeight);
            return peakHeight > 1.10f ? cachedSteepFence : cachedGentleFence;
        }
        private static Sprite cachedBirdhousePost;
        private static Sprite cachedAnimalBurrow;
        private static Sprite cachedDigSiteSoilPatch;
        private static Sprite cachedPicnicCrate;
        private static Sprite cachedPicnicTable;

        /// <summary>
        /// Sombra de contato suave elíptica no chão para ancoragem realista de personagens, banco, barraca e árvores.
        /// </summary>
        public static Sprite CreateContactShadowSprite()
        {
            if (cachedContactShadow != null) return cachedContactShadow;
            int w = 64, h = 24;
            Texture2D tex = CreateBlankTex(w, h);
            float rx = w * 0.48f;
            float ry = h * 0.44f;
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            Color shadowCol = new Color(0.04f, 0.12f, 0.08f, 0.52f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / rx;
                    float dy = (y - cy) / ry;
                    float d2 = dx * dx + dy * dy;
                    if (d2 <= 1f)
                    {
                        float falloff = 1f - Mathf.Sqrt(d2);
                        float a = Mathf.Pow(falloff, 0.65f) * shadowCol.a;
                        tex.SetPixel(x, y, new Color(shadowCol.r, shadowCol.g, shadowCol.b, a));
                    }
                }
            }
            tex.Apply();
            cachedContactShadow = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return cachedContactShadow;
        }

        public static GameObject AddContactShadow(Transform parent, Vector3 localOffset, Vector2 scale, int sortingOrder = -1)
        {
            GameObject shadow = new GameObject("ContactShadow");
            shadow.transform.SetParent(parent, false);
            shadow.transform.localPosition = localOffset;
            shadow.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SpriteRenderer sr = shadow.AddComponent<SpriteRenderer>();
            sr.sprite = CreateContactShadowSprite();
            sr.sortingOrder = sortingOrder;
            return shadow;
        }

        private static Texture2D CreateBlankTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);
            return tex;
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int x1, int y1, Color col)
        {
            int minX = Mathf.Max(0, x0);
            int maxX = Mathf.Min(tex.width - 1, x1);
            int minY = Mathf.Max(0, y0);
            int maxY = Mathf.Min(tex.height - 1, y1);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    tex.SetPixel(x, y, col);
        }

        private static void FillCircle(Texture2D tex, int cx, int cy, int r, Color col)
        {
            int r2 = r * r;
            for (int y = cy - r; y <= cy + r; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    int dx = x - cx;
                    int dy = y - cy;
                    if (dx * dx + dy * dy <= r2) tex.SetPixel(x, y, col);
                }
            }
        }

        private static void FillEllipse(Texture2D tex, int cx, int cy, int rx, int ry, Color col)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    float nx = (x - cx) / (float)Mathf.Max(1, rx);
                    float ny = (y - cy) / (float)Mathf.Max(1, ry);
                    if (nx * nx + ny * ny <= 1f) tex.SetPixel(x, y, col);
                }
            }
        }

        private static void DrawCurvedBranch(
            Texture2D tex, Vector2 start, Vector2 control, Vector2 end,
            float startRadius, float endRadius, Color shadow, Color light)
        {
            const int steps = 28;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float oneMinusT = 1f - t;
                Vector2 point = oneMinusT * oneMinusT * start
                    + 2f * oneMinusT * t * control
                    + t * t * end;
                int radius = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(startRadius, endRadius, t)));
                int x = Mathf.RoundToInt(point.x);
                int y = Mathf.RoundToInt(point.y);
                FillCircle(tex, x, y, radius, shadow);
                if (radius > 2)
                    FillCircle(tex, x - 1, y + 1, radius - 2, light);
            }
        }

        private static void ScatterCanopyHighlights(
            Texture2D tex, int centerX, int centerY, int radiusX, int radiusY,
            int seed, Color leafLight, Color leafShadow)
        {
            System.Random random = new System.Random(seed);
            int placed = 0;
            for (int attempt = 0; attempt < 100 && placed < 34; attempt++)
            {
                int x = centerX + random.Next(-radiusX, radiusX + 1);
                int y = centerY + random.Next(-radiusY, radiusY + 1);
                float nx = (x - centerX) / (float)radiusX;
                float ny = (y - centerY) / (float)radiusY;
                if (nx * nx + ny * ny > 0.76f) continue;

                bool sunlit = y > centerY || (placed % 4 == 0);
                Color mark = sunlit ? leafLight : leafShadow;
                int rx = random.Next(2, 5);
                int ry = random.Next(2, 4);
                FillEllipse(tex, x, y, rx, ry, mark);
                placed++;
            }
        }

        private static void ScatterPineNeedles(Texture2D tex, int seed, Color light, Color shadow)
        {
            int[] centersY = { 50, 78, 102, 124, 144, 160 };
            int[] spreads = { 54, 46, 36, 26, 16, 9 };
            System.Random random = new System.Random(seed);
            for (int tier = 0; tier < centersY.Length; tier++)
            {
                int count = 12 + tier * 2;
                for (int i = 0; i < count; i++)
                {
                    float angle = (float)(random.NextDouble() * Mathf.PI);
                    float r = (float)random.NextDouble() * spreads[tier] * 0.75f;
                    int x = 90 + Mathf.RoundToInt(Mathf.Cos(angle) * r);
                    int y = centersY[tier] + Mathf.RoundToInt(Mathf.Sin(angle) * (spreads[tier] * 0.28f)) - random.Next(0, 6);
                    Color col = (random.Next(0, 4) == 0) ? shadow : light;
                    FillCircle(tex, x, y, random.Next(1, 3), col);
                }
            }
        }

        private static void FillTriangle(Texture2D tex, int x0, int y0, int x1, int y1, int x2, int y2, Color col)
        {
            int minX = Mathf.Max(0, Mathf.Min(x0, Mathf.Min(x1, x2)));
            int maxX = Mathf.Min(tex.width - 1, Mathf.Max(x0, Mathf.Max(x1, x2)));
            int minY = Mathf.Max(0, Mathf.Min(y0, Mathf.Min(y1, y2)));
            int maxY = Mathf.Min(tex.height - 1, Mathf.Max(y0, Mathf.Max(y1, y2)));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d1 = (x - x1) * (y0 - y1) - (x0 - x1) * (y - y1);
                    float d2 = (x - x2) * (y1 - y2) - (x1 - x2) * (y - y2);
                    float d3 = (x - x0) * (y2 - y0) - (x2 - x0) * (y - y0);
                    if (!(((d1 < 0) || (d2 < 0) || (d3 < 0)) && ((d1 > 0) || (d2 > 0) || (d3 > 0))))
                        tex.SetPixel(x, y, col);
                }
            }
        }

        private static void DrawOrganicFoliageLobe(Texture2D tex, int cx, int cy, int rx, int ry, Color baseCol, Color highCol, Color shadowCol)
        {
            for (int y = cy - ry - 2; y <= cy + ry + 2; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                for (int x = cx - rx - 2; x <= cx + rx + 2; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    float dx = (x - cx) / (float)Mathf.Max(1, rx);
                    float dy = (y - cy) / (float)Mathf.Max(1, ry);
                    float angle = Mathf.Atan2(dy, dx);
                    float radiusNoise = 1f + Mathf.Sin(angle * 7f + cx * 0.1f) * 0.08f + Mathf.Cos(angle * 4f) * 0.06f;
                    float d2 = (dx * dx + dy * dy) / (radiusNoise * radiusNoise);
                    if (d2 <= 1f)
                    {
                        float tHeight = Mathf.Clamp01((y - (cy - ry)) / (float)(ry * 2));
                        float lightFactor = tHeight * 0.68f + (1f - (dx + 1f) * 0.5f) * 0.32f;
                        Color col;
                        if (lightFactor > 0.62f)
                            col = Color.Lerp(baseCol, highCol, (lightFactor - 0.62f) / 0.38f);
                        else
                            col = Color.Lerp(shadowCol, baseCol, lightFactor / 0.62f);

                        if ((x * 7 + y * 13) % 9 == 0)
                            col = Color.Lerp(col, highCol, 0.22f);
                        else if ((x * 11 + y * 5) % 11 == 0)
                            col = Color.Lerp(col, shadowCol, 0.28f);

                        if (d2 > 0.82f)
                        {
                            float edgeA = Mathf.Clamp01((1f - Mathf.Sqrt(d2)) / 0.18f);
                            col.a *= edgeA;
                        }
                        tex.SetPixel(x, y, col);
                    }
                }
            }
        }

        private static void DrawPineBranchTier(Texture2D tex, int cx, int cy, int spreadW, int height, Color darkNeedle, Color midNeedle, Color lightNeedle)
        {
            // Copa orgânica de pinheiro com silhueta cônica curvada e tufos de agulhas suaves
            int yBottom = cy - Mathf.RoundToInt(height * 0.65f);
            int yTop = cy + Mathf.RoundToInt(height * 0.35f);

            // Preenchimento de massa orgânica com bordas atenuadas (sem linhas de varredura nem degraus rígidos)
            for (int y = yBottom; y <= yTop; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                float yt = (float)(y - yBottom) / Mathf.Max(1, yTop - yBottom);
                // Silhueta arqueada com pontas caídas
                float widthFactor = Mathf.Pow(1f - yt, 0.75f);
                float halfW = spreadW * widthFactor;

                for (int x = Mathf.RoundToInt(cx - halfW); x <= Mathf.RoundToInt(cx + halfW); x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    float nx = (x - cx) / Mathf.Max(1f, halfW);
                    float edgeDist = 1f - Mathf.Abs(nx);

                    // Sombra na base, luz suave na parte superior exposta ao sol
                    float lightT = Mathf.Clamp01(yt * 0.7f + (1f - Mathf.Abs(nx)) * 0.3f);
                    Color baseCol = Color.Lerp(darkNeedle, midNeedle, lightT);
                    if (yt > 0.65f && edgeDist > 0.25f)
                        baseCol = Color.Lerp(baseCol, lightNeedle, (yt - 0.65f) / 0.35f);

                    tex.SetPixel(x, y, baseCol);
                }
            }

            // Tufos de agulhas pendentes nas pontas para contorno vivo e natural
            int numTips = Mathf.Clamp(spreadW / 6, 6, 12);
            for (int i = 0; i <= numTips; i++)
            {
                float t = i / (float)numTips;
                float xOffset = Mathf.Lerp(-spreadW, spreadW, t);
                int tipX = Mathf.RoundToInt(cx + xOffset);
                float droop = (1f - (xOffset * xOffset) / (spreadW * spreadW * 1.05f)) * (height * 0.35f);
                int tipY = Mathf.RoundToInt(yBottom - droop * 0.6f);

                FillEllipse(tex, tipX, tipY, Mathf.Max(2, spreadW / 14), Mathf.Max(2, height / 10), midNeedle);
                FillCircle(tex, tipX, tipY - 1, 1, darkNeedle);
            }
        }

        public static Sprite LoadParkBenchSprite()
        {
            if (cachedBench != null) return cachedBench;
            Texture2D benchTex = Resources.Load<Texture2D>("Floresta/banco_praca");
            cachedBench = benchTex != null
                ? Sprite.Create(benchTex, new Rect(0, 0, benchTex.width, benchTex.height), new Vector2(0.5f, 0.2288f), benchTex.height / 2.65f)
                : ParkSpriteFactory.CreateParkBenchSprite();
            return cachedBench;
        }

        /// <summary>Canteiro natural de flores silvestres e folhagem em resolução 2x (traço suave, caules curvos e proporções orgânicas).</summary>
        public static Sprite CreateFlowerPatchSprite(int variant)
        {
            int key = Mathf.Abs(variant) % 4;
            if (flowerCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            const int S = 2;
            int w = 180 * S, h = 112 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color storybookInk = new Color(0.20f, 0.14f, 0.08f, 0.88f);
            Color petalInk = new Color(0.24f, 0.15f, 0.10f, 0.84f);
            Color grassDeep = new Color(0.20f, 0.42f, 0.15f, 1f);
            Color grassDark = new Color(0.26f, 0.52f, 0.18f, 1f);
            Color grassMid = new Color(0.40f, 0.66f, 0.23f, 1f);
            Color grassLight = new Color(0.58f, 0.79f, 0.29f, 1f);
            Color grassSun = new Color(0.72f, 0.86f, 0.36f, 1f);

            // 1. Tufos orgânicos irregulares na base (sem borda reta horizontal!)
            int[] leafX = { 34 * S, 60 * S, 88 * S, 118 * S, 146 * S };
            for (int i = 0; i < leafX.Length; i++)
            {
                int ox = (((key * 7 + i * 5) % 9) - 4) * S;
                int oy = ((i % 2 == 0) ? 14 : 17) * S;
                int rx = (12 + (i % 3) * 3) * S;
                int ry = (6 + (i % 2) * 3) * S;
                FillEllipse(tex, leafX[i] + ox, oy, rx, ry, (i % 2 == 0) ? grassDeep : grassDark);
                FillEllipse(tex, leafX[i] + ox - 2 * S, oy + 2 * S, (int)(rx * 0.70f), Mathf.Max(4, ry - 3), grassMid);
            }

            // Lâminas de relva com alturas variadas na base para fundir com o gramado sem recorte reto
            for (int b = 0; b < 28; b++)
            {
                int bx = (20 + b * 5 + ((b + key) % 3) * 2) * S;
                int baseY = (7 + ((b * 3 + key) % 5)) * S;
                int bh = (15 + ((b * 9 + key * 5) % 22)) * S;
                int lean = ((b + key) % 2 == 0 ? -1 : 1) * (5 + (b * 3) % 13);
                Color bCol = (b % 3 == 0) ? grassSun : ((b % 2 == 0) ? grassLight : grassMid);
                DrawCurvedBranch(tex, new Vector2(bx, baseY), new Vector2(bx + lean * 0.55f, baseY + bh * 0.55f),
                    new Vector2(bx + lean * 1.25f, baseY + bh), 2.8f, 0.8f, grassDark, bCol);
            }

            // 2. Paletas harmônicas com o fundo (saturação suavizada para integrar com bg_floresta.png e carvalho_bosque)
            Color[][] palettes =
            {
                new[] { new Color(0.95f, 0.83f, 0.30f, 1f), new Color(0.96f, 0.95f, 0.89f, 1f), new Color(0.90f, 0.53f, 0.62f, 1f) },
                new[] { new Color(0.66f, 0.54f, 0.84f, 1f), new Color(0.95f, 0.82f, 0.32f, 1f), new Color(0.96f, 0.95f, 0.89f, 1f) },
                new[] { new Color(0.92f, 0.58f, 0.42f, 1f), new Color(0.95f, 0.84f, 0.34f, 1f), new Color(0.90f, 0.56f, 0.66f, 1f) },
                new[] { new Color(0.96f, 0.95f, 0.89f, 1f), new Color(0.56f, 0.74f, 0.90f, 1f), new Color(0.94f, 0.80f, 0.32f, 1f) }
            };
            Color[] pal = palettes[key];

            // Espigas de lavanda / campainhas verticais nas variantes pares e ímpares
            int[] spikeXs = (key % 2 == 0) ? new[] { 46 * S, 128 * S } : new[] { 66 * S, 140 * S };
            Color spikeCol = (key % 2 == 0) ? new Color(0.66f, 0.54f, 0.84f, 1f) : new Color(0.90f, 0.55f, 0.66f, 1f);
            Color spikeHi = Color.Lerp(spikeCol, Color.white, 0.30f);
            for (int sIdx = 0; sIdx < spikeXs.Length; sIdx++)
            {
                int sx = spikeXs[sIdx];
                int topY = (68 + (sIdx * 8)) * S;
                int lean = (sIdx == 0 ? -10 : 10);
                DrawCurvedBranch(tex, new Vector2(sx, 12 * S), new Vector2(sx + lean * 0.4f, 40 * S),
                    new Vector2(sx + lean, topY), 2.6f, 1.2f, grassDark, grassMid);
                for (int b = 0; b < 6; b++)
                {
                    float u = 0.48f + b * 0.10f;
                    int bx = Mathf.RoundToInt(sx + lean * u + ((b % 2 == 0) ? -4 : 4));
                    int by = Mathf.RoundToInt(Mathf.Lerp(12 * S, topY, u));
                    int br = (b < 4) ? 6 : 5;
                    FillCircle(tex, bx, by, br + 2, petalInk);
                    FillCircle(tex, bx, by, br, spikeCol);
                    FillCircle(tex, bx - 1, by + 1, Mathf.Max(2, br - 3), spikeHi);
                }
            }

            // Flores principais com contorno unificado estilo carvalho_bosque
            int[] fx = { 28 * S, 56 * S, 84 * S, 112 * S, 148 * S, 70 * S, 102 * S, 130 * S };
            int[] fy = { 42 * S, 64 * S, 74 * S, 62 * S, 44 * S, 44 * S, 46 * S, 38 * S };
            int[] leans = { -18, -8, 6, 12, 18, -10, 10, 14 };
            float[] rad = { 6.5f * S, 7.8f * S, 8.4f * S, 7.4f * S, 6.2f * S, 5.8f * S, 6.2f * S, 5.4f * S };

            for (int i = 0; i < fx.Length; i++)
            {
                int xShift = (((i + key) % 3) - 1) * 3 * S;
                int yShift = (((i * 2 + key) % 3) - 1) * 3 * S;
                int topX = fx[i] + xShift;
                int topY = fy[i] + yShift;
                int lean = leans[(i + key) % leans.Length];
                int baseX = Mathf.Clamp(topX - lean, 20 * S, 160 * S);

                DrawCurvedBranch(
                    tex,
                    new Vector2(baseX, 12 * S),
                    new Vector2(baseX + lean * 0.40f, (12 * S + topY) * 0.54f),
                    new Vector2(topX, topY - 4),
                    2.8f, 1.3f, grassDark, grassMid);

                // Folhinha lateral no caule
                int side = lean >= 0 ? -1 : 1;
                int midX = (baseX + topX) / 2 + side * 8;
                int midY = (14 * S + topY) / 2;
                FillEllipse(tex, midX, midY, 10, 4, storybookInk);
                FillEllipse(tex, midX, midY, 8, 3, grassMid);
                FillEllipse(tex, midX - 1, midY + 1, 5, 2, grassLight);

                Color pCol = pal[(i + key) % pal.Length];
                Color pLight = Color.Lerp(pCol, Color.white, 0.30f);
                Color pShade = Color.Lerp(pCol, new Color(0.55f, 0.32f, 0.25f, 1f), 0.22f);
                int pr = Mathf.Max(5, Mathf.RoundToInt(rad[i] * 0.56f));
                int petalCount = (i % 2 == 0) ? 6 : 5;
                for (int a = 0; a < petalCount; a++)
                {
                    float ang = a * Mathf.PI * 2f / petalCount + (i + key) * 0.38f;
                    int px = topX + Mathf.RoundToInt(Mathf.Cos(ang) * rad[i] * 0.88f);
                    int py = topY + Mathf.RoundToInt(Mathf.Sin(ang) * rad[i] * 0.82f);
                    FillCircle(tex, px, py, pr + 2, petalInk);
                    FillCircle(tex, px, py, pr, pShade);
                    FillCircle(tex, px - 1, py + 1, Mathf.Max(3, pr - 1), pCol);
                    FillCircle(tex, px - 2, py + 2, Mathf.Max(2, pr - 3), pLight);
                }
                int centerR = Mathf.Max(4, pr - 2);
                FillCircle(tex, topX, topY, centerR + 2, new Color(0.56f, 0.34f, 0.10f, 0.90f));
                FillCircle(tex, topX, topY, centerR, new Color(0.96f, 0.79f, 0.22f, 1f));
                FillCircle(tex, topX - 1, topY + 1, Mathf.Max(2, centerR - 2), new Color(1f, 0.94f, 0.68f, 1f));
            }

            // Contorno storybook contínuo de mesma espessura do carvalho e oclusão suave na base
            ApplyStorybookOutline(tex, storybookInk, 2);
            FillEllipse(tex, 90 * S, 7 * S, 64 * S, 5 * S, new Color(0.14f, 0.22f, 0.09f, 0.16f));

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 10f * S / (float)h), 96f * S);
            flowerCache[key] = sp;
            return sp;
        }

        /// <summary>Silhueta suave de colina verde para o bioma Colinas.</summary>
        public static Sprite CreateRollingHillSprite()
        {
            return CreateMountainHillTrailSprite();
        }

        private static Sprite cachedHillGentle;
        private static Sprite cachedHillSteep;

        /// <summary>
        /// Colina de Montanha Cozy Storybook (960x256, 40 PPU = exatamente 24.0 unidades de largura)
        /// gerada DIRETAMENTE do perfil compartilhado TerrainHeightProfile.EvaluateHill:
        /// - Encosta gramada verde 100% opaca cobrindo totalmente a faixa plana abaixo da subida/descida;
        /// - Trilha curva de terra dourada/canela com rastros de bicicleta e pedras chatas seguindo exatamente o piso dos pneus;
        /// - Cercado rústico de madeira acompanhando a curvatura da margem superior da trilha;
        /// - Fusão suave nas duas extremidades (t < 0.055 e t > 0.945) sem degraus nem emendas!
        /// </summary>
        public static Sprite CreateMountainHillTrailSprite()
        {
            return CreateMountainHillTrailSprite(TerrainHeightProfile.GentleHillPeakHeight);
        }

        public static Sprite CreateMountainHillTrailSprite(float peakHeight)
        {
            bool isSteep = peakHeight > 1.10f;
            if (!isSteep && cachedHillGentle != null) return cachedHillGentle;
            if (isSteep && cachedHillSteep != null) return cachedHillSteep;

            // Resolução 1.5x (1440x384 @ 60 PPU = mesmos 24u x 6.4u): elimina cerca pixelada e grama embaçada!
            const float S = 1.5f;
            const int w = 1440;
            const int h = 384;
            const float ppu = 60f;
            const int baseTireY = 72; // 48 * 1.5f — contato exato dos pneus!

            Texture2D tex = CreateBlankTex(w, h);
            Color[] buf = new Color[w * h];
            for (int i = 0; i < buf.Length; i++) buf[i] = Color.clear;

            Color ink = new Color(0.24f, 0.13f, 0.08f, 0.92f);
            Color grassSunlit  = new Color(0.54f, 0.75f, 0.26f, 1f);
            Color grassBright  = new Color(0.44f, 0.65f, 0.23f, 1f);
            Color grassMid     = new Color(0.32f, 0.52f, 0.19f, 1f);
            Color grassDeep    = new Color(0.22f, 0.39f, 0.16f, 1f);
            Color dirtSun     = new Color(0.89f, 0.755f, 0.46f, 1f);
            Color dirtWarm    = new Color(0.84f, 0.690f, 0.405f, 1f);
            Color dirtTrack   = new Color(0.76f, 0.595f, 0.345f, 1f);
            Color dirtEdge    = new Color(0.67f, 0.515f, 0.295f, 1f);
            Color woodDark    = new Color(0.46f, 0.25f, 0.12f, 1f);
            Color woodMid     = new Color(0.70f, 0.43f, 0.20f, 1f);
            Color woodLight   = new Color(0.88f, 0.61f, 0.34f, 1f);
            Color pebbleDark  = new Color(0.62f, 0.47f, 0.28f, 0.55f);
            Color pebbleLight = new Color(0.93f, 0.83f, 0.58f, 0.55f);

            // 1. Pinta a encosta gramada + trilha curva amostrando a arte ilustrada real de bg_floresta.png (sem listras ou borrões!)
            Texture2D bgSrc = FlorestaSpriteFactory.GetReadableBgTexture();
            if (bgSrc != null)
            {
                int bgW = bgSrc.width;
                int bgH = bgSrc.height;
                Color[] bgPx = bgSrc.GetPixels();
                int origH = bgH > 800 ? Mathf.Max(1, bgH - 160) : bgH;
                int bottomExtRows = bgH - origH;
                float origPpu = origH / 8.84f;
                float srcTireY = bottomExtRows + (2.92f - 2.26f) * origPpu;

                for (int x = 0; x < w; x++)
                {
                    float t = x / (float)(w - 1);
                    float hWorld = TerrainHeightProfile.EvaluateHill(t, peakHeight, out _);
                    float tireY = baseTireY + hWorld * ppu;
                    float endFade = TerrainHeightProfile.SmoothRange(0f, 0.16f, t)
                                  * TerrainHeightProfile.SmoothRange(0f, 0.16f, 1f - t);
                    float liftMask = TerrainHeightProfile.SmoothRange(0.01f, 0.14f, hWorld);
                    float horzFade = endFade * liftMask;
                    if (horzFade <= 0.002f) continue;

                    float uPingPong = Mathf.PingPong((x / (float)w) * 1.5f, 1f);
                    float srcX = uPingPong * (bgW - 1);
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(srcX), 0, bgW - 1);
                    int x1 = Mathf.Min(bgW - 1, x0 + 1);
                    float fx = srcX - x0;

                    int hillTopY = Mathf.Min(h - 1, Mathf.CeilToInt(tireY + 0.88f * ppu));
                    for (int y = 0; y <= hillTopY; y++)
                    {
                        float dyWorld = (y - tireY) / ppu;
                        float topFade = 1f - TerrainHeightProfile.SmoothRange(0.56f, 0.86f, dyWorld);
                        float bottomFade = TerrainHeightProfile.SmoothRange(0f, 22f, y);
                        float alpha = horzFade * topFade * bottomFade;
                        if (alpha <= 0.002f) continue;

                        float srcY = Mathf.Clamp(srcTireY + dyWorld * origPpu, 0f, bgH - 1);
                        int y0 = Mathf.Clamp(Mathf.FloorToInt(srcY), 0, bgH - 1);
                        int y1 = Mathf.Min(bgH - 1, y0 + 1);
                        float fy = srcY - y0;

                        Color c0 = Color.Lerp(bgPx[y0 * bgW + x0], bgPx[y0 * bgW + x1], fx);
                        Color c1 = Color.Lerp(bgPx[y1 * bgW + x0], bgPx[y1 * bgW + x1], fx);
                        Color c = Color.Lerp(c0, c1, fy);
                        c.a = alpha;
                        buf[y * w + x] = c;
                    }
                }

                tex.SetPixels(buf);
            }
            else
            {
                for (int x = 0; x < w; x++)
                {
                    float t = x / (float)(w - 1);
                    float hWorld = TerrainHeightProfile.EvaluateHill(t, peakHeight, out _);
                    float tireY = baseTireY + hWorld * ppu;
                    float trailBotY = tireY - 8f * S + Mathf.Sin(t * 18f) * 1.4f * S;
                    float trailTopY = tireY + 39f * S + Mathf.Cos(t * 14f) * 1.6f * S;

                    float endFade = TerrainHeightProfile.SmoothRange(0f, 0.16f, t)
                                  * TerrainHeightProfile.SmoothRange(0f, 0.16f, 1f - t);
                    float liftMask = TerrainHeightProfile.SmoothRange(0.01f, 0.18f, hWorld);
                    float combinedFade = endFade * Mathf.Lerp(0.32f, 1f, liftMask);
                    if (combinedFade <= 0.002f) continue;

                    int slopeTop = Mathf.Min(h - 1, Mathf.CeilToInt(trailBotY + 3f * S));
                    float baseWave = (Mathf.Sin(t * 24f) * 2.2f + Mathf.Cos(t * 48f) * 1.2f) * S;
                    for (int y = 0; y <= slopeTop; y++)
                    {
                        float bottomFade = TerrainHeightProfile.SmoothRange(0f, 10f * S + Mathf.Max(0f, baseWave), y);
                        if (bottomFade <= 0.002f) continue;
                        float vGrass = Mathf.Clamp01(y / Mathf.Max(1f, trailBotY));
                        Color gc = Color.Lerp(grassDeep, grassMid, TerrainHeightProfile.SmoothRange(0.05f, 0.50f, vGrass));
                        gc = Color.Lerp(gc, grassBright, TerrainHeightProfile.SmoothRange(0.45f, 0.88f, vGrass));
                        gc.a = Mathf.Clamp01(endFade * liftMask * bottomFade);
                        buf[y * w + x] = gc;
                    }

                    int tMin = Mathf.Max(0, Mathf.FloorToInt(trailBotY - 3f * S));
                    int tMax = Mathf.Min(h - 1, Mathf.CeilToInt(trailTopY + 4f * S));
                    for (int y = tMin; y <= tMax; y++)
                    {
                        float inBot = TerrainHeightProfile.SmoothRange(trailBotY - 2.5f * S, trailBotY + 2.0f * S, y);
                        float inTop = 1f - TerrainHeightProfile.SmoothRange(trailTopY - 2.5f * S, trailTopY + 3.0f * S, y);
                        float mask = inBot * inTop;
                        if (mask <= 0.002f) continue;

                        float vNorm = Mathf.Clamp01((y - trailBotY) / Mathf.Max(1f, trailTopY - trailBotY));
                        float ridge = 1f - Mathf.Abs(vNorm - 0.50f) * 2f;
                        Color tc = Color.Lerp(dirtWarm, dirtSun, TerrainHeightProfile.SmoothRange(0.15f, 0.90f, ridge));
                        tc.a = combinedFade;

                        Color prev = buf[y * w + x];
                        float outA = Mathf.Clamp01(prev.a * (1f - mask) + tc.a * mask);
                        Color blended = (prev.a > 0.01f) ? Color.Lerp(prev, tc, mask) : tc;
                        blended.a = outA;
                        buf[y * w + x] = blended;
                    }
                }

                tex.SetPixels(buf);
            }

            // 2. Pedrinhas discretas de terra batida
            for (int i = 0; i < 18; i++)
            {
                float t = 0.10f + (i / 17f) * 0.80f;
                int sx = Mathf.RoundToInt(t * (w - 1));
                float hWorld = TerrainHeightProfile.EvaluateHill(t, peakHeight, out _);
                if (hWorld < 0.08f) continue;
                int tireY = Mathf.RoundToInt(baseTireY + hWorld * ppu);

                int stY = tireY + Mathf.RoundToInt((((i * 7) % 21) - 2) * S);
                FillEllipse(tex, sx, stY, Mathf.RoundToInt((3 + (i % 2)) * S), 2, pebbleDark);
                FillEllipse(tex, sx, stY + 1, Mathf.RoundToInt(2 * S), 1, pebbleLight);
            }

            // 2b. Tufos apenas no fallback procedural (quando bgSrc != null, bg_floresta.png já traz grama e flores ilustradas)
            if (bgSrc == null)
            {
                Color softEdgeMid = new Color(0.36f, 0.58f, 0.21f, 0.92f);
                Color softEdgeSun = new Color(0.56f, 0.76f, 0.28f, 0.94f);
                Color softBladeShade = new Color(0.27f, 0.47f, 0.18f, 0.86f);
                int tuftCount = 56;
                for (int i = 0; i < tuftCount; i++)
                {
                    float jitter = (((i * 17) % 7) - 3) * 0.0020f;
                    float t = Mathf.Clamp(0.08f + (i / (float)(tuftCount - 1)) * 0.84f + jitter, 0.08f, 0.92f);
                    float hWorld = TerrainHeightProfile.EvaluateHill(t, peakHeight, out _);
                    if (hWorld < 0.05f) continue;

                    int gx = Mathf.RoundToInt(t * (w - 1));
                    float tireY = baseTireY + hWorld * ppu;
                    int botEdgeY = Mathf.RoundToInt(tireY - 8f * S + Mathf.Sin(t * 18f) * 1.4f * S);

                    FillEllipse(tex, gx, botEdgeY - 3, Mathf.RoundToInt((7 + (i % 3) * 2) * S), Mathf.RoundToInt(3 * S), softEdgeMid);
                    FillEllipse(tex, gx - 2, botEdgeY - 1, Mathf.RoundToInt((5 + (i % 2) * 2) * S), Mathf.RoundToInt(2 * S), softEdgeSun);

                    int blades = 2 + (i % 3);
                    for (int b = 0; b < blades; b++)
                    {
                        float offset = (b - (blades - 1) * 0.5f) * 3.8f * S;
                        float lean = ((b - (blades - 1) * 0.5f) * 2.6f + ((i % 2 == 0) ? 1.0f : -1.0f)) * S;
                        float bh = (5 + ((i * 5 + b * 3) % 6)) * S;
                        Color bladeCol = (b == blades / 2) ? grassSunlit : ((b % 2 == 0) ? softEdgeSun : grassBright);
                        float bx = gx + offset;
                        float by = botEdgeY - 4;
                        DrawCurvedBranch(tex, new Vector2(bx, by), new Vector2(bx + lean * 0.55f, by + bh * 0.55f),
                            new Vector2(bx + lean, by + bh), 2.2f, 0.7f, softBladeShade, bladeCol);
                    }
                }
            }

            // 3. Cercado rústico de madeira nítido (1.5x) acompanhando a margem superior da trilha curva
            const int postCount = 12;
            const float fenceStart = .16f;
            const float fenceEnd = .84f;
            const float plantedVergeHeight = .54f;
            Texture2D fence = CreateBlankTex(w, h);
            int firstPost = Mathf.RoundToInt(fenceStart * (w - 1));
            int lastPost = Mathf.RoundToInt(fenceEnd * (w - 1));
            int ContactY(int x)
            {
                float elevation = TerrainHeightProfile.EvaluateHill(x / (float)(w - 1), peakHeight, out _);
                return Mathf.RoundToInt(baseTireY + (elevation + plantedVergeHeight) * ppu);
            }

            // Cada travessa percorre a cerca inteira sobre o mesmo perfil usado pelos postes.
            for (int x = firstPost; x <= lastPost; x++)
            {
                int contactY = ContactY(x);
                int upper = contactY + 42;
                int lower = contactY + 21;
                FillRect(fence, x, upper - 4, x, upper + 4, ink);
                FillRect(fence, x, upper - 2, x, upper + 2, woodMid);
                FillRect(fence, x, upper + 2, x, upper + 2, woodLight);
                FillRect(fence, x, lower - 4, x, lower + 3, ink);
                FillRect(fence, x, lower - 2, x, lower + 1, woodDark);
                FillRect(fence, x, lower + 1, x, lower + 1, woodMid);
            }

            for (int i = 0; i < postCount; i++)
            {
                int px = Mathf.RoundToInt(Mathf.Lerp(firstPost, lastPost, i / (float)(postCount - 1)));
                int pBot = ContactY(px);
                int pTop = pBot + Mathf.RoundToInt(40f * S);
                int hw = Mathf.RoundToInt(4.8f * S);
                FillRect(fence, px - hw - 2, pBot, px + hw + 2, pTop, ink);
                FillRect(fence, px - hw, pBot + 2, px + hw, pTop - 2, woodDark);
                FillRect(fence, px - hw + 2, pBot + 2, px + 2, pTop - 2, woodMid);
                FillRect(fence, px + 2, pBot + 2, px + hw - 1, pTop - 2, woodLight);
                FillEllipse(fence, px, pTop + 1, hw + 2, Mathf.RoundToInt(4.2f * S), ink);
                FillEllipse(fence, px, pTop + 1, hw, Mathf.RoundToInt(2.8f * S), woodLight);

                FillEllipse(fence, px, pBot + 2, Mathf.RoundToInt(10f * S), Mathf.RoundToInt(4f * S), grassDeep);
                FillEllipse(fence, px, pBot + 4, Mathf.RoundToInt(7f * S), Mathf.RoundToInt(2.6f * S), grassBright);
            }

            fence.Apply();
            Sprite fenceSprite = Sprite.Create(fence, new Rect(0, 0, w, h), new Vector2(.5f, baseTireY / (float)h), ppu);
            if (isSteep) cachedSteepFence = fenceSprite;
            else cachedGentleFence = fenceSprite;

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, baseTireY / (float)h), ppu);
            if (isSteep) cachedHillSteep = sp;
            else cachedHillGentle = sp;
            cachedHill = sp;
            return sp;
        }

        /// <summary>Rio cristalino estilo livro ilustrado fluindo sob a ponte até abaixo da borda da câmera, com margens orgânicas em perspectiva.</summary>
        public static Sprite CreateRiverWaterSprite()
        {
            if (cachedRiver != null) return cachedRiver;
            // 680x210 @ 72 PPU (~9.44u x 2.92u): cobre toda a largura da ponte e flui naturalmente para fora da borda inferior da câmera!
            int w = 680, h = 210;
            float waterArtYScale = h / 115f;
            Texture2D tex = CreateBlankTex(w, h);

            Color inkOutline = new Color(0.18f, 0.14f, 0.12f, 0.88f);
            Color deepChannel = new Color(0.11f, 0.36f, 0.60f, 0.99f);
            Color midWater = new Color(0.19f, 0.56f, 0.80f, 0.99f);
            Color shallowCyan = new Color(0.32f, 0.72f, 0.91f, 0.98f);
            Color foamWhite = new Color(0.93f, 0.98f, 1f, 0.84f);
            Color sparkleBlue = new Color(0.64f, 0.89f, 0.99f, 0.78f);
            Color bankGrassDark = new Color(0.20f, 0.41f, 0.15f, 0.98f);
            Color bankGrassMid = new Color(0.31f, 0.55f, 0.20f, 0.98f);
            Color bankGrassLight = new Color(0.46f, 0.70f, 0.25f, 0.96f);
            Color bankEarth = new Color(0.47f, 0.36f, 0.22f, 0.96f);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1); // 0 = base (fora da câmera), 1 = topo (sob o arco da ponte)
                // Perspectiva natural: rio contido sob os arcos/pedras da ponte no topo e abrindo suavemente em direção à base da tela!
                float perspExpand = (1f - ny) * 62f;
                float waveL = Mathf.Sin(ny * Mathf.PI * 1.6f + 0.4f) * 12f + Mathf.Sin(ny * Mathf.PI * 3.5f) * 3.5f;
                float waveR = Mathf.Sin(ny * Mathf.PI * 1.5f - 0.3f) * 12f + Mathf.Cos(ny * Mathf.PI * 3.2f) * 3.5f;
                float leftBank = 122f - perspExpand + waveL;
                float rightBank = (w - 123f) + perspExpand - waveR;

                // Sombra fresca sob o tablado da ponte e água turquesa ensolarada conforme o rio avança
                Color waterRow = ny > 0.62f
                    ? Color.Lerp(midWater, deepChannel, (ny - 0.62f) / 0.38f)
                    : Color.Lerp(shallowCyan, midWater, ny / 0.62f);

                for (int x = 0; x < w; x++)
                {
                    // Topo do rio acompanha suavemente o arco da ponte (evita água vazando acima das cabeceiras laterais!)
                    float nxCenter = (x - w * 0.5f) / (w * 0.44f);
                    float archDropPx = Mathf.Clamp01(nxCenter * nxCenter) * 36f;
                    float topLimitY = (h - 1f) - archDropPx;
                    if (y > topLimitY) continue;
                    float topFade = Mathf.Clamp01((topLimitY - y) / 10f);

                    float distLeft = x - leftBank;
                    float distRight = rightBank - x;
                    float minSideDist = Mathf.Min(distLeft, distRight);

                    if (minSideDist < -22f) continue;

                    if (minSideDist < -4f)
                    {
                        // Borda externa gramada suave fundindo as margens laterais ao prado
                        float gt = Mathf.Clamp01((minSideDist + 22f) / 18f);
                        Color gc = Color.Lerp(bankGrassLight, bankGrassDark, gt);
                        gc.a = gt * gt * topFade;
                        tex.SetPixel(x, y, gc);
                    }
                    else if (minSideDist < 2f)
                    {
                        // Pequena margem de terra úmida / musgo na linha d'água
                        float et = Mathf.Clamp01((minSideDist + 4f) / 6f);
                        Color ec = Color.Lerp(bankGrassMid, bankEarth, et * 0.68f);
                        ec.a = 0.96f * topFade;
                        tex.SetPixel(x, y, ec);
                    }
                    else if (minSideDist < 8f)
                    {
                        // Espuma delicada e água rasa abraçando as margens laterais
                        float ft = (minSideDist - 2f) / 6f;
                        Color fc = Color.Lerp(foamWhite, shallowCyan, ft);
                        fc.a *= topFade;
                        tex.SetPixel(x, y, fc);
                    }
                    else
                    {
                        float centerFactor = Mathf.Clamp01((minSideDist - 8f) / 56f);
                        float ripple = Mathf.Sin(x * 0.055f + y * 0.14f) * 0.030f;
                        Color c = Color.Lerp(shallowCyan, waterRow, centerFactor);
                        c.r = Mathf.Clamp01(c.r + ripple);
                        c.g = Mathf.Clamp01(c.g + ripple);
                        c.b = Mathf.Clamp01(c.b + ripple);
                        c.a *= topFade;
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            // Juncos e tufinhos de capim ribeirinho orgânicos abraçando as margens laterais esquerda e direita
            for (int side = 0; side < 2; side++)
            {
                for (int r = 0; r < 5; r++)
                {
                    float ny = 0.14f + r * 0.17f;
                    int ry = Mathf.RoundToInt(ny * (h - 1));
                    float perspExpand = (1f - ny) * 38f;
                    int rx = side == 0
                        ? Mathf.RoundToInt(70f - perspExpand + Mathf.Sin(ny * Mathf.PI * 1.6f + 0.4f) * 14f)
                        : Mathf.RoundToInt((w - 71f) + perspExpand - Mathf.Sin(ny * Mathf.PI * 1.5f - 0.3f) * 14f);
                    int lean = (side == 0) ? 7 : -7;
                    DrawCurvedBranch(tex, new Vector2(rx, ry), new Vector2(rx + lean * 0.5f, ry + 12), new Vector2(rx + lean, ry + 22), 2.6f, 0.9f, bankGrassDark, bankGrassLight);
                    DrawCurvedBranch(tex, new Vector2(rx - lean * 0.4f, ry + 2), new Vector2(rx, ry + 14), new Vector2(rx + lean * 0.4f, ry + 25), 2.4f, 0.8f, bankGrassDark, bankGrassMid);
                }
            }

            // Reflexos horizontais luminosos em camadas na superfície do rio
            for (int i = 0; i < 40; i++)
            {
                int rx = 74 + (i * 59) % (w - 170);
                int ry = 12 + (i * 23) % (h - 28);
                int len = 20 + (i * 11) % 36;
                bool bright = (i % 3 == 0);
                Color reflCol = bright ? foamWhite : sparkleBlue;
                float strength = bright ? 0.72f : 0.50f;
                for (int lx = 0; lx < len; lx++)
                {
                    int px = rx + lx;
                    int py = ry + Mathf.RoundToInt(Mathf.Sin(lx * 0.18f + i) * 0.9f);
                    if (px > 66 && px < w - 66 && py > 4 && py < h - 8)
                    {
                        float endFade = Mathf.Sin((lx / (float)Mathf.Max(1, len - 1)) * Mathf.PI);
                        Color cur = tex.GetPixel(px, py);
                        if (cur.a > 0.7f)
                        {
                            tex.SetPixel(px, py, Color.Lerp(cur, reflCol, strength * endFade));
                            if (bright && py + 1 < h - 8)
                            {
                                Color curUp = tex.GetPixel(px, py + 1);
                                if (curUp.a > 0.7f)
                                    tex.SetPixel(px, py + 1, Color.Lerp(curUp, sparkleBlue, 0.32f * endFade));
                            }
                        }
                    }
                }
            }

            // Pedras cinzas musgosas semi-submersas no lago com espuma branca na linha d'água (estilo referência)
            Color lakeRockDark = new Color(0.36f, 0.39f, 0.42f, 1f);
            Color lakeRockMid = new Color(0.52f, 0.55f, 0.57f, 1f);
            Color lakeRockLight = new Color(0.68f, 0.71f, 0.72f, 1f);
            Color mossDark = new Color(0.28f, 0.48f, 0.18f, 1f);
            Color mossLight = new Color(0.48f, 0.70f, 0.24f, 1f);

            int[] rockXs = { 164, 218, 430, 494 };
            int[] rockYs = {
                Mathf.RoundToInt(38 * waterArtYScale),
                Mathf.RoundToInt(44 * waterArtYScale),
                Mathf.RoundToInt(42 * waterArtYScale),
                Mathf.RoundToInt(36 * waterArtYScale)
            };
            int[] rockRxs = { 18, 28, 30, 17 };
            int[] rockRys = { 11, 17, 18, 10 };

            for (int i = 0; i < rockXs.Length; i++)
            {
                int cx = rockXs[i];
                int cy = rockYs[i];
                int rx = rockRxs[i];
                int ry = rockRys[i];

                // Espuma delicada na linha d'água contornando a base da pedra
                FillEllipse(tex, cx, cy - ry + 3, rx + 8, 4, new Color(0.92f, 0.98f, 1f, 0.78f));
                FillEllipse(tex, cx - 4, cy - ry + 1, rx + 4, 2, new Color(0.76f, 0.92f, 0.99f, 0.55f));

                // Corpo arredondado da pedra semi-submersa (recortado reto na linha d'água)
                for (int y = cy - ry + 3; y <= cy + ry + 2; y++)
                {
                    if (y < 2 || y >= h - 2) continue;
                    for (int x = cx - rx - 2; x <= cx + rx + 2; x++)
                    {
                        if (x < 2 || x >= w - 2) continue;
                        float nx = (x - cx) / (float)rx;
                        float ny = (y - (cy - ry + 3)) / (float)(ry * 1.45f);
                        float d = nx * nx + ny * ny;
                        if (d > 1.14f) continue;

                        if (d > 0.96f)
                        {
                            tex.SetPixel(x, y, inkOutline);
                        }
                        else
                        {
                            // Topo musgoso irregular
                            float mossWave = Mathf.Sin(nx * 5.2f + i * 1.7f) * 0.14f;
                            if (ny > 0.54f + mossWave)
                            {
                                Color mc = (ny > 0.74f + mossWave && nx < 0.3f) ? mossLight : mossDark;
                                tex.SetPixel(x, y, mc);
                            }
                            else
                            {
                                Color rc = (nx < -0.25f && ny > 0.25f) ? lakeRockLight
                                    : ((nx > 0.35f || ny < 0.18f) ? lakeRockDark : lakeRockMid);
                                tex.SetPixel(x, y, rc);
                            }
                        }
                    }
                }
            }

            tex.Apply();
            cachedRiver = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 72f);
            return cachedRiver;
        }

        /// <summary>Camada de brilho móvel e reflexos horizontais suaves da correnteza do lago/rio.</summary>
        public static Sprite CreateRiverShimmerSprite()
        {
            if (cachedRiverShimmer != null) return cachedRiverShimmer;
            int w = 520, h = 64;
            Texture2D tex = CreateBlankTex(w, h);
            for (int i = 0; i < 18; i++)
            {
                int rx = 36 + (i * 47) % (w - 110);
                int ry = 10 + (i * 11) % (h - 20);
                int span = 24 + (i * 13) % 30;
                for (int sx = 0; sx < span; sx++)
                {
                    int px = rx + sx;
                    if (px >= w - 20) break;
                    float endFade = Mathf.Sin((sx / (float)Mathf.Max(1, span - 1)) * Mathf.PI);
                    float a = 0.56f * endFade;
                    if (ry >= 2 && ry < h - 2)
                    {
                        tex.SetPixel(px, ry, new Color(0.92f, 0.98f, 1f, a));
                        tex.SetPixel(px, ry + 1, new Color(0.76f, 0.92f, 0.99f, a * 0.45f));
                    }
                }
            }
            tex.Apply();
            cachedRiverShimmer = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 72f);
            return cachedRiverShimmer;
        }

        /// <summary>
        /// Ponte de madeira ilustrada em alta resolução (mesmo traço, contorno escuro e paleta de madeira
        /// de banco_praca.png e barraca_cozinha.png), com a superfície transitável no topo (y = 112 + arch)
        /// e toda a estrutura de vigas, arco e pilares ABAIXO dos pneus da bicicleta!
        /// </summary>
        private static Sprite cachedBridgeApproach;

        /// <summary>Aterro suave de terra batida integrando as cabeceiras da ponte de madeira à faixa de chão da trilha.</summary>
        public static Sprite CreateBridgeApproachApronSprite()
        {
            if (cachedBridgeApproach != null) return cachedBridgeApproach;
            const int w = 160, h = 88;
            Texture2D tex = CreateBlankTex(w, h);

            Color dirtSun = new Color(0.88f, 0.74f, 0.45f, 1f);
            Color dirtWarm = new Color(0.81f, 0.65f, 0.37f, 1f);
            Color dirtShade = new Color(0.66f, 0.50f, 0.28f, 1f);
            Color grassBlend = new Color(0.36f, 0.56f, 0.20f, 0.85f);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - w * 0.5f) / (w * 0.46f);
                    float vy = (y - h * 0.52f) / (h * 0.44f);
                    float d = Mathf.Sqrt(nx * nx + vy * vy);
                    if (d >= 1f) continue;

                    float edgeFade = TerrainHeightProfile.SmoothRange(1f, 0.35f, d);
                    Color c = Color.Lerp(dirtWarm, dirtSun, Mathf.Clamp01(1f - Mathf.Abs(ny - 0.56f) * 2f));
                    if (ny < 0.28f) c = Color.Lerp(grassBlend, dirtShade, ny / 0.28f);
                    c.a = edgeFade * 0.94f;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            cachedBridgeApproach = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 72f);
            return cachedBridgeApproach;
        }

        public static Sprite CreateWoodenBridgeSprite()
        {
            if (cachedBridge != null && cachedBridge.texture != null) return cachedBridge;

            Texture2D bridgeTex = Resources.Load<Texture2D>("Floresta/ponte_madeira");
            if (bridgeTex != null)
            {
                bridgeTex.filterMode = FilterMode.Bilinear;
                bridgeTex.wrapMode = TextureWrapMode.Clamp;
                // 960x304 @ 104 PPU (~9.23u x 2.92u): pivô y=0.48 alinha exatamente o centro das tábuas aos pneus (entrada, topo e saída!)
                float ppu = Mathf.Max(80f, bridgeTex.width / 9.23f);
                cachedBridge = Sprite.Create(
                    bridgeTex,
                    new Rect(0f, 0f, bridgeTex.width, bridgeTex.height),
                    new Vector2(0.5f, 0.48f),
                    ppu,
                    0,
                    SpriteMeshType.FullRect);
                return cachedBridge;
            }

            Sprite loadedSp = Resources.Load<Sprite>("Floresta/ponte_madeira");
            if (loadedSp != null)
            {
                cachedBridge = loadedSp;
                return cachedBridge;
            }

            int w = 640, h = 180;
            Texture2D tex = CreateBlankTex(w, h);

            // Paleta idêntica a banco_praca.png e barraca_cozinha.png
            Color ink = new Color(0.23f, 0.11f, 0.08f, 1f);
            Color woodShadow = new Color(0.46f, 0.24f, 0.11f, 1f);
            Color woodDark = new Color(0.65f, 0.37f, 0.17f, 1f);
            Color woodMid = new Color(0.81f, 0.51f, 0.25f, 1f);
            Color woodLight = new Color(0.91f, 0.65f, 0.36f, 1f);
            Color woodDeck = new Color(0.88f, 0.63f, 0.35f, 1f);
            Color ironDark = new Color(0.20f, 0.18f, 0.24f, 1f);
            Color ironLight = new Color(0.46f, 0.44f, 0.52f, 1f);
            Color stoneDark = new Color(0.62f, 0.57f, 0.50f, 1f);
            Color stoneMid = new Color(0.78f, 0.74f, 0.66f, 1f);
            Color stoneLight = new Color(0.91f, 0.87f, 0.80f, 1f);
            Color baseContactShadow = new Color(0.14f, 0.24f, 0.18f, 0.42f);

            const int archPeakPx = 27; // 27 / 72 PPU = +0.375m no centro da ponte
            const int baseDeckTopY = 112;

            // 1. Dois pilares robustos de carvalho nas cabeceiras com mãos-francesas diagonais (suportes em arco)
            // deixando o vão central do lago livre para destacar a água e as pedras musgosas, como na referência!
            int[] pillars = { 92, w - 92 };
            for (int i = 0; i < pillars.Length; i++)
            {
                int px = pillars[i];
                int dirIn = i == 0 ? 1 : -1;
                float t = Mathf.Clamp01((px - 18f) / (w - 36f));
                int deckY = 82 + Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI) * archPeakPx);

                // Mão-francesa diagonal (trava de madeira ligando o pilar ao arco inferior da ponte)
                for (int step = 0; step <= 48; step++)
                {
                    int bx = px + dirIn * (10 + step);
                    float bt = Mathf.Clamp01((bx - 18f) / (w - 36f));
                    int targetY = 76 + Mathf.RoundToInt(Mathf.Sin(bt * Mathf.PI) * archPeakPx);
                    int startY = 38;
                    int by = Mathf.RoundToInt(Mathf.Lerp(startY, targetY, step / 48f));
                    FillRect(tex, bx - 2, by - 7, bx + 2, by + 7, ink);
                    FillRect(tex, bx - 1, by - 5, bx + 1, by + 5, woodDark);
                    FillRect(tex, bx - 1, by - 2, bx + 1, by + 3, woodMid);
                }

                // Pilar vertical robusto assentado na água com espuma delicada na linha d'água
                FillEllipse(tex, px, 13, 24, 5, new Color(0.92f, 0.98f, 1f, 0.72f));
                FillEllipse(tex, px, 11, 18, 4, baseContactShadow);
                FillRect(tex, px - 15, 11, px + 15, deckY, ink);
                FillRect(tex, px - 12, 13, px + 12, deckY - 1, woodDark);
                FillRect(tex, px - 7, 13, px + 5, deckY - 1, woodMid);
                FillRect(tex, px - 4, 13, px + 1, deckY - 1, woodLight);
                FillRect(tex, px - 12, 13, px + 12, 23, woodShadow);
                FillEllipse(tex, px, 13, 17, 2, new Color(0.94f, 0.99f, 1f, 0.80f));
            }

            // 2. Guarda-corpo rústico traseiro em arco de madeira (atrás da ciclista, sem alterar o piso dos pneus!)
            int[] railPosts = { 56, 150, 250, 390, 490, w - 56 };
            for (int i = 0; i < railPosts.Length; i++)
            {
                int rx = railPosts[i];
                float rt = Mathf.Clamp01((rx - 18f) / (w - 36f));
                int rArch = Mathf.RoundToInt(Mathf.Sin(rt * Mathf.PI) * archPeakPx);
                int postBot = baseDeckTopY + rArch - 2;
                int postTop = Mathf.Min(h - 4, postBot + 34);
                FillRect(tex, rx - 6, postBot, rx + 6, postTop, ink);
                FillRect(tex, rx - 4, postBot, rx + 4, postTop - 2, woodDark);
                FillRect(tex, rx - 2, postBot, rx + 2, postTop - 2, woodMid);
                FillRect(tex, rx - 1, postBot, rx + 1, postTop - 3, woodLight);
                // Capitel arredondado no topo do poste
                FillEllipse(tex, rx, postTop, 7, 3, ink);
                FillEllipse(tex, rx, postTop, 5, 2, woodLight);
            }
            for (int x = 52; x <= w - 52; x++)
            {
                float rt = Mathf.Clamp01((x - 18f) / (w - 36f));
                int rArch = Mathf.RoundToInt(Mathf.Sin(rt * Mathf.PI) * archPeakPx);
                int topRailY = Mathf.Min(h - 8, baseDeckTopY + rArch + 26);
                int midRailY = Mathf.Min(h - 16, baseDeckTopY + rArch + 13);
                FillRect(tex, x, topRailY - 4, x, topRailY + 4, ink);
                FillRect(tex, x, topRailY - 2, x, topRailY + 2, woodMid);
                FillRect(tex, x, topRailY, x, topRailY + 2, woodLight);
                FillRect(tex, x, midRailY - 3, x, midRailY + 3, ink);
                FillRect(tex, x, midRailY - 1, x, midRailY + 1, woodDark);
                FillRect(tex, x, midRailY, x, midRailY + 1, woodMid);
            }

            // 3. Tablado transitável superior (yDeckTop = 112 + arch) e viga lateral esculpida ABAIXO dos pneus!
            for (int x = 18; x < w - 18; x++)
            {
                float t = (x - 18f) / (w - 36f);
                int arch = Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI) * archPeakPx);
                int yFasciaBot = 76 + arch;
                int yFasciaTop = 98 + arch;
                int yDeckTop = baseDeckTopY + arch;

                FillRect(tex, x, yFasciaBot - 2, x, yDeckTop + 2, ink);

                // Piso superior da passarela onde as rodas da bicicleta apoiam (y = 99..112 + arch)
                bool deckPlankSep = (x % 18 == 0);
                for (int y = yFasciaTop + 1; y <= yDeckTop; y++)
                {
                    if (deckPlankSep)
                    {
                        tex.SetPixel(x, y, woodShadow);
                    }
                    else
                    {
                        float dt = (y - yFasciaTop) / (float)(yDeckTop - yFasciaTop);
                        Color dc = Color.Lerp(woodDeck, woodLight, dt * 0.72f);
                        tex.SetPixel(x, y, dc);
                    }
                }
                FillRect(tex, x, yFasciaTop - 1, x, yFasciaTop + 1, ink);

                // Viga lateral inferior com veios de madeira e rebites de ferro forjado
                bool fasciaSep = (x % 36 == 0);
                for (int y = yFasciaBot; y < yFasciaTop; y++)
                {
                    if (fasciaSep)
                    {
                        tex.SetPixel(x, y, ink);
                    }
                    else
                    {
                        float grain = Mathf.Sin(x * 0.06f + y * 0.45f);
                        Color wc = (y > yFasciaTop - 4) ? woodLight : ((y < yFasciaBot + 4 || grain < -0.55f) ? woodDark : woodMid);
                        tex.SetPixel(x, y, wc);
                    }
                }
            }

            // 4. Chapas de madeira reforçadas com rebites metálicos claros ao longo da viga lateral (estilo referência)
            for (int px = 78; px <= w - 78; px += 96)
            {
                float t = (px - 18f) / (w - 36f);
                int arch = Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI) * archPeakPx);
                int bBot = 78 + arch;
                int bTop = 98 + arch;
                FillRect(tex, px - 7, bBot, px + 7, bTop, ink);
                FillRect(tex, px - 5, bBot + 2, px + 5, bTop - 2, woodLight);
                FillRect(tex, px - 5, bBot + 2, px - 2, bTop - 2, woodMid);
                FillCircle(tex, px, bBot + 6, 2, ironDark);
                FillCircle(tex, px, bBot + 6, 1, new Color(0.84f, 0.86f, 0.90f, 1f));
                FillCircle(tex, px, bTop - 6, 2, ironDark);
                FillCircle(tex, px, bTop - 6, 1, new Color(0.84f, 0.86f, 0.90f, 1f));
            }

            // 5. Cabeceiras de pedra cinza musgosa esculpida e encaixe suave de terra nas pontas
            Color trailDirt = new Color(0.84f, 0.71f, 0.48f, 1f);
            Color trailDirtEdge = new Color(0.73f, 0.59f, 0.37f, 1f);
            Color rockGrayDark = new Color(0.40f, 0.42f, 0.44f, 1f);
            Color rockGrayMid = new Color(0.58f, 0.60f, 0.61f, 1f);
            Color rockGrayLight = new Color(0.74f, 0.76f, 0.76f, 1f);
            Color rockMossDark = new Color(0.30f, 0.50f, 0.20f, 1f);
            Color rockMossLight = new Color(0.48f, 0.70f, 0.24f, 1f);
            for (int side = 0; side < 2; side++)
            {
                int cx = side == 0 ? 34 : w - 34;
                int dirOut = side == 0 ? -1 : 1;

                // Rampa discreta de terra compactada ligando o final das tábuas (y=112) à trilha arenosa
                FillEllipse(tex, cx + dirOut * 8, 104, 22, 10, trailDirtEdge);
                FillEllipse(tex, cx + dirOut * 10, 106, 18, 7, trailDirt);

                // Bloco de pedra cinza musgosa de apoio sob a extremidade da ponte
                FillEllipse(tex, cx, 84, 28, 18, ink);
                FillEllipse(tex, cx, 84, 25, 15, rockGrayDark);
                FillEllipse(tex, cx - dirOut * 2, 87, 21, 11, rockGrayMid);
                FillEllipse(tex, cx + dirOut * 2, 91, 13, 6, rockGrayLight);
                // Detalhe sutil de musgo natural no canto superior da pedra
                FillEllipse(tex, cx + dirOut * 7, 94, 11, 5, rockMossDark);
                FillEllipse(tex, cx + dirOut * 8, 96, 7, 3, rockMossLight);

                // Sombra suave de assentamento da cabeceira na margem
                FillEllipse(tex, cx + dirOut * 2, 68, 24, 6, new Color(0.14f, 0.22f, 0.12f, 0.34f));
            }

            tex.Apply();
            // O topo visível da madeira nas cabeceiras (yDeckTop + 2px de contorno = 114) coincide exatamente
            // com o ponto de apoio dos pneus no perfil da trilha (arco de 27 px = +0.375 u no centro).
            cachedBridge = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 114f / (float)h), 72f);
            return cachedBridge;
        }

        /// <summary>Margem natural do rio com pedras polidas sombreadas, taboas aveludadas e flores.</summary>
        public static Sprite CreateRiverBankRocksAndReedsSprite()
        {
            if (cachedRiverBank != null) return cachedRiverBank;
            int w = 128, h = 84;
            Texture2D tex = CreateBlankTex(w, h);

            Color reedDark = new Color(0.16f, 0.44f, 0.20f, 1f);
            Color reedLight = new Color(0.32f, 0.68f, 0.28f, 1f);
            Color cattailDark = new Color(0.36f, 0.20f, 0.10f, 1f);
            Color cattailMid = new Color(0.52f, 0.30f, 0.16f, 1f);
            Color rockDark = new Color(0.38f, 0.42f, 0.46f, 1f);
            Color rockMid = new Color(0.56f, 0.60f, 0.64f, 1f);
            Color rockLight = new Color(0.74f, 0.78f, 0.82f, 1f);

            // Juncos ondulantes e taboas com folhagem suave
            int[] rx = { 26, 42, 58, 82, 102 };
            int[] rh = { 64, 74, 58, 70, 52 };
            for (int i = 0; i < rx.Length; i++)
            {
                int bx = rx[i];
                int topH = rh[i];
                DrawCurvedBranch(tex, new Vector2(bx, 10), new Vector2(bx + (i % 2 == 0 ? 3 : -3), topH * 0.5f),
                    new Vector2(bx + (i % 2 == 0 ? 5 : -4), topH), 2.5f, 1f, reedDark, reedLight);
                if (i % 2 == 0)
                {
                    // Espiga aveludada de taboa
                    FillEllipse(tex, bx + 4, topH - 10, 4, 9, cattailDark);
                    FillEllipse(tex, bx + 3, topH - 10, 2, 7, cattailMid);
                }
            }

            // Pedras de rio polidas com volume 3D suave
            FillEllipse(tex, 44, 22, 22, 14, rockDark);
            FillEllipse(tex, 42, 25, 17, 10, rockMid);
            FillEllipse(tex, 39, 29, 10, 6, rockLight);

            FillEllipse(tex, 84, 18, 19, 12, rockDark);
            FillEllipse(tex, 82, 21, 14, 8, rockMid);
            FillEllipse(tex, 79, 24, 8, 5, rockLight);

            // Florzinhas delicadas não-me-esqueças às margens d'água
            FillCircle(tex, 60, 32, 4, new Color(0.36f, 0.72f, 0.98f, 1f));
            FillCircle(tex, 60, 32, 2, new Color(1f, 0.92f, 0.35f, 1f));

            FillCircle(tex, 98, 28, 4, new Color(1f, 0.62f, 0.78f, 1f));
            FillCircle(tex, 98, 28, 2, new Color(1f, 0.92f, 0.35f, 1f));

            tex.Apply();
            cachedRiverBank = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.15f), 32f);
            return cachedRiverBank;
        }

        /// <summary>Pequeno peixe saltitante do rio.</summary>
        public static Sprite CreateFishSprite()
        {
            if (cachedFish != null) return cachedFish;
            int w = 40, h = 24;
            Texture2D tex = CreateBlankTex(w, h);
            Color body = new Color(0.98f, 0.62f, 0.22f, 1f);
            Color fin = new Color(1f, 0.84f, 0.36f, 1f);
            FillEllipse(tex, 22, 12, 11, 6, body);
            FillTriangle(tex, 4, 18, 4, 6, 13, 12, fin);
            FillCircle(tex, 28, 14, 2, Color.white);
            FillCircle(tex, 29, 14, 1, Color.black);
            tex.Apply();
            cachedFish = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 42f);
            return cachedFish;
        }

        /// <summary>
        /// Arbusto denso do bosque ilustrado em alta resolução (180x116, 105 PPU) com contornos #381A12,
        /// samambaias laterais, tufos de folhas orgânicos e frutinhas silvestres sombreadas.
        /// </summary>
        public static Sprite CreateForestBushSprite()
        {
            if (cachedBush != null) return cachedBush;
            const int S = 2;
            int w = 180 * S, h = 116 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color outline = new Color(0.14f, 0.27f, 0.12f, 0.86f);
            Color flowerInk = new Color(0.28f, 0.18f, 0.14f, 0.55f);
            Color leafDeep = new Color(0.15f, 0.36f, 0.15f, 1f);
            Color leafDark = new Color(0.23f, 0.49f, 0.19f, 1f);
            Color leafMid = new Color(0.36f, 0.64f, 0.24f, 1f);
            Color leafLight = new Color(0.54f, 0.80f, 0.28f, 1f);
            Color leafSun = new Color(0.74f, 0.89f, 0.36f, 1f);

            // 1. Sombra de contato difusa integrando o arbusto à relva
            FillEllipse(tex, 90 * S, 11 * S, 68 * S, 7 * S, new Color(0.13f, 0.24f, 0.11f, 0.26f));

            // 2. Lobos orgânicos de folhagem estilo livro ilustrado (sem círculos pretos internos pesados!)
            DrawOrganicFoliageLobe(tex, 48 * S, 36 * S, 32 * S, 24 * S, leafDark, leafMid, leafDeep);
            DrawOrganicFoliageLobe(tex, 132 * S, 36 * S, 32 * S, 24 * S, leafDark, leafMid, leafDeep);
            DrawOrganicFoliageLobe(tex, 72 * S, 54 * S, 36 * S, 28 * S, leafMid, leafLight, leafDark);
            DrawOrganicFoliageLobe(tex, 110 * S, 52 * S, 36 * S, 28 * S, leafMid, leafLight, leafDark);
            DrawOrganicFoliageLobe(tex, 90 * S, 66 * S, 38 * S, 30 * S, leafMid, leafLight, leafDark);
            DrawOrganicFoliageLobe(tex, 86 * S, 78 * S, 26 * S, 18 * S, leafLight, leafSun, leafMid);
            DrawOrganicFoliageLobe(tex, 56 * S, 52 * S, 22 * S, 16 * S, leafLight, leafSun, leafMid);
            DrawOrganicFoliageLobe(tex, 124 * S, 50 * S, 22 * S, 16 * S, leafLight, leafSun, leafMid);

            // Folhinhas de relva na base quebrando a linha reta inferior
            int[] baseBlades = { 24 * S, 38 * S, 54 * S, 74 * S, 96 * S, 118 * S, 136 * S, 152 * S };
            for (int i = 0; i < baseBlades.Length; i++)
            {
                int lean = (i < 4 ? -7 : 7);
                int bh = (12 + (i % 3) * 4) * S;
                DrawCurvedBranch(tex, new Vector2(baseBlades[i], 10 * S), new Vector2(baseBlades[i] + lean * 0.5f, 10 * S + bh * 0.55f),
                    new Vector2(baseBlades[i] + lean, 10 * S + bh), 2.8f, 0.8f, leafDark, (i % 2 == 0) ? leafLight : leafMid);
            }

            // Contorno externo único e delicado ao redor de toda a silhueta do arbusto
            ApplyStorybookOutline(tex, outline, 2);

            // 3. Florzinhas silvestres delicadas (brancas, amarelas e rosadas) desabrochando no arbusto
            int[] fx = { 48 * S, 74 * S, 106 * S, 130 * S, 90 * S, 62 * S, 116 * S };
            int[] fy = { 44 * S, 68 * S, 60 * S, 42 * S, 46 * S, 34 * S, 36 * S };
            Color[] fCols =
            {
                new Color(0.99f, 0.98f, 0.94f, 1f),
                new Color(1.00f, 0.88f, 0.30f, 1f),
                new Color(0.97f, 0.60f, 0.74f, 1f),
                new Color(0.99f, 0.98f, 0.94f, 1f),
                new Color(1.00f, 0.88f, 0.30f, 1f),
                new Color(0.97f, 0.60f, 0.74f, 1f),
                new Color(0.99f, 0.98f, 0.94f, 1f)
            };
            for (int f = 0; f < fx.Length; f++)
            {
                int cx = fx[f];
                int cy = fy[f];
                Color pCol = fCols[f];
                for (int a = 0; a < 5; a++)
                {
                    float ang = a * Mathf.PI * 2f / 5f + f * 0.5f;
                    int px = cx + Mathf.RoundToInt(Mathf.Cos(ang) * 5.2f);
                    int py = cy + Mathf.RoundToInt(Mathf.Sin(ang) * 4.8f);
                    FillCircle(tex, px, py, 4, flowerInk);
                    FillCircle(tex, px, py, 3, pCol);
                }
                FillCircle(tex, cx, cy, 3, new Color(0.98f, 0.78f, 0.18f, 1f));
            }

            tex.Apply();
            cachedBush = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.08f), 105f * S);
            return cachedBush;
        }

        /// <summary>
        /// Chalé enxaimel de livro ilustrado em alta resolução (440x400, 100 PPU) para a Vila dos Viajantes,
        /// harmonizado com barraca_cozinha.png e banco_praca.png (contornos #3B1C14, telhas em escama,
        /// vigas aparentes de carvalho, alicerce de pedra, porta arqueada e floreiras floridas).
        /// </summary>
        public static Sprite CreateVillageCottageSprite(int variant)
        {
            int key = Mathf.Abs(variant) % 2;
            if (cottageCache.TryGetValue(key, out Sprite cached) && cached != null && cached.texture != null) return cached;

            string resName = key == 0 ? "Floresta/casa_vila_0" : "Floresta/casa_vila_1";
            Texture2D cottageTex = Resources.Load<Texture2D>(resName);
            if (cottageTex != null)
            {
                Texture2D finalTex = cottageTex;
                Texture2D copy = FlorestaSpriteFactory.GetReadableTextureCopy(cottageTex);
                if (copy != null && copy.isReadable)
                {
                    Color[] srcPx = copy.GetPixels();
                    int cw = copy.width;
                    int ch = copy.height;
                    Color[] px = (Color[])srcPx.Clone();
                    int roofMinY = Mathf.RoundToInt(ch * 0.42f);

                    for (int y = 1; y < ch - 1; y++)
                    {
                        int row = y * cw;
                        bool inRoofBand = y >= roofMinY;
                        bool inWindowZone = y < Mathf.RoundToInt(ch * 0.72f);

                        for (int x = 1; x < cw - 1; x++)
                        {
                            Color c = srcPx[row + x];
                            if (c.a < 0.08f) continue;

                            // Remove eventual franja magenta residual nas bordas semitransparentes
                            if (c.a < 0.96f && c.r > c.g * 1.22f && c.b > c.g * 1.22f)
                            {
                                px[row + x] = Color.clear;
                                continue;
                            }

                            // Preserva o contorno externo da silhueta
                            bool isOuterEdge = srcPx[row + x - 1].a < 0.45f || srcPx[row + x + 1].a < 0.45f
                                || srcPx[(y - 1) * cw + x].a < 0.45f || srcPx[(y + 1) * cw + x].a < 0.45f;
                            if (isOuterEdge) continue;

                            // 1) Agrupa telhas em faixas maiores e suaviza contraste interno de pedras/tijolos
                            Color avg = (srcPx[row + x - 1] + srcPx[row + x + 1] + srcPx[row + x] * 2f
                                + srcPx[(y - 1) * cw + x] * 0.5f + srcPx[(y + 1) * cw + x] * 0.5f) / 5f;
                            float lum = (c.r + c.g + c.b) / 3f;
                            bool isInternalLine = lum < 0.34f && ((avg.r + avg.g + avg.b) / 3f) > lum + 0.08f;
                            if (isInternalLine)
                            {
                                // Suaviza linhas finas entre telhas/pedras/tijolos para leitura em massas maiores
                                c = Color.Lerp(c, avg, inRoofBand ? 0.52f : 0.42f);
                            }
                            else
                            {
                                c = Color.Lerp(c, avg, inRoofBand ? 0.42f : 0.28f);
                            }

                            // 2) Reduz o brilho excessivo das janelas iluminadas
                            if (inWindowZone && c.r > 0.84f && c.g > 0.60f && c.b < 0.58f)
                            {
                                Color calmWindow = new Color(0.79f, 0.65f, 0.43f, c.a);
                                c = Color.Lerp(c, calmWindow, 0.44f);
                            }

                            // 3) Ajusta a cor do telhado conforme a variante
                            if (inRoofBand)
                            {
                                float rLum = Mathf.Clamp((c.r + c.g + c.b) / 3f, 0.24f, 0.94f);
                                if (key == 0 && c.r > c.g * 1.40f && c.r > c.b * 1.55f)
                                {
                                    Color softTerracotta = new Color(0.76f * rLum + 0.14f, 0.54f * rLum + 0.12f, 0.44f * rLum + 0.10f, c.a);
                                    c = Color.Lerp(c, softTerracotta, 0.44f);
                                }
                                else if (key == 1 && c.g > c.r * 1.05f && c.g > c.b * 1.10f)
                                {
                                    // Verde acinzentado para separar o telhado da copa das árvores atrás dele
                                    Color slateSage = new Color(rLum * 0.86f + 0.05f, rLum * 0.96f + 0.06f, rLum * 0.92f + 0.06f, c.a);
                                    c = Color.Lerp(c, slateSage, 0.62f);
                                }
                            }

                            // 4) Suaviza contraste das pedras cinzas na base/paredes (key == 1)
                            if (key == 1 && !inRoofBand && Mathf.Abs(c.r - c.g) < 0.08f && Mathf.Abs(c.g - c.b) < 0.09f && lum > 0.26f && lum < 0.68f)
                            {
                                Color softStone = new Color(0.56f, 0.54f, 0.49f, c.a);
                                c = Color.Lerp(c, softStone, 0.30f);
                            }

                            px[row + x] = c;
                        }
                    }

                    copy.SetPixels(px);
                    copy.Apply();
                    finalTex = copy;
                }
                finalTex.filterMode = FilterMode.Bilinear;
                finalTex.wrapMode = TextureWrapMode.Clamp;
                // Proporção harmonizada com carvalhos e barraca (~3.95u de largura) para leitura clara de profundidade
                float ppu = Mathf.Max(140f, finalTex.width / 3.95f);
                Sprite handDrawnSp = Sprite.Create(
                    finalTex,
                    new Rect(0f, 0f, finalTex.width, finalTex.height),
                    new Vector2(0.5f, 0.03f),
                    ppu,
                    0,
                    SpriteMeshType.FullRect);
                cottageCache[key] = handDrawnSp;
                return handDrawnSp;
            }

            Sprite loadedSp = Resources.Load<Sprite>(resName);
            if (loadedSp != null)
            {
                cottageCache[key] = loadedSp;
                return loadedSp;
            }

            int w = 440, h = 400;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.24f, 0.13f, 0.09f, 0.90f);
            Color baseShadeOuter = new Color(0.12f, 0.16f, 0.09f, 0.18f);
            Color baseShadeInner = new Color(0.10f, 0.14f, 0.08f, 0.34f);
            Color woodDark = new Color(0.48f, 0.25f, 0.12f, 1f);
            Color woodMid = new Color(0.71f, 0.43f, 0.21f, 1f);
            Color woodLight = new Color(0.87f, 0.61f, 0.34f, 1f);
            Color stoneDark = new Color(0.54f, 0.50f, 0.45f, 1f);
            Color stoneMid = new Color(0.72f, 0.68f, 0.62f, 1f);
            Color stoneLight = new Color(0.88f, 0.84f, 0.77f, 1f);
            Color glassWarm = new Color(1f, 0.92f, 0.60f, 1f);
            Color glassGlow = new Color(1f, 0.97f, 0.80f, 1f);
            Color grassDark = new Color(0.26f, 0.48f, 0.16f, 1f);
            Color grassLight = new Color(0.48f, 0.72f, 0.24f, 1f);

            Color[] plasterMain =
            {
                new Color(0.98f, 0.93f, 0.81f, 1f), // Creme avelã
                new Color(0.98f, 0.90f, 0.84f, 1f), // Pêssego suave
                new Color(0.95f, 0.94f, 0.86f, 1f)  // Marfim do bosque
            };
            Color[] plasterShadow =
            {
                new Color(0.90f, 0.82f, 0.68f, 1f),
                new Color(0.90f, 0.79f, 0.72f, 1f),
                new Color(0.85f, 0.83f, 0.73f, 1f)
            };
            Color[] roofDarkCols =
            {
                new Color(0.64f, 0.23f, 0.18f, 1f), // Terracota escuro
                new Color(0.56f, 0.31f, 0.16f, 1f), // Castanho cedro
                new Color(0.26f, 0.44f, 0.34f, 1f)  // Verde musgo alpino
            };
            Color[] roofMidCols =
            {
                new Color(0.82f, 0.34f, 0.26f, 1f),
                new Color(0.75f, 0.45f, 0.24f, 1f),
                new Color(0.36f, 0.58f, 0.43f, 1f)
            };
            Color[] roofLightCols =
            {
                new Color(0.94f, 0.50f, 0.39f, 1f),
                new Color(0.89f, 0.60f, 0.35f, 1f),
                new Color(0.50f, 0.72f, 0.55f, 1f)
            };
            Color[] shutterCols =
            {
                new Color(0.32f, 0.58f, 0.38f, 1f),
                new Color(0.84f, 0.42f, 0.45f, 1f),
                new Color(0.78f, 0.54f, 0.24f, 1f)
            };

            Color wallCol = plasterMain[key];
            Color wallShad = plasterShadow[key];
            Color rDark = roofDarkCols[key];
            Color rMid = roofMidCols[key];
            Color rLight = roofLightCols[key];
            Color shutterCol = shutterCols[key];

            // 0. Sombra de contato difusa em duas camadas ancorando o alicerce do chalé na margem
            FillEllipse(tex, 220, 13, 184, 12, baseShadeOuter);
            FillEllipse(tex, 220, 14, 166, 7, baseShadeInner);

            // 1. Chaminé de tijolos rústicos com contorno #3B1C14 e fumaça suave
            int chimX0 = 304, chimX1 = 354, chimY0 = 236, chimY1 = 358;
            FillRect(tex, chimX0 - 3, chimY0, chimX1 + 3, chimY1 + 3, ink);
            FillRect(tex, chimX0, chimY0, chimX1, chimY1, new Color(0.68f, 0.33f, 0.25f, 1f));
            for (int by = chimY0 + 14; by < chimY1 - 10; by += 14)
            {
                FillRect(tex, chimX0, by, chimX1, by + 2, ink);
                int brickOffset = ((by / 14) % 2 == 0) ? 16 : 28;
                FillRect(tex, chimX0 + brickOffset, by - 12, chimX0 + brickOffset + 2, by, ink);
            }
            // Topo de pedra da chaminé
            FillRect(tex, chimX0 - 8, chimY1 - 12, chimX1 + 8, chimY1 + 6, ink);
            FillRect(tex, chimX0 - 5, chimY1 - 9, chimX1 + 5, chimY1 + 3, stoneMid);
            FillRect(tex, chimX0 - 5, chimY1 - 1, chimX1 + 5, chimY1 + 3, stoneLight);
            FillEllipse(tex, 334, 375, 16, 10, new Color(1f, 0.99f, 0.96f, 0.72f));
            FillEllipse(tex, 352, 388, 12, 8, new Color(1f, 0.99f, 0.96f, 0.48f));

            // 2. Corpo de alvenaria e reboco creme com sombra sob o beiral
            int wallX0 = 58, wallX1 = 382, wallY0 = 16, wallY1 = 212;
            FillRect(tex, wallX0 - 4, wallY0 - 3, wallX1 + 4, wallY1 + 3, ink);
            FillRect(tex, wallX0, wallY0, wallX1, wallY1, wallCol);
            FillRect(tex, wallX0, wallY1 - 18, wallX1, wallY1, wallShad);

            // 3. Alicerce de pedras esculpidas na base (y = 16..52)
            FillRect(tex, wallX0 - 8, wallY0 - 3, wallX1 + 8, 54, ink);
            FillRect(tex, wallX0 - 5, wallY0, wallX1 + 5, 51, stoneDark);
            int[] stoneWidths = { 42, 54, 38, 48, 52, 44, 50 };
            int curSX = wallX0 - 2;
            for (int i = 0; i < stoneWidths.Length && curSX < wallX1; i++)
            {
                int sw = Mathf.Min(stoneWidths[i], wallX1 - curSX);
                FillRect(tex, curSX + 2, wallY0 + 3, curSX + sw - 2, 31, stoneMid);
                FillRect(tex, curSX + 4, 22, curSX + sw - 4, 30, stoneLight);
                FillRect(tex, curSX + 6, 35, Mathf.Min(wallX1 - 2, curSX + sw + 10), 48, stoneMid);
                FillRect(tex, curSX + 8, 41, Mathf.Min(wallX1 - 4, curSX + sw + 8), 47, stoneLight);
                curSX += sw + 2;
            }

            // 4. Vigas de madeira enxaimel (Half-timbered oak beams)
            // Pilares verticais
            int[] pillarsX = { wallX0, 162, 278, wallX1 - 14 };
            for (int i = 0; i < pillarsX.Length; i++)
            {
                int px = pillarsX[i];
                FillRect(tex, px - 2, 51, px + 16, wallY1, ink);
                FillRect(tex, px, 53, px + 14, wallY1 - 2, woodDark);
                FillRect(tex, px + 2, 53, px + 11, wallY1 - 2, woodMid);
                FillRect(tex, px + 3, 53, px + 6, wallY1 - 2, woodLight);
            }
            // Viga horizontal central e superior
            FillRect(tex, wallX0, 196, wallX1, 212, ink);
            FillRect(tex, wallX0 + 2, 199, wallX1 - 2, 209, woodMid);
            FillRect(tex, wallX0 + 2, 205, wallX1 - 2, 209, woodLight);

            // Escoras diagonais enxaimel nas laterais
            DrawCurvedBranch(tex, new Vector2(wallX0 + 14, 128), new Vector2(114, 162), new Vector2(160, 198), 6f, 6f, ink, woodMid);
            DrawCurvedBranch(tex, new Vector2(wallX1 - 14, 128), new Vector2(326, 162), new Vector2(280, 198), 6f, 6f, ink, woodMid);

            // 5. Telhado em duas águas com telhas escamadas e empena de madeira esculpida
            int roofBaseY = 204;
            int roofPeakY = 368;
            int centerX = w / 2;
            for (int y = roofBaseY; y <= roofPeakY; y++)
            {
                float rt = (y - roofBaseY) / (float)(roofPeakY - roofBaseY);
                // Leve curvatura côncava acolhedora de livro de histórias
                float curve = Mathf.Pow(1f - rt, 0.90f);
                int halfSpan = Mathf.RoundToInt(curve * 196f);
                int xLeft = centerX - halfSpan;
                int xRight = centerX + halfSpan;

                FillRect(tex, xLeft - 4, y, xRight + 4, y, ink);

                int rowIdx = (y - roofBaseY) / 18;
                int rowLocalY = (y - roofBaseY) % 18;
                for (int x = xLeft; x <= xRight; x++)
                {
                    int tileShift = (rowIdx % 2 == 0) ? 0 : 13;
                    int tileLocalX = (x + tileShift) % 26;
                    bool isTileBorder = (rowLocalY <= 2) || (tileLocalX <= 1 && rowLocalY < 14);
                    Color tc;
                    if (isTileBorder)
                        tc = ink;
                    else if (rowLocalY < 6)
                        tc = rDark;
                    else if (rowLocalY > 13)
                        tc = rLight;
                    else
                        tc = rMid;
                    tex.SetPixel(x, y, tc);
                }
            }

            // Beirais de madeira esculpidos (bargeboards) acompanhando o telhado
            DrawCurvedBranch(tex, new Vector2(centerX - 200, roofBaseY - 4), new Vector2(centerX - 96, 286), new Vector2(centerX, roofPeakY + 6), 8f, 7f, ink, woodLight);
            DrawCurvedBranch(tex, new Vector2(centerX + 200, roofBaseY - 4), new Vector2(centerX + 96, 286), new Vector2(centerX, roofPeakY + 6), 8f, 7f, ink, woodLight);
            FillCircle(tex, centerX, roofPeakY + 8, 10, ink);
            FillCircle(tex, centerX, roofPeakY + 8, 7, woodLight);

            // Janelinha redonda do sótão no centro do telhado
            int atticY = 278;
            FillCircle(tex, centerX, atticY, 26, ink);
            FillCircle(tex, centerX, atticY, 22, woodMid);
            FillCircle(tex, centerX, atticY, 17, glassWarm);
            FillCircle(tex, centerX - 4, atticY + 4, 8, glassGlow);
            FillRect(tex, centerX - 18, atticY - 2, centerX + 18, atticY + 2, ink);
            FillRect(tex, centerX - 2, atticY - 18, centerX + 2, atticY + 18, ink);

            // 6. Porta central arqueada de tábuas de carvalho com degrau de pedra e puxador de latão
            int doorX0 = 186, doorX1 = 254, doorY0 = 26, doorY1 = 152;
            FillRect(tex, doorX0 - 8, doorY0 - 3, doorX1 + 8, doorY1 + 4, ink);
            FillRect(tex, doorX0 - 5, doorY0, doorX1 + 5, doorY1 + 1, woodLight);
            FillCircle(tex, centerX, doorY1 - 12, 37, ink);
            FillCircle(tex, centerX, doorY1 - 12, 34, woodLight);

            FillRect(tex, doorX0, doorY0, doorX1, doorY1 - 10, ink);
            FillCircle(tex, centerX, doorY1 - 12, 31, ink);
            FillRect(tex, doorX0 + 3, doorY0 + 2, doorX1 - 3, doorY1 - 10, woodMid);
            FillCircle(tex, centerX, doorY1 - 12, 28, woodMid);

            // Tábuas verticais da porta e ferragens
            for (int px = doorX0 + 16; px < doorX1 - 8; px += 16)
                FillRect(tex, px, doorY0 + 3, px + 2, doorY1 + 8, ink);
            FillRect(tex, doorX0 + 4, 62, doorX0 + 26, 68, ink);
            FillRect(tex, doorX0 + 4, 122, doorX0 + 26, 128, ink);
            // Janelinha de coração/círculo na porta e maçaneta dourada
            FillCircle(tex, centerX, 132, 10, ink);
            FillCircle(tex, centerX, 132, 7, glassWarm);
            FillCircle(tex, doorX1 - 12, 88, 6, ink);
            FillCircle(tex, doorX1 - 12, 88, 4, new Color(1f, 0.84f, 0.25f, 1f));

            // Degrau de pedra acolhedor na entrada
            FillRect(tex, doorX0 - 16, 12, doorX1 + 16, 28, ink);
            FillRect(tex, doorX0 - 13, 15, doorX1 + 13, 25, stoneLight);

            // 7. Duas janelas iluminadas com venezianas (shutters) e floreiras transbordando flores
            int[] winCentersX = { 114, 326 };
            for (int i = 0; i < winCentersX.Length; i++)
            {
                int wx = winCentersX[i];
                int wy0 = 96, wy1 = 166;
                int halfW = 26;

                // Venezianas laterais
                FillRect(tex, wx - halfW - 18, wy0 - 2, wx - halfW - 2, wy1 + 2, ink);
                FillRect(tex, wx - halfW - 15, wy0 + 1, wx - halfW - 4, wy1 - 1, shutterCol);
                FillRect(tex, wx + halfW + 2, wy0 - 2, wx + halfW + 18, wy1 + 2, ink);
                FillRect(tex, wx + halfW + 4, wy0 + 1, wx + halfW + 15, wy1 - 1, shutterCol);

                // Moldura de madeira e vidro iluminado
                FillRect(tex, wx - halfW - 4, wy0 - 4, wx + halfW + 4, wy1 + 4, ink);
                FillRect(tex, wx - halfW - 1, wy0 - 1, wx + halfW + 1, wy1 + 1, woodLight);
                FillRect(tex, wx - halfW + 3, wy0 + 3, wx + halfW - 3, wy1 - 3, glassWarm);
                FillRect(tex, wx - halfW + 6, wy0 + 18, wx - 4, wy1 - 6, glassGlow);

                // Caixilhos cruzados
                FillRect(tex, wx - 2, wy0 + 2, wx + 2, wy1 - 2, ink);
                FillRect(tex, wx - halfW + 2, (wy0 + wy1) / 2 - 2, wx + halfW - 2, (wy0 + wy1) / 2 + 2, ink);

                // Floreira de madeira esculpida sob a janela
                FillRect(tex, wx - halfW - 10, wy0 - 22, wx + halfW + 10, wy0 - 2, ink);
                FillRect(tex, wx - halfW - 7, wy0 - 19, wx + halfW + 7, wy0 - 5, woodMid);
                FillRect(tex, wx - halfW - 7, wy0 - 9, wx + halfW + 7, wy0 - 5, woodLight);

                // Folhagem e flores coloridas na floreira
                for (int fx = wx - halfW - 2; fx <= wx + halfW + 2; fx += 11)
                {
                    FillCircle(tex, fx, wy0 - 1, 8, ink);
                    FillCircle(tex, fx, wy0 - 1, 6, grassDark);
                    FillCircle(tex, fx - 1, wy0 + 1, 4, grassLight);
                    Color fCol = ((fx / 11) % 3 == 0)
                        ? new Color(1f, 0.44f, 0.64f, 1f)
                        : (((fx / 11) % 3 == 1) ? new Color(1f, 0.88f, 0.24f, 1f) : new Color(0.56f, 0.78f, 1f, 1f));
                    FillCircle(tex, fx, wy0 + 4, 6, ink);
                    FillCircle(tex, fx, wy0 + 4, 4, fCol);
                    FillCircle(tex, fx, wy0 + 4, 1, Color.white);
                }
            }

            // 8. Vegetação orgânica assimétrica na base integrando o chalé ao gramado (sem almofadas repetitivas)
            (int bx, int rx, int ry)[] baseTufts =
            {
                (54, 24, 10),
                (76, 15, 7),
                (160, 18, 8),
                (282, 19, 8),
                (366, 16, 7),
                (386, 23, 10)
            };
            for (int i = 0; i < baseTufts.Length; i++)
            {
                int bx = baseTufts[i].bx;
                int rx = baseTufts[i].rx;
                int ry = baseTufts[i].ry;
                FillEllipse(tex, bx, 18, rx, ry, grassDark);
                FillEllipse(tex, bx - 2, 20, Mathf.Max(6, (int)(rx * 0.65f)), Mathf.Max(4, ry - 3), grassLight);
            }
            int[] cottageBlades = { 42, 64, 86, 152, 170, 274, 292, 358, 378, 398 };
            for (int i = 0; i < cottageBlades.Length; i++)
            {
                int gx = cottageBlades[i];
                int lean = (i % 2 == 0 ? -5 : 5);
                int gh = 14 + (i % 3) * 5;
                DrawCurvedBranch(tex, new Vector2(gx, 14), new Vector2(gx + lean * 0.5f, 14 + gh * 0.55f),
                    new Vector2(gx + lean, 14 + gh), 2.4f, 0.9f, grassDark, grassLight);
            }
            FillCircle(tex, 52, 23, 3, new Color(1f, 0.88f, 0.28f, 1f));
            FillCircle(tex, 72, 21, 3, new Color(1f, 0.54f, 0.70f, 1f));
            FillCircle(tex, 370, 21, 3, new Color(1f, 0.88f, 0.28f, 1f));
            FillCircle(tex, 390, 23, 3, new Color(0.98f, 0.96f, 0.90f, 1f));

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 14f / (float)h), 100f);
            cottageCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Poste de ferro forjado estilo livro ilustrado (160x360, 115 PPU) harmonizado com banco_praca.png,
        /// com lanterna hexagonal aquecida, arabescos e cestinha de flores suspensa.
        /// </summary>
        public static Sprite CreateVillageLampSprite()
        {
            if (cachedLamp != null) return cachedLamp;
            int w = 160, h = 360;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.16f, 0.10f, 0.12f, 1f);
            Color ironDark = new Color(0.22f, 0.22f, 0.28f, 1f);
            Color ironMid = new Color(0.36f, 0.37f, 0.44f, 1f);
            Color ironHighlight = new Color(0.56f, 0.58f, 0.66f, 1f);
            Color brass = new Color(0.92f, 0.72f, 0.28f, 1f);
            Color warmHalo = new Color(1f, 0.88f, 0.42f, 0.26f);
            Color glassWarm = new Color(1f, 0.90f, 0.48f, 0.96f);
            Color glassCore = new Color(1f, 0.98f, 0.82f, 1f);
            Color grassDark = new Color(0.26f, 0.48f, 0.16f, 1f);
            Color grassLight = new Color(0.48f, 0.72f, 0.24f, 1f);

            int cx = w / 2;

            // 1. Halo luminoso suave ao redor da lanterna superior
            for (int y = 228; y <= 346; y++)
            {
                for (int x = cx - 58; x <= cx + 58; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, 286f)) / 56f;
                    if (d <= 1f)
                    {
                        float a = Mathf.Pow(1f - d, 1.8f) * warmHalo.a;
                        tex.SetPixel(x, y, new Color(warmHalo.r, warmHalo.g, warmHalo.b, a));
                    }
                }
            }

            // 2. Pedestal moldado em ferro fundido na base + tufos de grama
            FillEllipse(tex, cx, 16, 30, 9, ink);
            FillEllipse(tex, cx, 16, 27, 7, grassDark);
            FillEllipse(tex, cx - 4, 18, 18, 5, grassLight);

            FillRect(tex, cx - 22, 16, cx + 22, 34, ink);
            FillRect(tex, cx - 19, 19, cx + 19, 31, ironDark);
            FillRect(tex, cx - 15, 21, cx + 8, 29, ironMid);

            FillRect(tex, cx - 15, 34, cx + 15, 64, ink);
            FillRect(tex, cx - 12, 37, cx + 12, 61, ironDark);
            FillRect(tex, cx - 8, 37, cx + 3, 61, ironMid);
            FillRect(tex, cx - 5, 39, cx - 1, 59, ironHighlight);

            // Anel ornamental de latão
            FillRect(tex, cx - 14, 62, cx + 14, 72, ink);
            FillRect(tex, cx - 11, 64, cx + 11, 70, brass);

            // 3. Coluna central afilada com frisos verticais
            FillRect(tex, cx - 8, 72, cx + 8, 246, ink);
            FillRect(tex, cx - 5, 72, cx + 5, 246, ironDark);
            FillRect(tex, cx - 3, 72, cx + 2, 246, ironMid);
            FillRect(tex, cx - 2, 72, cx, 246, ironHighlight);

            // Anel e braço transversal de ferro forjado com cestinha de flores
            FillRect(tex, cx - 13, 212, cx + 13, 222, ink);
            FillRect(tex, cx - 10, 214, cx + 10, 220, brass);
            DrawCurvedBranch(tex, new Vector2(cx + 6, 196), new Vector2(cx + 28, 218), new Vector2(cx + 42, 212), 4f, 3f, ink, ironMid);
            DrawCurvedBranch(tex, new Vector2(cx - 6, 196), new Vector2(cx - 24, 214), new Vector2(cx - 32, 208), 4f, 3f, ink, ironMid);

            // Cestinha florida pendurada no braço direito
            int bx = cx + 40, by = 188;
            FillRect(tex, bx - 1, by + 8, bx + 1, 210, ink);
            FillEllipse(tex, bx, by, 14, 10, ink);
            FillEllipse(tex, bx, by, 11, 7, new Color(0.72f, 0.45f, 0.22f, 1f));
            FillCircle(tex, bx - 6, by + 5, 6, grassDark);
            FillCircle(tex, bx + 6, by + 5, 6, grassLight);
            FillCircle(tex, bx, by + 7, 6, new Color(1f, 0.46f, 0.66f, 1f));
            FillCircle(tex, bx - 6, by + 6, 4, new Color(1f, 0.88f, 0.26f, 1f));
            FillCircle(tex, bx + 6, by + 6, 4, new Color(0.58f, 0.80f, 1f, 1f));

            // 4. Lanterna de vidro aquecida no topo
            FillRect(tex, cx - 18, 244, cx + 18, 254, ink);
            FillRect(tex, cx - 15, 246, cx + 15, 252, ironMid);

            // Corpo de vidro trapezoidal iluminado
            for (int y = 254; y <= 308; y++)
            {
                float t = (y - 254f) / 54f;
                int halfW = Mathf.RoundToInt(Mathf.Lerp(16f, 24f, t));
                FillRect(tex, cx - halfW - 3, y, cx + halfW + 3, y, ink);
                FillRect(tex, cx - halfW, y, cx + halfW, y, glassWarm);
                int coreW = Mathf.Max(4, halfW - 7);
                FillRect(tex, cx - coreW, y, cx + coreW, y, glassCore);
                // Grades verticais da lanterna
                tex.SetPixel(cx - halfW / 2, y, ink);
                tex.SetPixel(cx + halfW / 2, y, ink);
            }

            // Chapéu cônico de ferro forjado e pináculo
            FillRect(tex, cx - 30, 308, cx + 30, 316, ink);
            FillRect(tex, cx - 27, 310, cx + 27, 314, ironMid);
            FillTriangle(tex, cx - 26, 316, cx + 26, 316, cx, 342, ink);
            FillTriangle(tex, cx - 22, 317, cx + 22, 317, cx, 338, ironDark);
            FillTriangle(tex, cx - 16, 317, cx + 4, 317, cx, 336, ironMid);
            FillCircle(tex, cx, 344, 6, ink);
            FillCircle(tex, cx, 344, 4, brass);

            tex.Apply();
            cachedLamp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 14f / (float)h), 115f);
            return cachedLamp;
        }

        /// <summary>
        /// Placa de madeira esculpida de marco de distância (km) estilo 2D Cartoon/Storybook unificado
        /// (360x400, 190 PPU — contorno #2B1812 com espessura de mundo padronizada em ~0.02u igual à protagonista).
        /// </summary>
        public static Sprite CreateDistanceSignSprite()
        {
            if (cachedSign != null) return cachedSign;
            const int S = 2;
            int w = 180 * S, h = 200 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.17f, 0.095f, 0.07f, 1f);
            Color postDark = new Color(0.50f, 0.28f, 0.14f, 1f);
            Color postMid = new Color(0.69f, 0.43f, 0.22f, 1f);
            Color boardDark = new Color(0.75f, 0.51f, 0.27f, 1f);
            Color boardMid = new Color(0.88f, 0.67f, 0.41f, 1f);
            Color boardLight = new Color(0.95f, 0.80f, 0.55f, 1f);
            Color iron = new Color(0.24f, 0.22f, 0.28f, 1f);
            Color grassDark = new Color(0.24f, 0.48f, 0.18f, 1f);
            Color grassLight = new Color(0.48f, 0.74f, 0.26f, 1f);

            int cx = w / 2;
            int o = 4; // 4px @ 190 PPU ≈ 0.021 world units (mesma espessura de traço de girl_bike.png!)

            // Tufos de grama e florzinha na base do poste
            FillEllipse(tex, cx, 16 * S, 27 * S + o, 8 * S + o, ink);
            FillEllipse(tex, cx, 16 * S, 27 * S, 8 * S, grassDark);
            FillEllipse(tex, cx - 4 * S, 18 * S, 18 * S, 5 * S, grassLight);
            FillCircle(tex, cx + 14 * S, 20 * S, 4 * S + 2, ink);
            FillCircle(tex, cx + 14 * S, 20 * S, 4 * S, new Color(1f, 0.88f, 0.26f, 1f));

            // Poste central de carvalho
            FillRect(tex, cx - 9 * S - o, 16 * S, cx + 9 * S + o, 181 * S + o, ink);
            FillRect(tex, cx - 9 * S, 18 * S, cx + 9 * S, 181 * S, postDark);
            FillRect(tex, cx - 6 * S, 18 * S, cx + 4 * S, 181 * S, postMid);
            FillCircle(tex, cx, 184 * S, 8 * S + o, ink);
            FillCircle(tex, cx, 184 * S, 8 * S, boardMid);

            // Tabuleta principal chanfrada com contorno #2B1812 e veios suaves
            int bx0 = 18 * S, bx1 = w - 18 * S, by0 = 96 * S, by1 = 168 * S;
            FillRect(tex, bx0 - o, by0 - o, bx1 + o, by1 + o, ink);
            FillRect(tex, bx0, by0, bx1, by1, boardDark);
            FillRect(tex, bx0 + 5 * S, by0 + 5 * S, bx1 - 5 * S, by1 - 5 * S, boardMid);
            FillRect(tex, bx0 + 8 * S, by0 + 10 * S, bx1 - 8 * S, by1 - 8 * S, boardLight);
            FillRect(tex, bx0 + 6 * S, (by0 + by1) / 2, bx1 - 6 * S, (by0 + by1) / 2 + 2, boardDark);

            // Cantoneiras de ferro forjado
            FillRect(tex, bx0 + 2 * S, by1 - 10 * S, bx0 + 14 * S, by1 - 2 * S, ink);
            FillRect(tex, bx1 - 14 * S, by1 - 10 * S, bx1 - 2 * S, by1 - 2 * S, ink);
            FillRect(tex, bx0 + 4 * S, by1 - 8 * S, bx0 + 12 * S, by1 - 4 * S, iron);
            FillRect(tex, bx1 - 12 * S, by1 - 8 * S, bx1 - 4 * S, by1 - 4 * S, iron);

            tex.Apply();
            cachedSign = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, (14f * S) / (float)h), 95f * S);
            return cachedSign;
        }

        /// <summary>
        /// Guirlanda e bandeirolas artesanais do bosque (560x110, 72 PPU) com contornos #3B1C14,
        /// paleta acolhedora harmonizada com o toldo de barraca_cozinha.png, folhinhas de hera e lanterninhas.
        /// </summary>
        public static Sprite CreateVillageBuntingSprite()
        {
            if (cachedBunting != null) return cachedBunting;
            int w = 560, h = 110;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.23f, 0.11f, 0.08f, 1f);
            Color ropeMid = new Color(0.58f, 0.36f, 0.18f, 1f);
            Color leafDark = new Color(0.24f, 0.48f, 0.18f, 1f);
            Color leafLight = new Color(0.46f, 0.72f, 0.26f, 1f);
            Color lanternGlow = new Color(1f, 0.92f, 0.48f, 0.35f);
            Color lanternCore = new Color(1f, 0.96f, 0.72f, 1f);

            // Paleta orgânica de livro ilustrado (mesmos tons do toldo de barraca_cozinha.png e flores do bosque)
            Color[] flagBase =
            {
                new Color(0.92f, 0.44f, 0.46f, 1f), // Rosa coral do toldo
                new Color(0.98f, 0.92f, 0.78f, 1f), // Creme linho do toldo
                new Color(0.95f, 0.74f, 0.32f, 1f), // Amarelo mel dourado
                new Color(0.46f, 0.74f, 0.44f, 1f), // Verde sálvia
                new Color(0.48f, 0.76f, 0.90f, 1f)  // Azul céu suave
            };
            Color[] flagHighlight =
            {
                new Color(0.98f, 0.62f, 0.62f, 1f),
                new Color(1.00f, 0.97f, 0.90f, 1f),
                new Color(0.99f, 0.86f, 0.52f, 1f),
                new Color(0.64f, 0.86f, 0.58f, 1f),
                new Color(0.68f, 0.88f, 0.98f, 1f)
            };

            // 1. Corda trançada em arco catenário suave com contorno escuro
            for (int x = 14; x < w - 14; x++)
            {
                float t = (x - 14f) / (w - 28f);
                int y = Mathf.RoundToInt(92f - Mathf.Sin(t * Mathf.PI) * 28f);
                FillRect(tex, x, y - 3, x, y + 3, ink);
                FillRect(tex, x, y - 1, x, y + 1, ropeMid);

                // Folhinhas de hera ao longo da corda
                if (x % 24 == 0)
                {
                    FillEllipse(tex, x, y + 3, 6, 3, ink);
                    FillEllipse(tex, x, y + 3, 4, 2, leafLight);
                }
            }

            // 2. 11 bandeirolas de tecido contornadas + pequenas lanternas douradas intercaladas
            int numFlags = 11;
            for (int i = 0; i < numFlags; i++)
            {
                int cx = 42 + i * 47;
                float t = (cx - 14f) / (w - 28f);
                int topY = Mathf.RoundToInt(92f - Mathf.Sin(t * Mathf.PI) * 28f);
                int botY = topY - 44;
                int halfW = 17;

                Color fCol = flagBase[i % flagBase.Length];
                Color fHigh = flagHighlight[i % flagHighlight.Length];

                // Contorno escuro #3B1C14 e preenchimento sombreado da bandeirola
                FillTriangle(tex, cx - halfW - 3, topY, cx + halfW + 3, topY, cx, botY - 4, ink);
                FillTriangle(tex, cx - halfW, topY - 2, cx + halfW, topY - 2, cx, botY, fCol);
                FillTriangle(tex, cx - halfW + 4, topY - 4, cx + 2, topY - 4, cx - 2, botY + 8, fHigh);

                // Pequena flor/estrela estampada no centro da bandeirola
                FillCircle(tex, cx, topY - 16, 3, new Color(1f, 0.97f, 0.88f, 0.9f));

                // Lanterninha aconchegante entre as bandeirolas
                if (i < numFlags - 1 && i % 2 == 1)
                {
                    int lx = cx + 23;
                    float lt = (lx - 14f) / (w - 28f);
                    int ly = Mathf.RoundToInt(92f - Mathf.Sin(lt * Mathf.PI) * 28f) - 10;
                    FillCircle(tex, lx, ly, 12, lanternGlow);
                    FillCircle(tex, lx, ly, 6, ink);
                    FillCircle(tex, lx, ly, 4, lanternCore);
                }
            }

            tex.Apply();
            cachedBunting = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 72f);
            return cachedBunting;
        }

        // ─── Plano 2 (Fundo Intermediário) e Plano 4 (Primeiro Plano) ─

        /// <summary>Bosque intermediário de pinheiros e árvores com tom atmosférico de profundidade.</summary>
        /// <summary>
        /// Aplica um contorno uniforme estilo 2D Cartoon/Storybook ao redor de sprites procedurais de árvores/props.
        /// </summary>
        private static void ApplyStorybookOutline(Texture2D tex, Color outlineCol, int thickness)
        {
            int w = tex.width, h = tex.height;
            Color[] src = tex.GetPixels();
            Color[] dst = (Color[])src.Clone();

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (src[idx].a > 0.35f) continue;

                    float maxNeighbor = 0f;
                    for (int dy = -thickness; dy <= thickness; dy++)
                    {
                        int ny = y + dy;
                        if (ny < 0 || ny >= h) continue;
                        for (int dx = -thickness; dx <= thickness; dx++)
                        {
                            int nx = x + dx;
                            if (nx < 0 || nx >= w) continue;
                            if (dx * dx + dy * dy > thickness * thickness + 1) continue;
                            float na = src[ny * w + nx].a;
                            if (na > maxNeighbor) maxNeighbor = na;
                        }
                    }

                    if (maxNeighbor > 0.35f)
                    {
                        dst[idx] = new Color(outlineCol.r, outlineCol.g, outlineCol.b, outlineCol.a * maxNeighbor);
                    }
                }
            }
            tex.SetPixels(dst);
        }

        public static Sprite CreateMidgroundTreeClusterSprite(int variant)
        {
            int key = Mathf.Abs(variant) % 4;
            if (midTreeCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            // Resolução dobrada (360x300 @ 52 PPU) com contornos limpos estilo 2D Cartoon/Storybook
            const int S = 2;
            int w = 180 * S, h = 150 * S;
            Texture2D tex = CreateBlankTex(w, h);
            Color trunkDark = new Color(0.36f, 0.22f, 0.13f, 0.98f);
            Color trunkMid  = new Color(0.54f, 0.34f, 0.19f, 0.98f);
            Color outlineCol = (key == 3)
                ? new Color(0.10f, 0.14f, 0.30f, 0.92f)
                : new Color(0.14f, 0.24f, 0.15f, 0.92f);

            if (key == 0)
            {
                // Dois Pinheiros 2D Cartoon/Storybook harmonizados com bg_floresta.png
                Color pineDark1  = new Color(0.14f, 0.40f, 0.25f, 0.98f);
                Color pineMid1   = new Color(0.22f, 0.54f, 0.31f, 0.98f);
                Color pineLight1 = new Color(0.36f, 0.68f, 0.36f, 0.98f);
                FillRect(tex, 46 * S, 6 * S, 52 * S, 54 * S, trunkDark);
                DrawPineBranchTier(tex, 49 * S, 44 * S, 38 * S, 22 * S, pineDark1, pineMid1, pineLight1);
                DrawPineBranchTier(tex, 49 * S, 64 * S, 32 * S, 20 * S, pineDark1, pineMid1, pineLight1);
                DrawPineBranchTier(tex, 49 * S, 82 * S, 24 * S, 18 * S, pineDark1, pineMid1, pineLight1);
                DrawPineBranchTier(tex, 49 * S, 98 * S, 16 * S, 16 * S, pineDark1, pineMid1, pineLight1);
                DrawPineBranchTier(tex, 49 * S, 112 * S, 10 * S, 14 * S, pineDark1, pineMid1, pineLight1);

                Color pineDark2  = new Color(0.17f, 0.46f, 0.28f, 0.98f);
                Color pineMid2   = new Color(0.27f, 0.60f, 0.34f, 0.98f);
                Color pineLight2 = new Color(0.44f, 0.75f, 0.38f, 0.98f);
                FillRect(tex, 116 * S, 6 * S, 124 * S, 60 * S, trunkMid);
                DrawPineBranchTier(tex, 120 * S, 50 * S, 46 * S, 26 * S, pineDark2, pineMid2, pineLight2);
                DrawPineBranchTier(tex, 120 * S, 74 * S, 38 * S, 24 * S, pineDark2, pineMid2, pineLight2);
                DrawPineBranchTier(tex, 120 * S, 96 * S, 28 * S, 22 * S, pineDark2, pineMid2, pineLight2);
                DrawPineBranchTier(tex, 120 * S, 116 * S, 20 * S, 18 * S, pineDark2, pineMid2, pineLight2);
                DrawPineBranchTier(tex, 120 * S, 132 * S, 12 * S, 15 * S, pineDark2, pineMid2, pineLight2);
            }
            else if (key == 1)
            {
                // Duas Árvores Frondosas de Bosque estilo carvalho_bosque.png
                Color leafDark1  = new Color(0.18f, 0.44f, 0.22f, 0.98f);
                Color leafMid1   = new Color(0.31f, 0.64f, 0.26f, 0.98f);
                Color leafLight1 = new Color(0.55f, 0.82f, 0.30f, 0.98f);

                Color leafDark2  = new Color(0.28f, 0.52f, 0.20f, 0.98f);
                Color leafMid2   = new Color(0.48f, 0.72f, 0.25f, 0.98f);
                Color leafLight2 = new Color(0.72f, 0.86f, 0.34f, 0.98f);

                FillRect(tex, 52 * S, 6 * S, 62 * S, 65 * S, trunkDark);
                DrawOrganicFoliageLobe(tex, 36 * S, 75 * S, 26 * S, 20 * S, leafMid1, leafLight1, leafDark1);
                DrawOrganicFoliageLobe(tex, 76 * S, 78 * S, 28 * S, 22 * S, leafMid1, leafLight1, leafDark1);
                DrawOrganicFoliageLobe(tex, 56 * S, 98 * S, 32 * S, 26 * S, leafMid1, leafLight1, leafDark1);

                FillRect(tex, 124 * S, 6 * S, 132 * S, 58 * S, trunkMid);
                DrawOrganicFoliageLobe(tex, 104 * S, 70 * S, 24 * S, 20 * S, leafMid2, leafLight2, leafDark2);
                DrawOrganicFoliageLobe(tex, 146 * S, 72 * S, 26 * S, 22 * S, leafMid2, leafLight2, leafDark2);
                DrawOrganicFoliageLobe(tex, 125 * S, 92 * S, 34 * S, 26 * S, leafMid2, leafLight2, leafDark2);
                DrawOrganicFoliageLobe(tex, 122 * S, 114 * S, 26 * S, 18 * S, leafLight2, new Color(0.86f, 0.92f, 0.44f, 1f), leafMid2);
            }
            else if (key == 2)
            {
                // Bosque de Salgueiros Ribeirinhos em cel-shading limpo
                Color sTrunk = new Color(0.46f, 0.30f, 0.17f, 0.98f);
                Color wDark  = new Color(0.18f, 0.46f, 0.24f, 0.96f);
                Color wMid   = new Color(0.28f, 0.62f, 0.30f, 0.96f);
                Color wLight = new Color(0.48f, 0.78f, 0.34f, 0.96f);

                FillRect(tex, 58 * S, 6 * S, 66 * S, 60 * S, sTrunk);
                DrawOrganicFoliageLobe(tex, 62 * S, 85 * S, 34 * S, 26 * S, wMid, wLight, wDark);
                FillRect(tex, 120 * S, 6 * S, 127 * S, 52 * S, sTrunk);
                DrawOrganicFoliageLobe(tex, 123 * S, 76 * S, 28 * S, 22 * S, wMid, wLight, wDark);

                int[] wx = { 38, 48, 76, 86, 104, 114, 136, 144 };
                int[] wy = { 35, 42, 38, 32, 36, 40, 34, 38 };
                for (int i = 0; i < wx.Length; i++)
                {
                    DrawCurvedBranch(tex, new Vector2(wx[i] * S, 80 * S), new Vector2((wx[i] + (i % 2 == 0 ? -4 : 4)) * S, 60 * S), new Vector2(wx[i] * S, wy[i] * S), 4f, 2f, wDark, wLight);
                }
            }
            else
            {
                // Bosque Lunar Noturno com árvores místicas azul-violeta
                Color lTrunk = new Color(0.28f, 0.24f, 0.42f, 0.98f);
                Color mDark  = new Color(0.14f, 0.24f, 0.48f, 0.98f);
                Color mMid   = new Color(0.20f, 0.54f, 0.68f, 0.98f);
                Color mLight = new Color(0.52f, 0.88f, 0.92f, 0.98f);

                FillRect(tex, 54 * S, 6 * S, 62 * S, 58 * S, lTrunk);
                DrawOrganicFoliageLobe(tex, 58 * S, 86 * S, 32 * S, 26 * S, mMid, mLight, mDark);
                FillRect(tex, 118 * S, 6 * S, 125 * S, 66 * S, lTrunk);
                DrawOrganicFoliageLobe(tex, 122 * S, 94 * S, 36 * S, 28 * S, mMid, mLight, mDark);
                ScatterCanopyHighlights(tex, 90 * S, 88 * S, 72 * S, 38 * S, 59, mLight, mDark);
            }

            // Contorno limpo de livro ilustrado ao redor da silhueta do bosque
            ApplyStorybookOutline(tex, outlineCol, 3);

            // Névoa suave na base do bosque para fusão atmosférica
            Color mistCol = (key == 3) ? new Color(0.24f, 0.32f, 0.54f, 0.30f) : new Color(0.76f, 0.88f, 0.80f, 0.24f);
            for (int y = 6 * S; y <= 24 * S; y++)
            {
                float a = (1f - (y - 6f * S) / (18f * S)) * mistCol.a;
                for (int x = 12 * S; x < w - 12 * S; x++)
                {
                    Color cur = tex.GetPixel(x, y);
                    if (cur.a > 0.05f)
                    {
                        Color blended = Color.Lerp(cur, mistCol, a);
                        blended.a = cur.a;
                        tex.SetPixel(x, y, blended);
                    }
                }
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.04f), 26f * S);
            midTreeCache[key] = sp;
            return sp;
        }

        /// <summary>Cachoeira orgânica pintada com paredão rochoso estratificado, cortinas de água, espuma e lago de impacto ondulado.</summary>
        public static Sprite CreateDistantWaterfallSprite()
        {
            if (cachedWaterfall != null) return cachedWaterfall;
            int w = 180, h = 180;
            Texture2D tex = CreateBlankTex(w, h);

            Color rockDark = new Color(0.22f, 0.28f, 0.32f, 0.95f);
            Color rockMid = new Color(0.35f, 0.42f, 0.46f, 0.95f);
            Color rockLight = new Color(0.48f, 0.56f, 0.60f, 0.95f);
            Color mossDark = new Color(0.16f, 0.38f, 0.22f, 0.95f);
            Color mossLight = new Color(0.32f, 0.58f, 0.30f, 0.95f);

            Color waterDeep = new Color(0.20f, 0.58f, 0.82f, 0.90f);
            Color waterMid = new Color(0.38f, 0.78f, 0.92f, 0.92f);
            Color waterLight = new Color(0.68f, 0.92f, 0.98f, 0.95f);
            Color foamWhite = new Color(0.96f, 0.99f, 1f, 0.98f);
            Color mistCol = new Color(0.85f, 0.95f, 1f, 0.45f);

            // 1. Paredões rochosos com estratos naturais e fendas
            for (int y = 14; y < h - 14; y++)
            {
                float yt = y / (float)h;
                int leftCliffEnd = Mathf.RoundToInt(52f + Mathf.Sin(y * 0.12f) * 8f + Mathf.Cos(y * 0.25f) * 4f - yt * 12f);
                for (int x = 6; x <= leftCliffEnd; x++)
                {
                    Color c = ((x + y) % 7 == 0 || y % 11 == 0) ? rockDark : (x > leftCliffEnd - 6 ? rockLight : rockMid);
                    if (y > h - 35 || (y % 19 < 4)) c = Color.Lerp(c, mossDark, 0.6f);
                    tex.SetPixel(x, y, c);
                }
                int rightCliffStart = Mathf.RoundToInt(128f - Mathf.Sin(y * 0.14f) * 7f - Mathf.Cos(y * 0.22f) * 5f + yt * 10f);
                for (int x = rightCliffStart; x < w - 6; x++)
                {
                    Color c = ((x - y) % 7 == 0 || y % 13 == 0) ? rockDark : (x < rightCliffStart + 6 ? rockLight : rockMid);
                    if (y > h - 35 || (y % 23 < 4)) c = Color.Lerp(c, mossDark, 0.6f);
                    tex.SetPixel(x, y, c);
                }
            }

            // Lóbulos de musgo e vegetação sobre as rochas
            DrawOrganicFoliageLobe(tex, 36, h - 22, 26, 12, mossDark, mossLight, rockDark);
            DrawOrganicFoliageLobe(tex, 144, h - 24, 24, 11, mossDark, mossLight, rockDark);
            DrawOrganicFoliageLobe(tex, 42, 92, 16, 8, mossDark, mossLight, rockDark);
            DrawOrganicFoliageLobe(tex, 136, 84, 18, 9, mossDark, mossLight, rockDark);

            // 2. Queda d'água com filamentos e linhas de velocidade
            for (int y = 24; y <= h - 20; y++)
            {
                float t = (y - 24f) / (h - 44f);
                float center = 90f + Mathf.Sin(t * 3.14f * 1.5f) * 6f;
                float streamW = Mathf.Lerp(28f, 18f, t);

                int leftX = Mathf.RoundToInt(center - streamW);
                int rightX = Mathf.RoundToInt(center + streamW);

                for (int x = leftX; x <= rightX; x++)
                {
                    float normX = (x - leftX) / (float)Mathf.Max(1, rightX - leftX);
                    Color wc;
                    if (normX < 0.15f || normX > 0.85f)
                        wc = waterDeep;
                    else if (normX > 0.35f && normX < 0.65f)
                        wc = ((x + y * 2) % 5 == 0) ? foamWhite : waterLight;
                    else
                        wc = waterMid;

                    if ((x % 6 == 0) && (y % 9 < 5)) wc = foamWhite;
                    tex.SetPixel(x, y, wc);
                }
            }

            // 3. Crista de água no topo
            for (int x = 74; x <= 106; x++)
            {
                for (int y = h - 26; y <= h - 20; y++)
                {
                    Color fc = (y == h - 20 || (x % 3 == 0)) ? foamWhite : waterLight;
                    tex.SetPixel(x, y, fc);
                }
            }

            // 4. Lago de impacto com ondulações naturais e espuma dinâmica (sem círculos estáticos chapados)
            for (int y = 6; y <= 32; y++)
            {
                float py = (y - 18f) / 13f;
                for (int x = 32; x <= 148; x++)
                {
                    float px = (x - 90f) / 54f;
                    float r2 = px * px + py * py;
                    if (r2 <= 1f)
                    {
                        float ripple = Mathf.Sin(Mathf.Sqrt(r2) * 12f - y * 0.4f);
                        Color poolCol;
                        if (r2 < 0.28f)
                            poolCol = (ripple > 0.2f) ? foamWhite : waterLight;
                        else if (ripple > 0.5f)
                            poolCol = foamWhite;
                        else if (ripple > 0f)
                            poolCol = waterMid;
                        else
                            poolCol = waterDeep;

                        if (r2 > 0.82f)
                        {
                            float a = Mathf.Clamp01((1f - Mathf.Sqrt(r2)) / 0.18f);
                            poolCol.a *= a;
                        }
                        tex.SetPixel(x, y, poolCol);
                    }
                }
            }

            // 5. Névoa e microgotículas suspensas na base
            for (int my = 20; my <= 48; my += 3)
            {
                for (int mx = 55; mx <= 125; mx += 4)
                {
                    if ((mx * 3 + my * 7) % 5 == 0)
                    {
                        float dCenter = Mathf.Abs(mx - 90f) / 35f;
                        Color mc = mistCol;
                        mc.a = (1f - dCenter) * 0.42f * (1f - (my - 20f) / 28f);
                        tex.SetPixel(mx, my, mc);
                        if (mx + 1 < w) tex.SetPixel(mx + 1, my, mc);
                    }
                }
            }

            tex.Apply();
            cachedWaterfall = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.05f), 26f);
            return cachedWaterfall;
        }

        /// <summary>Samambaia exuberante de primeiro plano (Plano 4).</summary>
        public static Sprite CreateForegroundFernSprite()
        {
            if (cachedFgFern != null) return cachedFgFern;
            const int w = 116;
            const int h = 77;
            Texture2D tex = CreateBlankTex(w, h);
            tex.filterMode = FilterMode.Point;
            Color shadow = new Color32(37, 64, 45, 255);
            Color leaf = new Color32(72, 107, 58, 255);
            Color lit = new Color32(129, 153, 77, 255);

            // The fronds spread from a single crown. Each pair of leaflets narrows toward the tip.
            for (int frond = -3; frond <= 3; frond++)
            {
                float spread = frond / 3f;
                float height = Mathf.Lerp(65f, 33f, Mathf.Abs(spread));
                for (int step = 0; step <= 24; step++)
                {
                    float progress = step / 24f;
                    int x = 57 + Mathf.RoundToInt(spread * (20f * progress + 30f * progress * progress));
                    int y = 5 + Mathf.RoundToInt(height * progress);
                    FillEllipse(tex, x, y, 2, 2, shadow);
                    if (step < 5 || step % 3 != 0) continue;

                    int reach = Mathf.Max(2, Mathf.RoundToInt(Mathf.Sin(progress * Mathf.PI) * 8f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int pinna = 1; pinna <= reach; pinna++)
                        {
                            int leafX = x + pinna * side;
                            int leafY = y + Mathf.RoundToInt(pinna * .53f);
                            int radius = Mathf.Max(1, (reach - pinna) / 3);
                            FillEllipse(tex, leafX, leafY, radius + 1, radius, shadow);
                            FillEllipse(tex, leafX, leafY + 1, radius, 1, side < 0 ? leaf : lit);
                        }
                    }
                }
            }

            tex.Apply(false, true);
            cachedFgFern = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .06f), 40f);
            return cachedFgFern;
        }

        /// <summary>Cogumelos ilustrados de primeiro plano com musgo (Plano 4).</summary>
        public static Sprite CreateForegroundMushroomClusterSprite()
        {
            if (cachedFgMushroom != null) return cachedFgMushroom;
            int w = 96, h = 76;
            Texture2D tex = CreateBlankTex(w, h);
            Color moss = new Color(0.16f, 0.48f, 0.20f, 0.96f);
            Color stem = new Color(0.96f, 0.92f, 0.80f, 1f);
            Color capRed = new Color(0.88f, 0.22f, 0.26f, 1f);
            Color capWarm = new Color(0.96f, 0.48f, 0.22f, 1f);

            FillEllipse(tex, 48, 10, 36, 9, moss);

            // Cogumelo maior
            FillRect(tex, 34, 12, 46, 40, stem);
            FillEllipse(tex, 40, 44, 22, 14, capRed);
            FillCircle(tex, 31, 47, 4, Color.white);
            FillCircle(tex, 44, 51, 3, Color.white);
            FillCircle(tex, 52, 43, 3, Color.white);

            // Cogumelo menor ao lado
            FillRect(tex, 62, 12, 70, 30, stem);
            FillEllipse(tex, 66, 33, 14, 9, capWarm);
            FillCircle(tex, 62, 35, 2, Color.white);
            FillCircle(tex, 70, 34, 2, Color.white);

            tex.Apply();
            cachedFgMushroom = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.05f), 44f);
            return cachedFgMushroom;
        }

        /// <summary>Flores grandes e delicadas de primeiro plano (Plano 4).</summary>
        public static Sprite CreateForegroundBigFlowerSprite(int variant)
        {
            int key = Mathf.Abs(variant) % 2;
            if (fgFlowerCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int w = 96, h = 84;
            Texture2D tex = CreateBlankTex(w, h);
            Color leaf = new Color(0.16f, 0.50f, 0.22f, 0.96f);
            Color petal = key == 0 ? new Color(1f, 0.50f, 0.72f, 0.98f) : new Color(0.76f, 0.56f, 1f, 0.98f);
            Color petal2 = key == 0 ? new Color(1f, 0.88f, 0.28f, 0.98f) : new Color(1f, 0.96f, 0.98f, 0.98f);

            FillEllipse(tex, 48, 12, 34, 10, leaf);
            FillRect(tex, 32, 12, 36, 48, leaf);
            FillRect(tex, 62, 12, 66, 40, leaf);

            // Flor 1 grande
            for (int a = 0; a < 5; a++)
            {
                float ang = a * Mathf.PI * 2f / 5f;
                FillCircle(tex, 34 + Mathf.RoundToInt(Mathf.Cos(ang) * 10f), 54 + Mathf.RoundToInt(Mathf.Sin(ang) * 10f), 8, petal);
            }
            FillCircle(tex, 34, 54, 6, new Color(1f, 0.88f, 0.22f, 1f));

            // Flor 2 complementar
            for (int a = 0; a < 5; a++)
            {
                float ang = a * Mathf.PI * 2f / 5f;
                FillCircle(tex, 64 + Mathf.RoundToInt(Mathf.Cos(ang) * 8f), 44 + Mathf.RoundToInt(Mathf.Sin(ang) * 8f), 6, petal2);
            }
            FillCircle(tex, 64, 44, 5, new Color(1f, 0.66f, 0.16f, 1f));

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.05f), 44f);
            fgFlowerCache[key] = sp;
            return sp;
        }

        /// <summary>Pedra com musgo e raiz de primeiro plano (Plano 4).</summary>
        public static Sprite CreateForegroundStoneRootSprite()
        {
            if (cachedFgStoneRoot != null) return cachedFgStoneRoot;
            int w = 112, h = 68;
            Texture2D tex = CreateBlankTex(w, h);

            FillEllipse(tex, 46, 22, 30, 20, new Color(0.36f, 0.40f, 0.44f, 0.96f));
            FillEllipse(tex, 40, 26, 20, 13, new Color(0.52f, 0.56f, 0.60f, 0.96f));
            FillEllipse(tex, 44, 38, 22, 7, new Color(0.20f, 0.56f, 0.24f, 0.96f)); // Musgo no topo
            FillEllipse(tex, 80, 16, 22, 10, new Color(0.44f, 0.26f, 0.14f, 0.96f)); // Raiz

            tex.Apply();
            cachedFgStoneRoot = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.05f), 44f);
            return cachedFgStoneRoot;
        }

        /// <summary>Salgueiro ribeirinho delicado com um passarinho azul pousado no galho (Vale das Águas).</summary>
        public static Sprite CreateWillowTreeWithBirdSprite()
        {
            Sprite oak = LoadOakTreeSprite();
            if (oak != null) return oak;
            if (cachedWillowTree != null) return cachedWillowTree;
            int w = 320, h = 320;
            Texture2D tex = CreateBlankTex(w, h);

            Color trunkDark = new Color(0.36f, 0.24f, 0.14f, 0.98f);
            Color trunkMid = new Color(0.50f, 0.34f, 0.20f, 0.98f);
            Color trunkLight = new Color(0.66f, 0.48f, 0.30f, 0.98f);
            Color crownDark = new Color(0.14f, 0.42f, 0.22f, 0.94f);
            Color crownMid = new Color(0.24f, 0.58f, 0.30f, 0.94f);
            Color crownLight = new Color(0.40f, 0.74f, 0.36f, 0.90f);
            Color frondSun = new Color(0.58f, 0.86f, 0.42f, 0.88f);

            // Raízes e tronco gracioso de salgueiro
            DrawCurvedBranch(tex, new Vector2(160, 10), new Vector2(132, 6), new Vector2(106, 5), 10f, 3f, trunkDark, trunkMid);
            DrawCurvedBranch(tex, new Vector2(162, 10), new Vector2(192, 6), new Vector2(218, 5), 10f, 3f, trunkDark, trunkMid);
            DrawCurvedBranch(tex, new Vector2(160, 8), new Vector2(150, 95), new Vector2(162, 185), 18f, 10f, trunkDark, trunkMid);
            DrawCurvedBranch(tex, new Vector2(158, 140), new Vector2(115, 180), new Vector2(88, 226), 11f, 4f, trunkDark, trunkLight);
            DrawCurvedBranch(tex, new Vector2(164, 145), new Vector2(208, 164), new Vector2(242, 152), 10f, 4f, trunkDark, trunkLight);

            // Copa de salgueiro em nuvens suaves de folhagem
            DrawOrganicFoliageLobe(tex, 108, 214, 58, 52, crownDark, crownMid, new Color(0.08f, 0.30f, 0.14f, 0.95f));
            DrawOrganicFoliageLobe(tex, 212, 214, 56, 50, crownDark, crownMid, new Color(0.08f, 0.30f, 0.14f, 0.95f));
            DrawOrganicFoliageLobe(tex, 160, 246, 72, 62, crownMid, crownLight, crownDark);
            DrawOrganicFoliageLobe(tex, 134, 268, 46, 36, crownMid, crownLight, crownDark);
            DrawOrganicFoliageLobe(tex, 190, 266, 44, 34, crownMid, crownLight, crownDark);
            ScatterCanopyHighlights(tex, 160, 234, 98, 68, 36, frondSun, crownDark);

            // Ramos pendentes curvos de salgueiro chorão com folhas fluidas em cascata
            int[] fxStart = { 68, 96, 124, 148, 176, 198, 224, 248 };
            int[] fl =      { 102, 118, 98, 84, 88, 98, 114, 96 };
            int[] swayDx =  { -20, -12, -8, -4, 6, 10, 16, 24 };
            for (int i = 0; i < fxStart.Length; i++)
            {
                Vector2 p0 = new Vector2(fxStart[i], 212);
                Vector2 p1 = new Vector2(fxStart[i] + swayDx[i] * 0.45f, 212 - fl[i] * 0.5f);
                Vector2 p2 = new Vector2(fxStart[i] + swayDx[i], 212 - fl[i]);
                DrawCurvedBranch(tex, p0, p1, p2, 4.5f, 1.8f, crownDark, crownLight);
                for (int s = 6; s <= fl[i]; s += 8)
                {
                    float t = s / (float)fl[i];
                    float omt = 1f - t;
                    Vector2 pt = omt * omt * p0 + 2f * omt * t * p1 + t * t * p2;
                    int px = Mathf.RoundToInt(pt.x);
                    int py = Mathf.RoundToInt(pt.y);
                    Color leafC = (s % 16 == 0) ? frondSun : crownMid;
                    FillEllipse(tex, px, py, 5, 3, leafC);
                }
            }

            // Pequeno passarinho azul pousado no galho (storybook acolhedor)
            Color birdBlue = new Color(0.24f, 0.65f, 0.96f, 1f);
            Color birdChest = new Color(0.88f, 0.96f, 1f, 1f);
            Color birdBeak = new Color(1f, 0.76f, 0.18f, 1f);
            FillEllipse(tex, 224, 166, 13, 9, birdBlue);
            FillEllipse(tex, 222, 164, 7, 5, birdChest);
            FillCircle(tex, 234, 175, 7, birdBlue);
            FillTriangle(tex, 240, 177, 240, 171, 248, 174, birdBeak);
            FillCircle(tex, 236, 176, 1, Color.black);

            tex.Apply();
            cachedWillowTree = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.04f), 52f);
            return cachedWillowTree;
        }

        /// <summary>Pequena ilha ribeirinha com musgo, pedras lisas e flores aquáticas (Vale das Águas).</summary>
        public static Sprite CreateRiverIsletSprite()
        {
            if (cachedRiverIslet != null) return cachedRiverIslet;
            int w = 128, h = 56;
            Texture2D tex = CreateBlankTex(w, h);

            FillEllipse(tex, 64, 14, 52, 12, new Color(0.38f, 0.44f, 0.46f, 0.92f));
            FillEllipse(tex, 64, 18, 44, 11, new Color(0.24f, 0.60f, 0.28f, 0.96f));
            FillEllipse(tex, 54, 22, 22, 8, new Color(0.36f, 0.72f, 0.34f, 0.96f));
            // Juncos e florzinha branca na ilhota
            FillRect(tex, 74, 20, 76, 44, new Color(0.18f, 0.54f, 0.24f, 1f));
            FillRect(tex, 82, 20, 84, 48, new Color(0.18f, 0.54f, 0.24f, 1f));
            FillCircle(tex, 48, 28, 4, Color.white);
            FillCircle(tex, 48, 28, 2, new Color(1f, 0.86f, 0.22f, 1f));
            FillCircle(tex, 62, 26, 4, new Color(1f, 0.62f, 0.80f, 1f));

            tex.Apply();
            cachedRiverIslet = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.25f), 32f);
            return cachedRiverIslet;
        }

        /// <summary>Árvore frutífera acolhedora de livro ilustrado para profundidade próxima (Plano 2.5).</summary>
        public static Sprite CreateFruitTreeSprite()
        {
            Sprite oak = LoadOakTreeSprite();
            if (oak != null) return oak;
            if (cachedFruitTree != null) return cachedFruitTree;
            int w = 320, h = 320;
            Texture2D tex = CreateBlankTex(w, h);

            Color trunkDark = new Color(0.32f, 0.18f, 0.10f, 0.98f);
            Color trunkMid = new Color(0.46f, 0.28f, 0.16f, 0.98f);
            Color trunkLight = new Color(0.60f, 0.38f, 0.22f, 0.98f);

            Color fDark = new Color(0.14f, 0.38f, 0.18f, 0.98f);
            Color fMid = new Color(0.24f, 0.56f, 0.24f, 0.98f);
            Color fLight = new Color(0.40f, 0.72f, 0.30f, 0.98f);
            Color fSun = new Color(0.58f, 0.86f, 0.38f, 0.98f);

            // Tronco orgânico esculpido com raízes de suporte
            DrawCurvedBranch(tex, new Vector2(160, 10), new Vector2(134, 6), new Vector2(110, 4), 9f, 3f, trunkDark, trunkMid);
            DrawCurvedBranch(tex, new Vector2(162, 10), new Vector2(188, 6), new Vector2(212, 4), 9f, 3f, trunkDark, trunkMid);
            DrawCurvedBranch(tex, new Vector2(160, 8), new Vector2(152, 85), new Vector2(160, 164), 18f, 10f, trunkDark, trunkMid);
            DrawCurvedBranch(tex, new Vector2(158, 124), new Vector2(116, 164), new Vector2(92, 204), 10f, 4f, trunkDark, trunkLight);
            DrawCurvedBranch(tex, new Vector2(164, 124), new Vector2(206, 160), new Vector2(234, 202), 10f, 4f, trunkDark, trunkLight);

            // Copa frondosa em camadas orgânicas sombreadas
            DrawOrganicFoliageLobe(tex, 108, 188, 64, 48, fMid, fLight, fDark);
            DrawOrganicFoliageLobe(tex, 212, 188, 64, 48, fMid, fLight, fDark);
            DrawOrganicFoliageLobe(tex, 160, 228, 76, 56, fMid, fLight, fDark);
            DrawOrganicFoliageLobe(tex, 160, 268, 52, 36, fLight, fSun, fMid);
            ScatterCanopyHighlights(tex, 160, 216, 96, 78, 38,
                new Color(0.68f, 0.88f, 0.46f, 0.94f), new Color(0.12f, 0.32f, 0.16f, 0.96f));

            // Maçãs volumosas sombreadas com degradê esférico suave e folhinha
            int[] ax = { 100, 144, 192, 124, 176, 216, 160 };
            int[] ay = { 184, 236, 192, 216, 224, 208, 252 };
            for (int i = 0; i < ax.Length; i++)
            {
                int mx = ax[i];
                int my = ay[i];
                // Sombra de folha atrás da maçã
                FillEllipse(tex, mx - 2, my + 7, 3, 2, fDark);
                // Maçã vermelha com degradê suave
                FillCircle(tex, mx, my, 7, new Color(0.78f, 0.14f, 0.16f, 1f));
                FillCircle(tex, mx, my + 1, 5, new Color(0.92f, 0.24f, 0.22f, 1f));
                FillCircle(tex, mx - 2, my + 3, 3, new Color(1f, 0.44f, 0.36f, 1f));
                FillCircle(tex, mx - 2, my + 3, 1, new Color(1f, 0.92f, 0.85f, 1f)); // Ponto de luz
                // Cabinho de madeira
                FillRect(tex, mx - 1, my + 7, mx, my + 9, trunkDark);
                // Folhinha verde no cabinho
                FillEllipse(tex, mx + 2, my + 9, 3, 2, fSun);
            }

            tex.Apply();
            cachedFruitTree = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.04f), 52f);
            return cachedFruitTree;
        }

        /// <summary>Flores luminosas azul-prateadas do Bosque da Lua em estilo livro ilustrado (#381A12, sem círculo translúcido).</summary>
        public static Sprite CreateMoonFlowerSprite()
        {
            if (cachedMoonFlower != null) return cachedMoonFlower;
            const int S = 2;
            int w = 160 * S, h = 104 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color softInk = new Color(0.18f, 0.20f, 0.34f, 0.68f);
            Color stemDark = new Color(0.15f, 0.38f, 0.32f, 1f);
            Color stemLight = new Color(0.32f, 0.64f, 0.50f, 1f);
            Color petalBlue = new Color(0.54f, 0.78f, 0.99f, 1f);
            Color petalLilac = new Color(0.76f, 0.64f, 0.98f, 1f);
            Color petalWhite = new Color(0.95f, 0.98f, 1f, 1f);
            Color coreGold = new Color(1f, 0.92f, 0.44f, 1f);

            // Sombra suave e tufos curvos de folhas (sem triângulos retos duros!)
            FillEllipse(tex, 80 * S, 10 * S, 56 * S, 6 * S, new Color(0.10f, 0.22f, 0.18f, 0.24f));
            for (int b = 0; b < 18; b++)
            {
                int bx = (22 + b * 7) * S;
                int bh = (14 + (b * 7) % 18) * S;
                int lean = (b % 2 == 0 ? -1 : 1) * (6 + (b * 3) % 10);
                DrawCurvedBranch(tex, new Vector2(bx, 10 * S), new Vector2(bx + lean * 0.5f, 10 * S + bh * 0.55f),
                    new Vector2(bx + lean * 1.2f, 10 * S + bh), 2.5f, 0.8f, stemDark, stemLight);
            }

            int[] fx = { 34 * S, 62 * S, 88 * S, 114 * S, 134 * S, 76 * S };
            int[] fy = { 46 * S, 68 * S, 74 * S, 62 * S, 44 * S, 44 * S };
            int[] leans = { -16, -8, 6, 12, 16, -6 };
            float[] rad = { 6.2f * S, 7.6f * S, 8.2f * S, 7.0f * S, 5.8f * S, 5.6f * S };

            for (int i = 0; i < fx.Length; i++)
            {
                int topX = fx[i];
                int topY = fy[i];
                int baseX = Mathf.Clamp(topX - leans[i], 20 * S, 140 * S);
                DrawCurvedBranch(tex, new Vector2(baseX, 12 * S), new Vector2((baseX + topX) * 0.5f, (12 * S + topY) * 0.55f),
                    new Vector2(topX, topY - 4), 2.6f, 1.2f, stemDark, stemLight);

                Color pCol = (i % 3 == 0) ? petalBlue : ((i % 3 == 1) ? petalLilac : petalWhite);
                int pr = Mathf.Max(5, Mathf.RoundToInt(rad[i] * 0.54f));
                for (int p = 0; p < 6; p++)
                {
                    float ang = p * Mathf.PI * 2f / 6f + i * 0.35f;
                    int px = topX + Mathf.RoundToInt(Mathf.Cos(ang) * rad[i] * 0.86f);
                    int py = topY + Mathf.RoundToInt(Mathf.Sin(ang) * rad[i] * 0.80f);
                    FillCircle(tex, px, py, pr + 2, softInk);
                    FillCircle(tex, px, py, pr, pCol);
                    FillCircle(tex, px - 1, py + 1, Mathf.Max(2, pr - 2), petalWhite);
                }
                FillCircle(tex, topX, topY, Mathf.Max(4, pr - 2), coreGold);
            }

            tex.Apply();
            cachedMoonFlower = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 10f * S / (float)h), 98f * S);
            return cachedMoonFlower;
        }

        /// <summary>Cogumelos encantados para o Bosque da Lua e Floresta dos Segredos (contorno #381A12, sem halo circular).</summary>
        public static Sprite CreateGlowingMushroomSprite()
        {
            if (cachedGlowMushroom != null) return cachedGlowMushroom;
            int w = 136, h = 100;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.22f, 0.10f, 0.07f, 1f);
            Color stem = new Color(0.95f, 0.92f, 0.84f, 1f);
            Color stemShade = new Color(0.82f, 0.78f, 0.70f, 1f);
            Color capBlue = new Color(0.34f, 0.56f, 0.94f, 1f);
            Color capLilac = new Color(0.60f, 0.46f, 0.92f, 1f);
            Color spot = new Color(0.88f, 0.98f, 1f, 1f);
            Color moss = new Color(0.32f, 0.62f, 0.24f, 1f);

            // Base de musgo
            FillEllipse(tex, 68, 12, 46, 8, ink);
            FillEllipse(tex, 68, 12, 44, 6, moss);

            // Cogumelo maior
            FillRect(tex, 44, 12, 60, 54, ink);
            FillRect(tex, 46, 12, 58, 52, stem);
            FillRect(tex, 46, 12, 50, 52, stemShade);
            FillEllipse(tex, 52, 58, 28, 17, ink);
            FillEllipse(tex, 52, 58, 26, 15, capBlue);
            FillCircle(tex, 40, 60, 4, spot);
            FillCircle(tex, 54, 63, 5, spot);
            FillCircle(tex, 65, 56, 3, spot);

            // Cogumelo médio
            FillRect(tex, 82, 12, 94, 40, ink);
            FillRect(tex, 84, 12, 92, 38, stem);
            FillEllipse(tex, 88, 42, 19, 12, ink);
            FillEllipse(tex, 88, 42, 17, 10, capLilac);
            FillCircle(tex, 82, 44, 3, spot);
            FillCircle(tex, 93, 41, 3, spot);

            tex.Apply();
            cachedGlowMushroom = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.06f), 95f);
            return cachedGlowMushroom;
        }

        private static readonly Dictionary<int, Sprite> floweringTreeCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> roseBushCache = new Dictionary<int, Sprite>();

        /// <summary>
        /// Árvore florida de livro ilustrado gerada diretamente do traço artesanal de carvalho_bosque.png:
        /// 0 = Cerejeira / Ipê Rosa, 1 = Ipê Amarelo Dourado, 2 = Ipê Lilás / Jacarandá.
        /// Mantém o tronco, raízes e contornos desenhados à mão intactos e transforma a copa em flores!
        /// </summary>
        public static Sprite CreateFloweringTreeSprite(int variant)
        {
            int key = Mathf.Abs(variant) % 3;
            if (floweringTreeCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D raw = Resources.Load<Texture2D>("Floresta/carvalho_bosque");
            if (raw == null) return LoadOakTreeSprite();

            int w = raw.width;
            int h = raw.height;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(raw, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            // Paletas florais harmonizadas ao cenário (sombra rica -> cor principal -> pétalas iluminadas pelo sol)
            Color deepCol, midCol, sunCol;
            if (key == 0)
            {
                // Cerejeira / Ipê Rosa
                deepCol = new Color(0.66f, 0.24f, 0.42f, 1f);
                midCol  = new Color(0.95f, 0.56f, 0.72f, 1f);
                sunCol  = new Color(1.00f, 0.86f, 0.91f, 1f);
            }
            else if (key == 1)
            {
                // Ipê Amarelo Dourado
                deepCol = new Color(0.76f, 0.48f, 0.08f, 1f);
                midCol  = new Color(0.98f, 0.78f, 0.18f, 1f);
                sunCol  = new Color(1.00f, 0.95f, 0.58f, 1f);
            }
            else
            {
                // Ipê Lilás / Jacarandá
                deepCol = new Color(0.40f, 0.24f, 0.64f, 1f);
                midCol  = new Color(0.68f, 0.50f, 0.92f, 1f);
                sunCol  = new Color(0.90f, 0.82f, 0.99f, 1f);
            }

            Color[] px = tex.GetPixels();
            for (int y = 0; y < h; y++)
            {
                float yNorm = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    Color c = px[i];
                    if (c.a < 0.08f) continue;

                    // Detecta apenas pixels verdes da copa (preservando 100% do tronco marrom e contornos escuros!)
                    float greenDom = c.g - Mathf.Max(c.r * 0.86f, c.b);
                    float luma = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                    if (yNorm > 0.24f && greenDom > 0.04f && luma > 0.16f)
                    {
                        float blend = Mathf.Clamp01((greenDom - 0.04f) * 7.5f);
                        float shade = Mathf.Clamp01((luma - 0.20f) / 0.52f);
                        Color blossom = shade < 0.55f
                            ? Color.Lerp(deepCol, midCol, shade / 0.55f)
                            : Color.Lerp(midCol, sunCol, (shade - 0.55f) / 0.45f);
                        Color outC = Color.Lerp(c, blossom, blend * 0.94f);
                        outC.a = c.a;
                        px[i] = outC;
                    }
                }
            }
            tex.SetPixels(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.012f), 205f, 0, SpriteMeshType.FullRect);
            floweringTreeCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Roseira florida exuberante em resolução 2x estilo livro ilustrado (0 = Rosas Vermelhas/Pink,
        /// 1 = Rosas Pêssego/Creme, 2 = Rosas Cor-de-Rosa/Amarelas).
        /// </summary>
        public static Sprite CreateRoseBushSprite(int variant)
        {
            int key = Mathf.Abs(variant) % 3;
            if (roseBushCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            const int S = 2;
            int w = 176 * S, h = 114 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color outline = new Color(0.20f, 0.14f, 0.08f, 0.88f);
            Color roseInk = new Color(0.32f, 0.14f, 0.14f, 0.84f);
            Color leafDeep = new Color(0.19f, 0.41f, 0.15f, 1f);
            Color leafDark = new Color(0.26f, 0.52f, 0.18f, 1f);
            Color leafMid = new Color(0.39f, 0.65f, 0.23f, 1f);
            Color leafLight = new Color(0.58f, 0.79f, 0.29f, 1f);

            // Folhagem densa e arredondada da roseira (paleta harmonizada com o carvalho)
            DrawOrganicFoliageLobe(tex, 48 * S, 36 * S, 32 * S, 24 * S, leafDark, leafMid, leafDeep);
            DrawOrganicFoliageLobe(tex, 128 * S, 36 * S, 32 * S, 24 * S, leafDark, leafMid, leafDeep);
            DrawOrganicFoliageLobe(tex, 74 * S, 56 * S, 36 * S, 28 * S, leafMid, leafLight, leafDark);
            DrawOrganicFoliageLobe(tex, 108 * S, 54 * S, 34 * S, 26 * S, leafMid, leafLight, leafDark);
            DrawOrganicFoliageLobe(tex, 88 * S, 68 * S, 34 * S, 24 * S, leafMid, leafLight, leafDark);

            // Tufos irregulares de grama e folhinhas na base (elimina borda reta)
            int[] baseBlades = { 24 * S, 38 * S, 54 * S, 70 * S, 88 * S, 106 * S, 124 * S, 142 * S };
            for (int i = 0; i < baseBlades.Length; i++)
            {
                int lean = (i < 4 ? -7 : 7);
                int baseY = (7 + (i % 4) * 2) * S;
                int bh = (12 + (i % 3) * 4) * S;
                DrawCurvedBranch(tex, new Vector2(baseBlades[i], baseY), new Vector2(baseBlades[i] + lean * 0.5f, baseY + bh * 0.55f),
                    new Vector2(baseBlades[i] + lean, baseY + bh), 2.8f, 0.9f, leafDark, leafLight);
            }

            // Paleta das rosas suavizada para integrar com as flores do cenário
            Color[] rDeep = { new Color(0.76f, 0.24f, 0.30f, 1f), new Color(0.84f, 0.42f, 0.30f, 1f), new Color(0.80f, 0.34f, 0.50f, 1f) };
            Color[] rMain = { new Color(0.90f, 0.42f, 0.48f, 1f), new Color(0.94f, 0.64f, 0.48f, 1f), new Color(0.94f, 0.58f, 0.70f, 1f) };
            Color[] rHi   = { new Color(0.98f, 0.76f, 0.80f, 1f), new Color(0.98f, 0.88f, 0.78f, 1f), new Color(0.98f, 0.86f, 0.90f, 1f) };

            int[] rx = { 46 * S, 70 * S, 92 * S, 118 * S, 134 * S, 60 * S, 104 * S, 82 * S, 122 * S };
            int[] ry = { 42 * S, 68 * S, 76 * S, 62 * S, 40 * S, 44 * S, 48 * S, 54 * S, 36 * S };
            int[] rr = { 10 * S, 12 * S, 13 * S, 11 * S, 9 * S, 9 * S, 10 * S, 11 * S, 8 * S };

            for (int i = 0; i < rx.Length; i++)
            {
                int cx = rx[i];
                int cy = ry[i];
                int rad = rr[i];
                int palIdx = (key + (i % 3 == 0 ? 1 : 0)) % 3;
                Color cDeep = rDeep[palIdx];
                Color cMain = rMain[palIdx];
                Color cHi = rHi[palIdx];

                // Pétalas externas da rosa em 5 gomos arredondados
                for (int p = 0; p < 5; p++)
                {
                    float ang = p * Mathf.PI * 2f / 5f + i * 0.4f;
                    int px = cx + Mathf.RoundToInt(Mathf.Cos(ang) * rad * 0.46f);
                    int py = cy + Mathf.RoundToInt(Mathf.Sin(ang) * rad * 0.42f);
                    FillCircle(tex, px, py, (int)(rad * 0.60f) + 2, roseInk);
                    FillCircle(tex, px, py, (int)(rad * 0.60f), cDeep);
                    FillCircle(tex, px - 1, py + 1, (int)(rad * 0.48f), cMain);
                }
                // Camada intermediária e miolo enroladinho da rosa
                FillCircle(tex, cx, cy, (int)(rad * 0.52f), cDeep);
                FillCircle(tex, cx - 1, cy + 1, (int)(rad * 0.42f), cMain);
                FillCircle(tex, cx + 1, cy + 2, (int)(rad * 0.28f), cHi);
                FillCircle(tex, cx, cy, Mathf.Max(2, (int)(rad * 0.16f)), cDeep);
            }

            // Contorno storybook unificado (mesma espessura do carvalho) + sombra suave de oclusão na base
            ApplyStorybookOutline(tex, outline, 3);
            FillEllipse(tex, 88 * S, 8 * S, 64 * S, 5 * S, new Color(0.14f, 0.22f, 0.09f, 0.18f));

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 10f * S / (float)h), 106f * S);
            roseBushCache[key] = sp;
            return sp;
        }

        /// <summary>Carrega o carvalho ilustrado clássico (Resources/Floresta/carvalho_bosque) diretamente como Sprite com fallback seguro.</summary>
        public static Sprite LoadOakTreeSprite()
        {
            if (cachedOakTree != null) return cachedOakTree;
            Sprite sp = Resources.Load<Sprite>("Floresta/carvalho_bosque");
            if (sp != null)
            {
                cachedOakTree = sp;
                return cachedOakTree;
            }
            Texture2D tex = Resources.Load<Texture2D>("Floresta/carvalho_bosque");
            if (tex != null)
            {
                Texture2D solidTex = (tex.isReadable) ? RepairAlphaHolesInMemory(tex) : tex;
                cachedOakTree = Sprite.Create(solidTex, new Rect(0, 0, solidTex.width, solidTex.height), new Vector2(0.5f, 0.012f), 205f);
                return cachedOakTree;
            }
            return null;
        }

        private static Texture2D RepairAlphaHolesInMemory(Texture2D source)
        {
            if (source == null || !source.isReadable) return source;
            try
            {
                int w = source.width;
                int h = source.height;
                Texture2D result = new Texture2D(w, h, TextureFormat.RGBA32, false);
                Color[] pixels = source.GetPixels();
                Color barkFill = new Color(0.36f, 0.22f, 0.12f, 1f);
                Color canopyFill = new Color(0.22f, 0.46f, 0.20f, 1f);

                int[] leftBound = new int[h];
                int[] rightBound = new int[h];
                for (int y = 0; y < h; y++)
                {
                    leftBound[y] = -1;
                    rightBound[y] = -1;
                    for (int x = 0; x < w; x++)
                    {
                        if (pixels[y * w + x].a > 0.08f)
                        {
                            if (leftBound[y] == -1) leftBound[y] = x;
                            rightBound[y] = x;
                        }
                    }
                }

                for (int y = 0; y < h; y++)
                {
                    int minX = leftBound[y];
                    int maxX = rightBound[y];
                    if (minX == -1 || maxX == -1 || maxX - minX < 8) continue;

                    for (int x = minX + 2; x <= maxX - 2; x++)
                    {
                        int idx = y * w + x;
                        if (pixels[idx].a < 0.15f)
                        {
                            Color fill = (y < h * 0.42f) ? barkFill : canopyFill;
                            pixels[idx] = fill;
                        }
                    }
                }

                result.SetPixels(pixels);
                result.Apply();
                return result;
            }
            catch
            {
                return source;
            }
        }

        /// <summary>Árvore Lunar Encantada com tronco prateado-violeta e folhagem bioluminescente (Bosque da Lua).</summary>
        public static Sprite CreateMoonTreeSprite()
        {
            if (cachedMoonTree != null) return cachedMoonTree;
            int w = 180, h = 180;
            Texture2D tex = CreateBlankTex(w, h);

            Color trunkDark = new Color(0.20f, 0.16f, 0.32f, 0.98f);
            Color trunkMid = new Color(0.38f, 0.34f, 0.54f, 0.98f);
            Color trunkLight = new Color(0.68f, 0.64f, 0.86f, 0.98f);
            Color trunkRune = new Color(0.50f, 0.92f, 1f, 0.95f);

            // Raízes e tronco curvo mágico
            DrawCurvedBranch(tex, new Vector2(90, 8), new Vector2(66, 6), new Vector2(48, 4), 6f, 2f, trunkDark, trunkLight);
            DrawCurvedBranch(tex, new Vector2(92, 8), new Vector2(114, 6), new Vector2(132, 4), 6f, 2f, trunkDark, trunkLight);
            DrawCurvedBranch(tex, new Vector2(90, 6), new Vector2(82, 48), new Vector2(90, 96), 11f, 5f, trunkDark, trunkMid);

            // Galhos serpenteantes
            DrawCurvedBranch(tex, new Vector2(88, 76), new Vector2(62, 102), new Vector2(44, 128), 6f, 2f, trunkDark, trunkLight);
            DrawCurvedBranch(tex, new Vector2(92, 80), new Vector2(118, 102), new Vector2(136, 126), 6f, 2f, trunkDark, trunkLight);
            DrawCurvedBranch(tex, new Vector2(90, 84), new Vector2(88, 115), new Vector2(86, 142), 6f, 2f, trunkDark, trunkLight);

            // Detalhes bioluminescentes no tronco
            FillEllipse(tex, 87, 36, 2, 9, trunkRune);
            FillEllipse(tex, 90, 62, 2, 7, trunkRune);

            Color moonDark = new Color(0.12f, 0.18f, 0.38f, 0.98f);
            Color moonMid = new Color(0.18f, 0.54f, 0.68f, 0.98f);
            Color moonLight = new Color(0.48f, 0.88f, 0.88f, 0.98f);
            Color moonGlow = new Color(0.82f, 0.96f, 1f, 0.98f);

            // Copas arredondadas místicas com bioluminescência
            DrawOrganicFoliageLobe(tex, 50, 102, 36, 28, moonMid, moonLight, moonDark);
            DrawOrganicFoliageLobe(tex, 130, 106, 36, 28, moonMid, moonLight, moonDark);
            DrawOrganicFoliageLobe(tex, 90, 120, 44, 32, moonMid, moonLight, moonDark);
            DrawOrganicFoliageLobe(tex, 70, 142, 30, 24, moonLight, moonGlow, moonMid);
            DrawOrganicFoliageLobe(tex, 110, 138, 28, 22, moonLight, moonGlow, moonMid);
            DrawOrganicFoliageLobe(tex, 90, 156, 24, 18, moonLight, moonGlow, moonMid);

            // Brilhos e esporos luminosos cintilantes
            ScatterCanopyHighlights(tex, 90, 122, 74, 50, 42,
                new Color(0.78f, 0.96f, 1f, 0.96f), new Color(0.14f, 0.34f, 0.54f, 0.96f));

            // Ramos pendentes com esporos bioluminescentes azuis
            int[] mx = { 38, 56, 72, 108, 124, 140 };
            int[] my = { 76, 84, 88, 86, 82, 74 };
            for (int i = 0; i < mx.Length; i++)
            {
                FillCircle(tex, mx[i], my[i], 3, moonGlow);
                FillCircle(tex, mx[i], my[i], 7, new Color(0.48f, 0.88f, 1f, 0.28f));
                FillCircle(tex, mx[i] + (i % 2 == 0 ? -2 : 2), my[i] - 6, 2, moonLight);
            }

            tex.Apply();
            cachedMoonTree = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.04f), 26f);
            return cachedMoonTree;
        }

        /// <summary>Abeto / Pinheiro Ancião majestoso de mata fechada com líquens e agulhas esmeralda (Trilha da Floresta).</summary>
        public static Sprite CreateAncientConiferSprite()
        {
            if (cachedAncientConifer != null) return cachedAncientConifer;
            int w = 180, h = 195;
            Texture2D tex = CreateBlankTex(w, h);

            Color trunkDark = new Color(0.24f, 0.16f, 0.10f, 0.98f);
            Color trunkMid = new Color(0.38f, 0.24f, 0.14f, 0.98f);
            Color mossGreen = new Color(0.36f, 0.54f, 0.24f, 0.95f);

            // Raízes e tronco forte
            DrawCurvedBranch(tex, new Vector2(90, 6), new Vector2(68, 4), new Vector2(48, 3), 7f, 2f, trunkDark, trunkMid);
            DrawCurvedBranch(tex, new Vector2(90, 6), new Vector2(112, 4), new Vector2(132, 3), 7f, 2f, trunkDark, trunkMid);
            FillRect(tex, 85, 6, 95, 68, trunkDark);
            FillRect(tex, 88, 6, 92, 66, trunkMid);

            // Manchas de musgo no tronco
            FillEllipse(tex, 87, 26, 3, 10, mossGreen);
            FillEllipse(tex, 93, 44, 3, 8, mossGreen);

            Color pineDark = new Color(0.08f, 0.28f, 0.20f, 0.98f);
            Color pineMid = new Color(0.14f, 0.44f, 0.28f, 0.98f);
            Color pineLight = new Color(0.24f, 0.60f, 0.36f, 0.98f);

            // 7 níveis de ramagem densa
            DrawPineBranchTier(tex, 90, 48, 62, 30, pineDark, pineMid, pineLight);
            DrawPineBranchTier(tex, 90, 75, 54, 28, pineDark, pineMid, pineLight);
            DrawPineBranchTier(tex, 90, 102, 44, 26, pineDark, pineMid, pineLight);
            DrawPineBranchTier(tex, 90, 126, 34, 22, pineDark, pineMid, pineLight);
            DrawPineBranchTier(tex, 90, 148, 24, 20, pineDark, pineMid, pineLight);
            DrawPineBranchTier(tex, 90, 166, 16, 16, pineDark, pineMid, pineLight);
            DrawPineBranchTier(tex, 90, 180, 10, 12, pineDark, pineMid, pineLight);

            ScatterPineNeedles(tex, 77, new Color(0.38f, 0.72f, 0.42f, 0.98f), pineDark);

            // Pequenas pinhas pendentes
            int[] cx = { 64, 116, 72, 108, 80, 100 };
            int[] cy = { 46, 48, 74, 76, 100, 102 };
            Color coneCol = new Color(0.32f, 0.20f, 0.12f, 1f);
            for (int i = 0; i < cx.Length; i++)
            {
                FillEllipse(tex, cx[i], cy[i], 3, 5, coneCol);
            }

            tex.Apply();
            cachedAncientConifer = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.035f), 28f);
            return cachedAncientConifer;
        }

        /// <summary>Retorna a espécie de árvore mais característica para cada bioma da jornada.</summary>
        public static Sprite GetTreeForBiome(BiomeType biome, int variant)
        {
            int v = Mathf.Abs(variant);
            switch (biome)
            {
                case BiomeType.CampoFlorido:
                    int[] campoPool = { 1, 4, 3, 1 };
                    return CreateOrganicTreeSprite(campoPool[v % campoPool.Length]);
                case BiomeType.Colinas:
                    int[] colinaPool = { 2, 6, 1, 2 };
                    return CreateOrganicTreeSprite(colinaPool[v % colinaPool.Length]);
                case BiomeType.RegiaoDoRio:
                    int[] rioPool = { 0, 0, 4, 1 };
                    return CreateOrganicTreeSprite(rioPool[v % rioPool.Length]);
                case BiomeType.TrilhaDaFloresta:
                    int[] mataPool = { 1, 6, 2, 6 };
                    return CreateOrganicTreeSprite(mataPool[v % mataPool.Length]);
                case BiomeType.PequenaVila:
                    int[] vilaPool = { 3, 4, 1, 3 };
                    return CreateOrganicTreeSprite(vilaPool[v % vilaPool.Length]);
                case BiomeType.BosqueDaLua:
                    int[] luaPool = { 5, 5, 0, 5 };
                    return CreateOrganicTreeSprite(luaPool[v % luaPool.Length]);
                default:
                    return CreateOrganicTreeSprite(v);
            }
        }

        /// <summary>
        /// 7 modelos distintos de árvores orgânicas (Cozy Storybook) para eliminar repetição artificial:
        /// 0 = Salgueiro com passarinho (Vale das Águas),
        /// 1 = Carvalho ilustrado clássico (ou Carvalho antigo volumoso),
        /// 2 = Pinheiro da montanha alto,
        /// 3 = Árvore frutífera florida com maçãs vermelhas,
        /// 4 = Bétula dourada com tronco prateado,
        /// 5 = Árvore Lunar Encantada bioluminescente (Bosque da Lua),
        /// 6 = Abeto / Pinheiro Ancião majestoso de mata fechada.
        /// </summary>
        public static Sprite CreateOrganicTreeSprite(int modelIndex)
        {
            Sprite oakGlobal = LoadOakTreeSprite();
            if (oakGlobal != null) return oakGlobal;
            int key = Mathf.Abs(modelIndex) % 7;
            if (key == 0) return CreateWillowTreeWithBirdSprite();
            if (key == 1)
            {
                Sprite oak = LoadOakTreeSprite();
                if (oak != null) return oak;
            }
            if (key == 3) return CreateFruitTreeSprite();
            if (key == 5) return CreateMoonTreeSprite();
            if (key == 6) return CreateAncientConiferSprite();

            if (organicTreeCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int w = 180, h = 180;
            Texture2D tex = CreateBlankTex(w, h);

            if (key == 1)
            {
                // Carvalho Nobre e Frondoso com tronco estriado e copas orgânicas shaded
                Color trunkShadow = new Color(0.30f, 0.18f, 0.10f, 0.98f);
                Color trunkMid = new Color(0.44f, 0.28f, 0.16f, 0.98f);
                Color trunkLight = new Color(0.58f, 0.38f, 0.22f, 0.98f);

                DrawCurvedBranch(tex, new Vector2(90, 10), new Vector2(66, 6), new Vector2(46, 4), 6f, 2f, trunkShadow, trunkMid);
                DrawCurvedBranch(tex, new Vector2(90, 10), new Vector2(114, 6), new Vector2(134, 4), 6f, 2f, trunkShadow, trunkMid);

                FillEllipse(tex, 90, 10, 36, 8, trunkShadow);
                FillEllipse(tex, 72, 12, 16, 6, trunkMid);
                FillEllipse(tex, 108, 12, 16, 6, trunkMid);

                for (int y = 10; y <= 90; y++)
                {
                    float t = (y - 10f) / 80f;
                    int halfW = Mathf.RoundToInt(Mathf.Lerp(18f, 12f, t));
                    for (int x = 90 - halfW; x <= 90 + halfW; x++)
                    {
                        Color tc = (x < 86) ? trunkShadow : ((x > 94) ? trunkLight : trunkMid);
                        if (x % 5 == 0) tc = Color.Lerp(tc, trunkShadow, 0.25f);
                        tex.SetPixel(x, y, tc);
                    }
                }
                FillEllipse(tex, 68, 82, 22, 7, trunkMid);
                FillEllipse(tex, 114, 86, 24, 7, trunkMid);

                // Galhos curvos visíveis entre os volumes da copa.
                DrawCurvedBranch(tex, new Vector2(90, 78), new Vector2(66, 101), new Vector2(48, 126), 8f, 3f, trunkShadow, trunkLight);
                DrawCurvedBranch(tex, new Vector2(92, 82), new Vector2(116, 101), new Vector2(135, 125), 8f, 3f, trunkShadow, trunkLight);
                DrawCurvedBranch(tex, new Vector2(90, 84), new Vector2(86, 111), new Vector2(82, 137), 7f, 3f, trunkShadow, trunkLight);

                Color oakDark = new Color(0.15f, 0.38f, 0.18f, 0.98f);
                Color oakMid = new Color(0.26f, 0.55f, 0.26f, 0.98f);
                Color oakLight = new Color(0.42f, 0.74f, 0.32f, 0.98f);
                Color oakSun = new Color(0.58f, 0.84f, 0.38f, 0.98f);

                DrawOrganicFoliageLobe(tex, 52, 98, 36, 28, oakMid, oakLight, oakDark);
                DrawOrganicFoliageLobe(tex, 128, 102, 36, 28, oakMid, oakLight, oakDark);
                DrawOrganicFoliageLobe(tex, 90, 118, 44, 32, oakMid, oakLight, oakDark);
                DrawOrganicFoliageLobe(tex, 72, 140, 32, 24, oakLight, oakSun, oakMid);
                DrawOrganicFoliageLobe(tex, 108, 136, 30, 22, oakLight, oakSun, oakMid);
                DrawOrganicFoliageLobe(tex, 90, 154, 24, 18, oakLight, oakSun, oakMid);
                ScatterCanopyHighlights(tex, 90, 120, 78, 53, 11,
                    new Color(0.68f, 0.88f, 0.43f, 0.96f), new Color(0.13f, 0.35f, 0.17f, 0.96f));
            }
            else if (key == 2)
            {
                // Pinheiro da Montanha Alto com boughs detalhados e silhueta serrilhada
                Color barkD = new Color(0.32f, 0.20f, 0.12f, 0.98f);
                Color barkM = new Color(0.46f, 0.28f, 0.16f, 0.98f);
                DrawCurvedBranch(tex, new Vector2(90, 8), new Vector2(72, 6), new Vector2(56, 4), 5f, 2f, barkD, barkM);
                DrawCurvedBranch(tex, new Vector2(90, 8), new Vector2(108, 6), new Vector2(124, 4), 5f, 2f, barkD, barkM);
                FillRect(tex, 86, 6, 94, 52, barkD);
                FillRect(tex, 89, 6, 92, 52, barkM);

                Color pDark = new Color(0.12f, 0.38f, 0.26f, 0.98f);
                Color pMid = new Color(0.18f, 0.50f, 0.32f, 0.98f);
                Color pLight = new Color(0.28f, 0.65f, 0.42f, 0.98f);

                DrawPineBranchTier(tex, 90, 48, 56, 28, pDark, pMid, pLight);
                DrawPineBranchTier(tex, 90, 75, 48, 26, pDark, pMid, pLight);
                DrawPineBranchTier(tex, 90, 100, 38, 24, pDark, pMid, pLight);
                DrawPineBranchTier(tex, 90, 122, 28, 20, pDark, pMid, pLight);
                DrawPineBranchTier(tex, 90, 142, 18, 18, pDark, pMid, pLight);
                DrawPineBranchTier(tex, 90, 158, 10, 14, pDark, pMid, pLight);
                ScatterPineNeedles(tex, 43, new Color(0.44f, 0.76f, 0.48f, 0.98f),
                    new Color(0.10f, 0.32f, 0.22f, 0.98f));
            }
            else
            {
                // Bétula Dourada com tronco prateado manchado e folhagem suave
                Color birchWhite = new Color(0.92f, 0.91f, 0.88f, 0.98f);
                Color birchMark = new Color(0.25f, 0.24f, 0.24f, 0.92f);
                Color birchShadow = new Color(0.72f, 0.70f, 0.66f, 0.98f);

                DrawCurvedBranch(tex, new Vector2(90, 8), new Vector2(76, 5), new Vector2(62, 4), 4f, 1.5f, birchShadow, birchWhite);
                DrawCurvedBranch(tex, new Vector2(90, 8), new Vector2(104, 5), new Vector2(118, 4), 4f, 1.5f, birchShadow, birchWhite);
                FillRect(tex, 86, 6, 94, 95, birchWhite);
                FillRect(tex, 86, 6, 88, 95, birchShadow);
                // Manchas orgânicas da bétula (lenticelas suaves e espaçadas, sem barras horizontais duras)
                int[] markYs = { 18, 30, 44, 58, 70, 82 };
                int[] markOffsets = { -1, 1, -2, 1, -1, 0 };
                for (int m = 0; m < markYs.Length; m++)
                {
                    int my = markYs[m];
                    int mx = 89 + markOffsets[m];
                    FillEllipse(tex, mx, my, 3, 1, birchMark);
                    FillCircle(tex, mx - 2, my, 1, birchShadow);
                }

                DrawCurvedBranch(tex, new Vector2(90, 78), new Vector2(68, 101), new Vector2(52, 126), 6f, 2f, birchShadow, birchWhite);
                DrawCurvedBranch(tex, new Vector2(90, 82), new Vector2(111, 103), new Vector2(128, 127), 6f, 2f, birchShadow, birchWhite);

                Color birchDark = new Color(0.42f, 0.65f, 0.22f, 0.98f);
                Color birchMid = new Color(0.62f, 0.78f, 0.24f, 0.98f);
                Color birchGold = new Color(0.88f, 0.86f, 0.32f, 0.98f);

                DrawOrganicFoliageLobe(tex, 62, 104, 30, 24, birchMid, birchGold, birchDark);
                DrawOrganicFoliageLobe(tex, 118, 108, 30, 24, birchMid, birchGold, birchDark);
                DrawOrganicFoliageLobe(tex, 90, 126, 36, 28, birchMid, birchGold, birchDark);
                DrawOrganicFoliageLobe(tex, 80, 146, 26, 20, birchMid, birchGold, birchDark);
                DrawOrganicFoliageLobe(tex, 104, 142, 24, 18, birchMid, birchGold, birchDark);
                ScatterCanopyHighlights(tex, 90, 123, 66, 47, 29,
                    new Color(0.96f, 0.91f, 0.46f, 0.96f), new Color(0.35f, 0.56f, 0.20f, 0.96f));
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.04f), 26f);
            organicTreeCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Tronco oco caído com musgo aveludado, samambaias e cogumelos vermelhos do bosque (180x96, 100 PPU, contorno #381A12).
        /// </summary>
        private static Sprite cachedTrailLog;

        /// <summary>Tronco caído orgânico estilo livro ilustrado para obstáculo de salto na trilha (perfil compacto).</summary>
        public static Sprite CreateTrailLogSprite()
        {
            if (cachedTrailLog != null) return cachedTrailLog;
            cachedTrailLog = BuildStorybookLogSprite(withFernsAndMushrooms: false, ppuBase: 112f);
            return cachedTrailLog;
        }

        public static Sprite CreateMossyLogAndFernsSprite()
        {
            if (cachedMossyLog != null) return cachedMossyLog;
            cachedMossyLog = BuildStorybookLogSprite(withFernsAndMushrooms: true, ppuBase: 98f);
            return cachedMossyLog;
        }

        private static Sprite BuildStorybookLogSprite(bool withFernsAndMushrooms, float ppuBase)
        {
            const int S = 2;
            int w = 186 * S, h = 104 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.24f, 0.14f, 0.09f, 0.88f);
            Color baseShadeOuter = new Color(0.14f, 0.18f, 0.09f, 0.18f);
            Color baseShadeInner = new Color(0.11f, 0.15f, 0.08f, 0.34f);
            Color barkShadow = new Color(0.29f, 0.16f, 0.08f, 1f);
            Color barkDark = new Color(0.42f, 0.24f, 0.12f, 1f);
            Color barkMid = new Color(0.60f, 0.37f, 0.19f, 1f);
            Color barkLight = new Color(0.79f, 0.55f, 0.30f, 1f);
            Color woodCut = new Color(0.88f, 0.72f, 0.46f, 1f);
            Color woodCutShade = new Color(0.70f, 0.50f, 0.28f, 1f);
            Color mossDeep = new Color(0.18f, 0.40f, 0.15f, 1f);
            Color mossMid = new Color(0.32f, 0.58f, 0.21f, 1f);
            Color mossLight = new Color(0.55f, 0.78f, 0.28f, 1f);
            Color capRed = new Color(0.84f, 0.26f, 0.21f, 1f);
            Color capHi = new Color(0.95f, 0.46f, 0.35f, 1f);
            Color stemCream = new Color(0.95f, 0.90f, 0.80f, 1f);

            // 1. Sombra de contato difusa em duas camadas
            FillEllipse(tex, 93 * S, 12 * S, 76 * S, 9 * S, baseShadeOuter);
            FillEllipse(tex, 93 * S, 12 * S, 62 * S, 5 * S, baseShadeInner);

            // 2. Samambaias delicadas atrás do tronco (apenas na versão decorativa de margem)
            if (withFernsAndMushrooms)
            {
                int[] fBases = { 42 * S, 92 * S, 138 * S };
                for (int f = 0; f < fBases.Length; f++)
                {
                    int bx = fBases[f];
                    for (int side = -1; side <= 1; side += 2)
                    {
                        DrawCurvedBranch(
                            tex,
                            new Vector2(bx, 22 * S),
                            new Vector2(bx + side * 14 * S, 44 * S),
                            new Vector2(bx + side * 26 * S, 48 * S),
                            4.5f, 1.4f, mossDeep, mossMid);
                        for (int k = 1; k <= 5; k++)
                        {
                            float u = k / 5.5f;
                            int lx = Mathf.RoundToInt(bx + side * (24f * u) * S);
                            int ly = Mathf.RoundToInt((24f + 24f * u - 4f * u * u) * S);
                            FillEllipse(tex, lx, ly + 4, 6, 3, (k % 2 == 0) ? mossLight : mossMid);
                        }
                    }
                }
            }

            // 3. Galho curto quebrado saindo do topo do tronco (quebra totalmente o visual de cilindro reto!)
            DrawCurvedBranch(tex, new Vector2(104 * S, 36 * S), new Vector2(114 * S, 52 * S), new Vector2(128 * S, 56 * S), 11f, 6.5f, ink, barkMid);
            DrawCurvedBranch(tex, new Vector2(104 * S, 38 * S), new Vector2(114 * S, 54 * S), new Vector2(126 * S, 58 * S), 5.5f, 3.0f, barkMid, barkLight);

            // Raiz torta na extremidade esquerda assentando o tronco no chão
            DrawCurvedBranch(tex, new Vector2(36 * S, 24 * S), new Vector2(24 * S, 18 * S), new Vector2(14 * S, 13 * S), 10f, 4.0f, ink, barkDark);
            DrawCurvedBranch(tex, new Vector2(38 * S, 34 * S), new Vector2(24 * S, 38 * S), new Vector2(16 * S, 42 * S), 8f, 3.2f, ink, barkMid);

            // 4. Corpo orgânico levemente curvado e afilado (mais grosso na base esquerda, afinando à direita)
            for (int x = 28 * S; x <= 156 * S; x++)
            {
                float t = (x - 28f * S) / (128f * S);
                float bend = Mathf.Sin(t * Mathf.PI) * 5.5f * S - t * 2.0f * S;
                float swell = Mathf.Pow(1f - t, 1.5f) * 5.0f * S;
                float knotBump = Mathf.Exp(-Mathf.Pow((t - 0.38f) / 0.08f, 2f)) * 3.0f * S;
                int yBot = Mathf.RoundToInt(12f * S + bend * 0.45f - swell * 0.25f);
                int yTop = Mathf.RoundToInt(42f * S + bend + swell + knotBump - t * 6f * S);

                for (int y = yBot; y <= yTop; y++)
                {
                    float ny = (y - yBot) / (float)Mathf.Max(1, yTop - yBot);
                    float furrow = Mathf.Sin(x * 0.032f + y * 0.21f + Mathf.Sin(x * 0.018f) * 1.4f);
                    Color c = Color.Lerp(barkShadow, barkDark, Mathf.SmoothStep(0.05f, 0.28f, ny));
                    c = Color.Lerp(c, barkMid, Mathf.SmoothStep(0.24f, 0.62f, ny));
                    if (ny > 0.66f) c = Color.Lerp(c, barkLight, Mathf.SmoothStep(0.66f, 0.96f, ny));
                    if (furrow < -0.62f && ny > 0.14f && ny < 0.88f) c = Color.Lerp(c, barkShadow, 0.62f);
                    else if (furrow > 0.72f && ny > 0.45f) c = Color.Lerp(c, barkLight, 0.35f);
                    tex.SetPixel(x, y, c);
                }
            }

            // Nó natural na casca do tronco
            FillEllipse(tex, 76 * S, 31 * S, 9 * S, 5 * S, barkShadow);
            FillEllipse(tex, 76 * S, 31 * S, 6 * S, 3 * S, barkDark);
            FillEllipse(tex, 75 * S, 32 * S, 3 * S, 1 * S, barkLight);

            // Extremidade direita quebrada de forma orgânica (sem alvo concêntrico artificial!)
            FillEllipse(tex, 155 * S, 26 * S, 8 * S, 13 * S, barkDark);
            FillEllipse(tex, 156 * S, 26 * S, 6 * S, 11 * S, woodCutShade);
            FillEllipse(tex, 157 * S, 27 * S, 4 * S, 8 * S, woodCut);

            // 5. Manto orgânico de musgo fofo estilo livro ilustrado sobre o dorso do tronco
            DrawOrganicFoliageLobe(tex, 52 * S, 46 * S, 16 * S, 8 * S, mossMid, mossLight, mossDeep);
            DrawOrganicFoliageLobe(tex, 72 * S, 48 * S, 18 * S, 9 * S, mossMid, mossLight, mossDeep);
            DrawOrganicFoliageLobe(tex, 96 * S, 44 * S, 14 * S, 7 * S, mossMid, mossLight, mossDeep);
            if (withFernsAndMushrooms)
                DrawOrganicFoliageLobe(tex, 136 * S, 39 * S, 13 * S, 7 * S, mossMid, mossLight, mossDeep);

            // Contorno único storybook ao redor de toda a silhueta do tronco e musgo
            ApplyStorybookOutline(tex, ink, 2);

            // 6. Cogumelinhos silvestres charmosa/discretamente apoiados no musgo
            if (withFernsAndMushrooms)
            {
                int[] cx = { 56 * S, 69 * S, 134 * S };
                int[] cy = { 49 * S, 50 * S, 42 * S };
                float[] cScale = { 0.96f, 0.64f, 0.80f };
                for (int c = 0; c < cx.Length; c++)
                {
                    int sw = Mathf.RoundToInt(2.3f * S * cScale[c]);
                    int sh = Mathf.RoundToInt(10f * S * cScale[c]);
                    int crx = Mathf.RoundToInt(8.6f * S * cScale[c]);
                    int cry = Mathf.RoundToInt(5.4f * S * cScale[c]);
                    FillRect(tex, cx[c] - sw - 1, cy[c], cx[c] + sw + 1, cy[c] + sh, ink);
                    FillRect(tex, cx[c] - sw, cy[c], cx[c] + sw, cy[c] + sh, stemCream);
                    FillEllipse(tex, cx[c], cy[c] + sh + 2, crx + 2, cry + 2, ink);
                    FillEllipse(tex, cx[c], cy[c] + sh + 2, crx, cry, capRed);
                    FillEllipse(tex, cx[c] - 2, cy[c] + sh + 4, (int)(crx * 0.52f), (int)(cry * 0.52f), capHi);
                    FillCircle(tex, cx[c] - crx / 2, cy[c] + sh + 3, Mathf.Max(2, Mathf.RoundToInt(2.0f * cScale[c])), Color.white);
                    FillCircle(tex, cx[c] + crx / 3, cy[c] + sh + 2, Mathf.Max(2, Mathf.RoundToInt(1.6f * cScale[c])), Color.white);
                }
            }

            // 7. Lâminas de relva ancorando a base
            int[] grassRoots = { 24 * S, 42 * S, 68 * S, 98 * S, 128 * S, 152 * S };
            for (int g = 0; g < grassRoots.Length; g++)
            {
                int gx = grassRoots[g];
                int gh = (9 + (g * 5) % 8) * S;
                int lean = (g % 2 == 0 ? -6 : 6);
                DrawCurvedBranch(tex, new Vector2(gx, 11 * S), new Vector2(gx + lean * 0.5f, 11 * S + gh * 0.55f),
                    new Vector2(gx + lean, 11 * S + gh), 2.3f, 0.8f, mossDeep, mossLight);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 12f * S / (float)h), ppuBase * S);
        }

        /// <summary>
        /// Conjunto de pedras cobertas de musgo, folhas caídas e flores silvestres (150x88, 100 PPU, contorno #381A12).
        /// </summary>
        public static Sprite CreateMossyStonesClusterSprite()
        {
            if (cachedMossyStones != null) return cachedMossyStones;
            const int S = 2;
            int w = 150 * S, h = 88 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.20f, 0.14f, 0.11f, 0.92f);
            Color stoneDark = new Color(0.42f, 0.43f, 0.44f, 1f);
            Color stoneMid = new Color(0.58f, 0.59f, 0.58f, 1f);
            Color stoneLight = new Color(0.74f, 0.75f, 0.73f, 1f);
            Color mossDark = new Color(0.26f, 0.48f, 0.18f, 1f);
            Color mossLight = new Color(0.46f, 0.68f, 0.24f, 1f);
            Color baseShade = new Color(0.14f, 0.22f, 0.12f, 0.34f);

            // Sombra suave assentando o conjunto de pedras diretamente na grama junto à árvore
            FillEllipse(tex, 74 * S, 13 * S, 56 * S, 8 * S, baseShade);

            int[] sx = { 48 * S, 102 * S, 74 * S };
            int[] sy = { 16 * S, 15 * S, 18 * S };
            int[] srx = { 26 * S, 24 * S, 34 * S };
            int[] sry = { 24 * S, 21 * S, 34 * S };

            for (int i = 0; i < sx.Length; i++)
            {
                int cx = sx[i];
                int baseY = sy[i];
                int rx = srx[i];
                int ry = sry[i];

                for (int y = baseY; y <= baseY + ry + 4; y++)
                {
                    if (y < 2 || y >= h - 2) continue;
                    for (int x = cx - rx - 4; x <= cx + rx + 4; x++)
                    {
                        if (x < 2 || x >= w - 2) continue;
                        float nx = (x - cx) / (float)rx;
                        float ny = (y - baseY) / (float)ry;
                        // Base levemente achatada e topo arredondado orgânico
                        float shape = nx * nx + ny * ny * 0.96f;
                        if (shape > 1.09f) continue;

                        if (shape > 0.94f || y <= baseY + 2)
                        {
                            tex.SetPixel(x, y, ink);
                        }
                        else
                        {
                            float mossWave = Mathf.Sin(nx * 4.8f + i * 1.9f) * 0.11f;
                            if (ny > 0.62f + mossWave)
                            {
                                Color mc = (ny > 0.78f + mossWave && nx < 0.25f) ? mossLight : mossDark;
                                tex.SetPixel(x, y, mc);
                            }
                            else
                            {
                                Color rc = (nx < -0.22f && ny > 0.28f) ? stoneLight
                                    : ((nx > 0.34f || ny < 0.18f) ? stoneDark : stoneMid);
                                tex.SetPixel(x, y, rc);
                            }
                        }
                    }
                }
            }

            // Pequenos tufos de relva integrando a base das pedras ao solo (sem flores redondas soltas)
            int[] tx = { 24 * S, 56 * S, 96 * S, 122 * S };
            for (int t = 0; t < tx.Length; t++)
            {
                FillEllipse(tex, tx[t], 16 * S, 7 * S, 3 * S, mossDark);
                FillEllipse(tex, tx[t] - 2, 18 * S, 4 * S, 2 * S, mossLight);
            }

            tex.Apply();
            cachedMossyStones = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 15f * S / (float)h), 100f * S);
            return cachedMossyStones;
        }

        /// <summary>
        /// Placa direcional de madeira com setas de caminhos e símbolos esculpidos estilo 2D Cartoon/Storybook
        /// (340x400, 210 PPU — contorno #2B1812 padronizado em ~0.019u igual à protagonista).
        /// </summary>
        public static Sprite CreateDirectionalTrailSignSprite(int variant)
        {
            int key = Mathf.Abs(variant) % 3;
            if (directionalSignCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            const int S = 2;
            int w = 170 * S, h = 200 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.17f, 0.095f, 0.07f, 1f);
            Color woodDark = new Color(0.49f, 0.28f, 0.14f, 1f);
            Color woodMid = new Color(0.69f, 0.44f, 0.23f, 1f);
            Color woodLight = new Color(0.87f, 0.64f, 0.39f, 1f);
            Color symbolCol = new Color(0.98f, 0.92f, 0.74f, 1f);
            Color moss = new Color(0.36f, 0.66f, 0.24f, 1f);
            int o = 4; // 4px @ 210 PPU ≈ 0.019 world units (igual a girl_bike.png!)

            // Base de pedras e flores no pé do poste
            FillEllipse(tex, 68 * S, 16 * S, 20 * S + o, 8 * S + o, ink);
            FillEllipse(tex, 68 * S, 16 * S, 20 * S, 8 * S, new Color(0.64f, 0.60f, 0.56f, 1f));
            FillEllipse(tex, 100 * S, 14 * S, 16 * S + o, 7 * S + o, ink);
            FillEllipse(tex, 100 * S, 14 * S, 16 * S, 7 * S, new Color(0.74f, 0.70f, 0.65f, 1f));

            // Poste vertical de carvalho
            FillRect(tex, 78 * S - o, 14 * S - o, 92 * S + o, 172 * S + o, ink);
            FillRect(tex, 78 * S, 14 * S, 92 * S, 172 * S, woodMid);
            FillRect(tex, 78 * S, 14 * S, 82 * S, 172 * S, woodDark);
            FillRect(tex, 88 * S, 14 * S, 91 * S, 172 * S, woodLight);
            FillCircle(tex, 85 * S, 176 * S, 8 * S + o, ink);
            FillCircle(tex, 85 * S, 176 * S, 8 * S, woodLight);

            // Tábua direcional superior apontando para a direita
            FillRect(tex, 36 * S - o, 130 * S - o, 134 * S, 154 * S + o, ink);
            FillTriangle(tex, 134 * S - 2, 127 * S - o, 134 * S - 2, 157 * S + o, 153 * S + o + 2, 142 * S, ink);
            FillRect(tex, 36 * S, 130 * S, 134 * S, 154 * S, woodLight);
            FillTriangle(tex, 134 * S, 127 * S, 134 * S, 157 * S, 153 * S, 142 * S, woodLight);
            FillRect(tex, 36 * S, 130 * S, 132 * S, 135 * S, woodMid);

            // Tábua direcional inferior apontando para a esquerda
            FillRect(tex, 36 * S, 94 * S - o, 134 * S + o, 116 * S + o, ink);
            FillTriangle(tex, 36 * S + 2, 91 * S - o, 36 * S + 2, 119 * S + o, 19 * S - o - 2, 105 * S, ink);
            FillRect(tex, 36 * S, 94 * S, 134 * S, 116 * S, woodMid);
            FillTriangle(tex, 36 * S, 91 * S, 36 * S, 119 * S, 19 * S, 105 * S, woodMid);
            FillRect(tex, 38 * S, 111 * S, 134 * S, 116 * S, woodLight);

            // Símbolos pintados nas placas (estrela/pegada/flor conforme variante)
            if (key == 0)
            {
                FillCircle(tex, 56 * S, 141 * S, 4 * S + 2, ink);
                FillCircle(tex, 56 * S, 141 * S, 4 * S, symbolCol);
                FillCircle(tex, 50 * S, 148 * S, 2 * S, symbolCol);
                FillCircle(tex, 56 * S, 150 * S, 2 * S, symbolCol);
                FillCircle(tex, 62 * S, 148 * S, 2 * S, symbolCol);
            }
            else if (key == 1)
            {
                FillCircle(tex, 56 * S, 142 * S, 5 * S + 2, ink);
                FillCircle(tex, 56 * S, 142 * S, 5 * S, new Color(1f, 0.84f, 0.26f, 1f));
            }
            else
            {
                FillTriangle(tex, 48 * S, 134 * S, 64 * S, 134 * S, 56 * S, 151 * S, ink);
                FillTriangle(tex, 50 * S, 135 * S, 62 * S, 135 * S, 56 * S, 149 * S, moss);
            }
            FillRect(tex, 72 * S, 143 * S, 124 * S, 146 * S, woodDark);
            FillRect(tex, 72 * S, 137 * S, 112 * S, 140 * S, woodDark);
            FillRect(tex, 48 * S, 104 * S, 114 * S, 107 * S, symbolCol);

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.05f), 105f * S);
            directionalSignCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Casinha de pássaros artesanal em poste de madeira com passarinho pousado e lanterninha (140x210, 105 PPU).
        /// </summary>
        private static Sprite cachedStallAwningDetail;
        private static Sprite cachedBenchPotAccent;

        /// <summary>Textura de costura, listras suaves e sombra pendente sob o toldo da barraca de mercado.</summary>
        public static Sprite CreateStallAwningDetailSprite()
        {
            if (cachedStallAwningDetail != null) return cachedStallAwningDetail;
            int w = 220, h = 44;
            Texture2D tex = CreateBlankTex(w, h);
            Color shade = new Color(0.24f, 0.14f, 0.10f, 0.24f);
            Color stitch = new Color(0.98f, 0.94f, 0.84f, 0.55f);
            Color fabricStripe = new Color(0.82f, 0.34f, 0.24f, 0.22f);

            for (int x = 12; x < w - 12; x++)
            {
                bool stripe = ((x / 18) % 2 == 0);
                int scallop = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin((x - 12) * Mathf.PI / 18f)) * 5f);
                for (int y = 6 + scallop; y < 34; y++)
                {
                    if (stripe && y > 14) tex.SetPixel(x, y, fabricStripe);
                }
                // Sombra suave projetada logo abaixo da franja do toldo
                for (int y = 2 + scallop; y < 8 + scallop; y++)
                    tex.SetPixel(x, y, shade);
                if (x % 6 < 3)
                    tex.SetPixel(x, 12 + scallop, stitch);
            }
            tex.Apply();
            cachedStallAwningDetail = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 86f);
            return cachedStallAwningDetail;
        }

        /// <summary>Ramalhete complementar de lavanda, botões amarelos e folhagem pendente para enriquecer o vaso do banco.</summary>
        public static Sprite CreateBenchPotAccentSprite()
        {
            if (cachedBenchPotAccent != null) return cachedBenchPotAccent;
            int w = 96, h = 76;
            Texture2D tex = CreateBlankTex(w, h);
            Color leafDark = new Color(0.20f, 0.44f, 0.16f, 0.96f);
            Color leafLight = new Color(0.42f, 0.68f, 0.24f, 0.96f);
            Color lavender = new Color(0.68f, 0.50f, 0.88f, 0.98f);
            Color lavenderHi = new Color(0.86f, 0.76f, 0.98f, 0.98f);
            Color buttercup = new Color(0.99f, 0.86f, 0.26f, 0.98f);
            Color daisy = new Color(0.99f, 0.98f, 0.92f, 0.98f);

            // Folhagem pendente suave nas laterais do vaso
            FillEllipse(tex, 26, 22, 12, 6, leafDark);
            FillEllipse(tex, 70, 20, 12, 6, leafDark);
            FillEllipse(tex, 28, 25, 8, 4, leafLight);
            FillEllipse(tex, 68, 23, 8, 4, leafLight);

            // Hastes de lavanda roxa
            int[] lavX = { 34, 42, 58 };
            int[] lavH = { 54, 62, 56 };
            for (int i = 0; i < lavX.Length; i++)
            {
                FillRect(tex, lavX[i], 24, lavX[i] + 1, lavH[i] - 6, leafDark);
                for (int b = 0; b < 4; b++)
                {
                    FillCircle(tex, lavX[i], lavH[i] - b * 5, 3, lavender);
                    FillCircle(tex, lavX[i] - 1, lavH[i] - b * 5 + 1, 1, lavenderHi);
                }
            }

            // Margaridas e botões amarelos complementares
            FillCircle(tex, 24, 34, 4, daisy);
            FillCircle(tex, 24, 34, 2, buttercup);
            FillCircle(tex, 72, 32, 4, buttercup);
            FillCircle(tex, 50, 44, 4, daisy);
            FillCircle(tex, 50, 44, 2, buttercup);

            tex.Apply();
            cachedBenchPotAccent = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.25f), 115f);
            return cachedBenchPotAccent;
        }

        public static Sprite CreateBirdhousePostSprite()
        {
            if (cachedBirdhousePost != null) return cachedBirdhousePost;
            const int S = 2;
            int w = 240 * S, h = 270 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.24f, 0.14f, 0.09f, 0.90f);
            Color baseShadeOuter = new Color(0.12f, 0.18f, 0.09f, 0.18f);
            Color baseShadeInner = new Color(0.10f, 0.16f, 0.08f, 0.34f);
            Color barkDark = new Color(0.38f, 0.21f, 0.11f, 1f);
            Color barkMid = new Color(0.58f, 0.35f, 0.17f, 1f);
            Color barkLight = new Color(0.76f, 0.51f, 0.27f, 1f);
            Color woodDark = new Color(0.44f, 0.25f, 0.12f, 1f);
            Color woodMid = new Color(0.68f, 0.43f, 0.21f, 1f);
            Color woodLight = new Color(0.90f, 0.70f, 0.42f, 1f);
            Color leafDeep = new Color(0.18f, 0.44f, 0.18f, 1f);
            Color leafMid = new Color(0.31f, 0.62f, 0.22f, 1f);
            Color leafBright = new Color(0.52f, 0.78f, 0.26f, 1f);
            Color leafSun = new Color(0.74f, 0.88f, 0.34f, 1f);
            Color stoneDark = new Color(0.44f, 0.43f, 0.40f, 1f);
            Color stoneMid = new Color(0.64f, 0.62f, 0.58f, 1f);
            Color roofDark = new Color(0.64f, 0.21f, 0.17f, 1f);
            Color roofRed = new Color(0.84f, 0.30f, 0.23f, 1f);
            Color roofLight = new Color(0.95f, 0.49f, 0.36f, 1f);
            Color mossDark = new Color(0.24f, 0.48f, 0.17f, 1f);
            Color mossLight = new Color(0.47f, 0.72f, 0.26f, 1f);

            // 1. Sombra de contato difusa sob o poste/tronco da casinha de passarinhos
            FillEllipse(tex, 106 * S, 12 * S, 64 * S, 10 * S, baseShadeOuter);
            FillEllipse(tex, 106 * S, 12 * S, 44 * S, 6 * S, baseShadeInner);

            // 2. Raízes orgânicas e tronco robusto de madeira estilo storybook (sem copa de árvore ao fundo)
            DrawCurvedBranch(tex, new Vector2(96 * S, 16 * S), new Vector2(78 * S, 13 * S), new Vector2(60 * S, 11 * S), 11f, 3.5f, barkDark, barkMid);
            DrawCurvedBranch(tex, new Vector2(114 * S, 16 * S), new Vector2(134 * S, 13 * S), new Vector2(150 * S, 11 * S), 11f, 3.5f, barkDark, barkMid);
            for (int y = 12 * S; y <= 176 * S; y++)
            {
                float t = (y - 12f * S) / (164f * S);
                float sway = Mathf.Sin(t * Mathf.PI * 0.9f) * 5.5f * S;
                float cx = 104f * S - sway;
                int halfW = Mathf.RoundToInt(Mathf.Lerp(17.5f, 10.0f, Mathf.SmoothStep(0f, 0.55f, t)) * S);
                int ix = Mathf.RoundToInt(cx);
                FillRect(tex, ix - halfW - 2, y, ix + halfW + 2, y, ink);
                FillRect(tex, ix - halfW, y, ix + halfW, y, barkMid);
                FillRect(tex, ix - halfW, y, ix - halfW + 6 * S, y, barkDark);
                FillRect(tex, ix + halfW - 5 * S, y, ix + halfW - 1, y, barkLight);
            }
            // Textura sutil de casca no tronco
            for (int y = 24 * S; y < 170 * S; y += 18)
            {
                float t = (y - 12f * S) / (174f * S);
                int ix = Mathf.RoundToInt(104f * S - Mathf.Sin(t * Mathf.PI * 0.9f) * 5.5f * S);
                FillRect(tex, ix - 3 * S, y, ix - 2 * S, y + 9, barkDark);
                FillRect(tex, ix + 4 * S, y + 5, ix + 5 * S, y + 13, barkLight);
            }

            // 4. Galho esquerdo (com lanterna acolhedora) e galho direito robusto (suporte da casinha + poleiro para os passarinhos!)
            DrawCurvedBranch(tex, new Vector2(92 * S, 134 * S), new Vector2(72 * S, 144 * S), new Vector2(52 * S, 140 * S), 10f, 5.5f, ink, barkMid);
            DrawCurvedBranch(tex, new Vector2(92 * S, 136 * S), new Vector2(72 * S, 146 * S), new Vector2(54 * S, 142 * S), 4.5f, 2.5f, barkMid, barkLight);

            // Galho principal de pouso à direita (y ~ 122*S no trecho aberto x = 158..204*S para os passarinhos pousarem!)
            DrawCurvedBranch(tex, new Vector2(108 * S, 128 * S), new Vector2(154 * S, 120 * S), new Vector2(212 * S, 124 * S), 14f, 6.5f, ink, barkMid);
            DrawCurvedBranch(tex, new Vector2(108 * S, 130 * S), new Vector2(154 * S, 123 * S), new Vector2(208 * S, 126 * S), 6.5f, 3.0f, barkMid, barkLight);
            // Ramificação superior do galho direito com folhinhas frescas
            DrawCurvedBranch(tex, new Vector2(182 * S, 123 * S), new Vector2(198 * S, 134 * S), new Vector2(214 * S, 144 * S), 6.5f, 3.0f, ink, barkMid);

            // Folhinhas frescas apenas na ponta do galho de pouso (sem copa grande atrás da casinha)
            DrawOrganicFoliageLobe(tex, 208 * S, 144 * S, 22 * S, 16 * S, leafMid, leafBright, leafDeep);
            DrawOrganicFoliageLobe(tex, 214 * S, 134 * S, 15 * S, 11 * S, leafBright, leafSun, leafMid);

            // Contorno suave de livro ilustrado ao redor do tronco e dos galhos
            ApplyStorybookOutline(tex, ink, 2);

            // 5. Lanterna âmbar pendurada no galho esquerdo
            FillRect(tex, 58 * S, 128 * S, 60 * S, 140 * S, ink);
            FillRect(tex, 50 * S, 106 * S, 68 * S, 129 * S, ink);
            FillRect(tex, 52 * S, 108 * S, 66 * S, 127 * S, new Color(0.98f, 0.78f, 0.28f, 1f));
            FillRect(tex, 54 * S, 111 * S, 64 * S, 124 * S, new Color(1f, 0.95f, 0.65f, 1f));
            FillRect(tex, 58 * S, 108 * S, 60 * S, 127 * S, ink);

            // 6. Casinha de passarinhos MAIOR e acolhedora apoiada sobre o galho junto ao tronco (x = 92..158*S, y = 128..208*S)
            // Mão-francesa de apoio sob a casinha
            DrawCurvedBranch(tex, new Vector2(106 * S, 112 * S), new Vector2(118 * S, 120 * S), new Vector2(130 * S, 128 * S), 5.0f, 3.8f, ink, woodMid);
            // Base / varandinha da casinha
            FillRect(tex, 88 * S, 126 * S, 162 * S, 134 * S, ink);
            FillRect(tex, 90 * S, 128 * S, 160 * S, 132 * S, woodMid);
            // Corpo de tábuas de madeira mel
            FillRect(tex, 94 * S, 132 * S, 156 * S, 178 * S, ink);
            FillRect(tex, 96 * S, 134 * S, 154 * S, 176 * S, woodLight);
            for (int px = 105 * S; px < 152 * S; px += 9 * S)
                FillRect(tex, px, 134 * S, px + 1, 176 * S, woodMid);
            FillRect(tex, 96 * S, 171 * S, 154 * S, 176 * S, woodDark); // Sombra sob o beiral

            // Entrada redonda grande com aro de madeira e poleiro frontal
            FillCircle(tex, 125 * S, 156 * S, 12 * S, ink);
            FillCircle(tex, 125 * S, 156 * S, 10 * S, new Color(0.15f, 0.08f, 0.05f, 1f));
            FillRect(tex, 118 * S, 138 * S, 132 * S, 144 * S, ink);
            FillRect(tex, 119 * S, 139 * S, 131 * S, 143 * S, woodMid);

            // Telhadinho em duas águas mais amplo com telhas vermelhas e musgo
            FillTriangle(tex, 82 * S, 174 * S, 168 * S, 174 * S, 125 * S, 212 * S, ink);
            FillTriangle(tex, 86 * S, 176 * S, 164 * S, 176 * S, 125 * S, 208 * S, roofRed);
            FillTriangle(tex, 91 * S, 176 * S, 125 * S, 176 * S, 125 * S, 206 * S, roofLight);
            for (int row = 0; row < 4; row++)
            {
                int ry = (180 + row * 7) * S;
                int halfSpan = (32 - row * 7) * S;
                for (int tx = 125 * S - halfSpan; tx <= 125 * S + halfSpan; tx += 8 * S)
                    FillEllipse(tex, tx, ry, 4 * S, 2 * S, roofDark);
            }
            FillEllipse(tex, 106 * S, 179 * S, 9 * S, 3 * S, mossDark);
            FillEllipse(tex, 105 * S, 180 * S, 6 * S, 2 * S, mossLight);

            // 7. Base natural com pedrinhas musgosas, relva e florzinhas silvestres
            FillEllipse(tex, 82 * S, 16 * S, 13 * S, 7 * S, ink);
            FillEllipse(tex, 82 * S, 16 * S, 11 * S, 5 * S, stoneDark);
            FillEllipse(tex, 81 * S, 18 * S, 7 * S, 3 * S, stoneMid);
            FillEllipse(tex, 128 * S, 15 * S, 11 * S, 6 * S, ink);
            FillEllipse(tex, 128 * S, 15 * S, 9 * S, 4 * S, stoneDark);
            FillEllipse(tex, 127 * S, 17 * S, 6 * S, 2 * S, stoneMid);
            FillEllipse(tex, 105 * S, 14 * S, 32 * S, 7 * S, mossDark);
            FillEllipse(tex, 104 * S, 16 * S, 23 * S, 5 * S, mossLight);
            int[] baseBlades = { 72 * S, 86 * S, 96 * S, 112 * S, 124 * S, 136 * S };
            for (int i = 0; i < baseBlades.Length; i++)
            {
                int lean = (i < 3 ? -6 : 6);
                int bh = (11 + (i % 3) * 4) * S;
                DrawCurvedBranch(tex, new Vector2(baseBlades[i], 13 * S), new Vector2(baseBlades[i] + lean * 0.5f, 13 * S + bh * 0.55f),
                    new Vector2(baseBlades[i] + lean, 13 * S + bh), 2.4f, 0.8f, mossDark, mossLight);
            }
            FillCircle(tex, 84 * S, 21 * S, 3, new Color(1f, 0.90f, 0.34f, 1f));
            FillCircle(tex, 124 * S, 20 * S, 3, new Color(0.98f, 0.98f, 0.92f, 1f));

            tex.Apply();
            cachedBirdhousePost = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 12f / h), 88f * S);
            return cachedBirdhousePost;
        }

        /// <summary>
        /// Toca acolhedora entre raízes com sombreamento orgânico, musgo e folhagem em resolução 2x.
        /// </summary>
        public static Sprite CreateAnimalBurrowSprite()
        {
            if (cachedAnimalBurrow != null && cachedAnimalBurrow.texture != null) return cachedAnimalBurrow;

            Texture2D burrowTex = Resources.Load<Texture2D>("Floresta/toca_animais");
            if (burrowTex != null)
            {
                burrowTex.filterMode = FilterMode.Bilinear;
                burrowTex.wrapMode = TextureWrapMode.Clamp;
                float ppu = Mathf.Max(180f, burrowTex.width / 2.05f);
                cachedAnimalBurrow = Sprite.Create(
                    burrowTex,
                    new Rect(0f, 0f, burrowTex.width, burrowTex.height),
                    new Vector2(0.5f, 0.06f),
                    ppu,
                    0,
                    SpriteMeshType.FullRect);
                return cachedAnimalBurrow;
            }

            Sprite loadedSp = Resources.Load<Sprite>("Floresta/toca_animais");
            if (loadedSp != null)
            {
                cachedAnimalBurrow = loadedSp;
                return cachedAnimalBurrow;
            }

            const int S = 2;
            int w = 170 * S, h = 104 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.24f, 0.14f, 0.09f, 0.80f);
            Color baseShadeOuter = new Color(0.13f, 0.20f, 0.10f, 0.18f);
            Color baseShadeInner = new Color(0.10f, 0.17f, 0.08f, 0.34f);
            Color earthDark = new Color(0.38f, 0.23f, 0.13f, 1f);
            Color earthMid = new Color(0.55f, 0.36f, 0.20f, 1f);
            Color earthLight = new Color(0.68f, 0.47f, 0.28f, 1f);
            Color mossDeep = new Color(0.20f, 0.42f, 0.15f, 1f);
            Color mossDark = new Color(0.27f, 0.50f, 0.19f, 1f);
            Color mossLight = new Color(0.48f, 0.72f, 0.26f, 1f);
            Color hollowRim = new Color(0.26f, 0.14f, 0.08f, 1f);
            Color hollow = new Color(0.14f, 0.07f, 0.05f, 1f);

            // Sombra de contato difusa em duas camadas ancorando a toca na margem
            FillEllipse(tex, 85 * S, 11 * S, 72 * S, 9 * S, baseShadeOuter);
            FillEllipse(tex, 85 * S, 11 * S, 58 * S, 5 * S, baseShadeInner);

            // Cúpula terrosa com textura suave e cobertura de musgo integrada
            FillEllipse(tex, 85 * S, 34 * S, 60 * S, 31 * S, ink);
            FillEllipse(tex, 85 * S, 34 * S, 58 * S, 29 * S, earthDark);
            FillEllipse(tex, 84 * S, 37 * S, 53 * S, 25 * S, earthMid);
            FillEllipse(tex, 78 * S, 42 * S, 38 * S, 16 * S, earthLight);

            // Cobertura irregular de musgo e relva no topo
            FillEllipse(tex, 85 * S, 50 * S, 50 * S, 18 * S, mossDeep);
            FillEllipse(tex, 72 * S, 52 * S, 32 * S, 13 * S, mossDark);
            FillEllipse(tex, 102 * S, 50 * S, 26 * S, 12 * S, mossDark);
            FillEllipse(tex, 80 * S, 55 * S, 34 * S, 10 * S, mossLight);

            // Raízes arqueadas emoldurando a entrada da toca
            DrawCurvedBranch(tex, new Vector2(54 * S, 14 * S), new Vector2(60 * S, 44 * S), new Vector2(84 * S, 50 * S), 5.2f, 3.0f, earthDark, earthLight);
            DrawCurvedBranch(tex, new Vector2(116 * S, 14 * S), new Vector2(110 * S, 44 * S), new Vector2(86 * S, 50 * S), 5.0f, 2.8f, earthDark, earthMid);

            // Entrada arqueada com profundidade suave
            FillEllipse(tex, 85 * S, 25 * S, 22 * S, 20 * S, hollowRim);
            FillEllipse(tex, 85 * S, 24 * S, 19 * S, 17 * S, hollow);
            // Brilho discreto e acolhedor no interior
            FillCircle(tex, 79 * S, 25 * S, 2 * S, new Color(1f, 0.90f, 0.54f, 0.85f));
            FillCircle(tex, 91 * S, 25 * S, 2 * S, new Color(1f, 0.90f, 0.54f, 0.85f));

            // Lâminas de relva nas laterais integrando a toca ao gramado
            int[] grassX = { 26 * S, 36 * S, 46 * S, 124 * S, 134 * S, 144 * S };
            for (int i = 0; i < grassX.Length; i++)
            {
                int lean = (i < 3 ? -6 : 6);
                int gh = (11 + (i % 3) * 4) * S;
                DrawCurvedBranch(tex, new Vector2(grassX[i], 11 * S), new Vector2(grassX[i] + lean * 0.5f, 11 * S + gh * 0.55f),
                    new Vector2(grassX[i] + lean, 11 * S + gh), 2.3f, 0.8f, mossDark, mossLight);
            }

            tex.Apply();
            cachedAnimalBurrow = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.10f), 100f * S);
            return cachedAnimalBurrow;
        }

        /// <summary>Monte detalhado de terra fofa e revolvida para o segredo do esquilo, integrado ao gramado.</summary>
        public static Sprite CreateDigSiteSoilPatchSprite()
        {
            if (cachedDigSiteSoilPatch != null) return cachedDigSiteSoilPatch;

            const int w = 256;
            const int h = 96;
            Texture2D tex = CreateBlankTex(w, h);
            Color outline = new Color(0.22f, 0.12f, 0.08f, 0.96f);
            Color softShadow = new Color(0.10f, 0.14f, 0.08f, 0.26f);
            Color earthDeep = new Color(0.28f, 0.18f, 0.10f, 1f);
            Color earthDark = new Color(0.42f, 0.28f, 0.16f, 1f);
            Color earthMid = new Color(0.58f, 0.41f, 0.24f, 1f);
            Color earthLight = new Color(0.72f, 0.54f, 0.34f, 1f);
            Color pebbleDark = new Color(0.46f, 0.44f, 0.40f, 1f);
            Color pebbleLight = new Color(0.72f, 0.70f, 0.65f, 1f);
            Color mossDark = new Color(0.22f, 0.42f, 0.16f, 1f);
            Color mossMid = new Color(0.35f, 0.57f, 0.21f, 1f);
            Color mossLight = new Color(0.52f, 0.75f, 0.28f, 1f);
            Color glintCyan = new Color(0.68f, 0.94f, 1f, 0.95f);

            // 1. Sombra de contato suave sob a base
            FillEllipse(tex, 128, 22, 112, 16, softShadow);

            // 2. Borda externa irregular de terra revolvida + cavidade central
            FillEllipse(tex, 128, 36, 98, 24, outline);
            FillEllipse(tex, 128, 37, 94, 21, earthDark);
            FillEllipse(tex, 128, 39, 86, 17, earthMid);

            // Montinhos laterais de terra solta (dão volume 2.5D ao invés de disco chapado!)
            FillEllipse(tex, 74, 42, 28, 13, outline);
            FillEllipse(tex, 74, 43, 25, 11, earthMid);
            FillEllipse(tex, 72, 46, 17, 7, earthLight);

            FillEllipse(tex, 182, 41, 26, 12, outline);
            FillEllipse(tex, 182, 42, 23, 10, earthMid);
            FillEllipse(tex, 180, 45, 15, 6, earthLight);

            FillEllipse(tex, 126, 48, 38, 14, outline);
            FillEllipse(tex, 126, 49, 34, 12, earthMid);
            FillEllipse(tex, 124, 52, 24, 7, earthLight);

            // Covinha central escavada (sombra funda onde o esquilo cava)
            FillEllipse(tex, 128, 36, 44, 10, outline);
            FillEllipse(tex, 128, 35, 40, 8, earthDeep);

            // 3. Torrões de terra e pedrinhas na borda
            for (int i = 0; i < 16; i++)
            {
                int cx = 42 + (i * 29) % 172;
                int cy = 24 + (i * 11) % 24;
                if (i % 4 == 0)
                {
                    FillEllipse(tex, cx, cy, 6, 4, outline);
                    FillEllipse(tex, cx, cy, 4, 3, pebbleDark);
                    FillEllipse(tex, cx - 1, cy + 1, 2, 1, pebbleLight);
                }
                else
                {
                    FillEllipse(tex, cx, cy, 4, 3, (i % 2 == 0) ? earthDark : earthLight);
                }
            }

            // 4. Pequena ponta de cristal brilhando na terra fofa
            FillTriangle(tex, 124, 37, 132, 37, 128, 45, outline);
            FillTriangle(tex, 125, 38, 131, 38, 128, 44, glintCyan);

            // 5. Tufos orgânicos de grama integrando a base esquerda, direita e frente ao gramado
            int[] tuftXs = { 34, 48, 66, 188, 206, 220 };
            for (int i = 0; i < tuftXs.Length; i++)
            {
                int gx = tuftXs[i];
                int gy = 25 + (i % 2) * 3;
                FillEllipse(tex, gx, gy, 11, 5, mossDark);
                DrawCurvedBranch(tex, new Vector2(gx - 4, gy), new Vector2(gx - 7, gy + 8), new Vector2(gx - 9, gy + 13), 2.2f, 0.8f, mossDark, mossMid);
                DrawCurvedBranch(tex, new Vector2(gx, gy), new Vector2(gx + 2, gy + 10), new Vector2(gx + 4, gy + 16), 2.3f, 0.8f, mossDark, mossLight);
                DrawCurvedBranch(tex, new Vector2(gx + 5, gy), new Vector2(gx + 8, gy + 7), new Vector2(gx + 10, gy + 12), 2.0f, 0.7f, mossDark, mossMid);
            }

            tex.Apply();
            // Pivot na base da terra: em UpperVergeY, o sprite cresce para cima sem invadir a faixa das rodas.
            cachedDigSiteSoilPatch = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.14f), 135f);
            return cachedDigSiteSoilPatch;
        }

        /// <summary>
        /// Cesto de vime trançado, caixote rústico de madeira e vaso de flores de terracota (160x96, 100 PPU, contorno #381A12).
        /// </summary>
        public static Sprite CreatePicnicBasketAndCrateSprite()
        {
            if (cachedPicnicCrate != null) return cachedPicnicCrate;
            int w = 160, h = 96;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.22f, 0.10f, 0.07f, 1f);
            Color woodDark = new Color(0.50f, 0.28f, 0.13f, 1f);
            Color woodMid = new Color(0.72f, 0.46f, 0.23f, 1f);
            Color woodLight = new Color(0.88f, 0.64f, 0.36f, 1f);
            Color wicker = new Color(0.86f, 0.66f, 0.34f, 1f);
            Color clothRed = new Color(0.92f, 0.32f, 0.34f, 1f);

            // Caixote de madeira à esquerda
            FillRect(tex, 18, 10, 74, 56, ink);
            FillRect(tex, 20, 12, 72, 54, woodMid);
            FillRect(tex, 20, 24, 72, 26, ink);
            FillRect(tex, 20, 38, 72, 40, ink);
            FillRect(tex, 20, 48, 72, 54, woodLight);

            // Maçãs e pote de mel sobre o caixote
            FillCircle(tex, 36, 62, 8, ink);
            FillCircle(tex, 36, 62, 6, new Color(0.90f, 0.20f, 0.20f, 1f));
            FillRect(tex, 50, 56, 66, 72, ink);
            FillRect(tex, 52, 58, 64, 70, new Color(0.98f, 0.78f, 0.22f, 1f));

            // Cesta de piquenique de vime à direita
            FillRect(tex, 80, 10, 138, 44, ink);
            FillRect(tex, 82, 12, 136, 42, wicker);
            for (int x = 88; x <= 132; x += 8)
            {
                FillRect(tex, x, 12, x + 2, 42, woodDark);
            }
            // Toalha xadrez vermelha e branca saindo da cesta
            FillRect(tex, 78, 40, 140, 48, ink);
            for (int x = 80; x < 138; x += 6)
            {
                FillRect(tex, x, 42, x + 5, 46, ((x / 6) % 2 == 0) ? clothRed : Color.white);
            }

            tex.Apply();
            cachedPicnicCrate = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.08f), 100f);
            return cachedPicnicCrate;
        }

        /// <summary>
        /// Mesa de piquenique de madeira com toalha xadrez caída e cesta de vime sobre a toalha (440x248, 184 PPU).
        /// </summary>
        public static Sprite CreatePicnicTableWithBlanketAndBasketSprite()
        {
            if (cachedPicnicTable != null) return cachedPicnicTable;

            const int S = 2;
            int w = 220 * S, h = 124 * S;
            Texture2D tex = CreateBlankTex(w, h);

            Color ink = new Color(0.22f, 0.10f, 0.07f, 0.96f);
            Color woodDark = new Color(0.46f, 0.25f, 0.12f, 1f);
            Color woodMid = new Color(0.70f, 0.44f, 0.21f, 1f);
            Color woodLight = new Color(0.88f, 0.64f, 0.36f, 1f);
            Color clothRed = new Color(0.88f, 0.26f, 0.28f, 1f);
            Color clothRedDark = new Color(0.68f, 0.16f, 0.19f, 1f);
            Color clothCream = new Color(0.99f, 0.95f, 0.86f, 1f);
            Color clothCreamShade = new Color(0.89f, 0.82f, 0.70f, 1f);
            Color wicker = new Color(0.86f, 0.66f, 0.34f, 1f);
            Color wickerDark = new Color(0.62f, 0.42f, 0.18f, 1f);

            // 1. Pernas inclinadas da mesa de piquenique (em A) e travessa inferior
            DrawCurvedBranch(tex, new Vector2(68 * S, 10 * S), new Vector2(80 * S, 32 * S), new Vector2(92 * S, 54 * S), 5.5f, 5.0f, ink, woodDark);
            DrawCurvedBranch(tex, new Vector2(152 * S, 10 * S), new Vector2(140 * S, 32 * S), new Vector2(128 * S, 54 * S), 5.5f, 5.0f, ink, woodDark);
            FillRect(tex, 42 * S, 24 * S, 178 * S, 32 * S, ink);
            FillRect(tex, 44 * S, 26 * S, 176 * S, 30 * S, woodDark);

            // 2. Bancos laterais integrados (esquerdo e direito)
            FillRect(tex, 32 * S, 10 * S, 42 * S, 34 * S, ink);
            FillRect(tex, 34 * S, 12 * S, 40 * S, 32 * S, woodDark);
            FillRect(tex, 178 * S, 10 * S, 188 * S, 34 * S, ink);
            FillRect(tex, 180 * S, 12 * S, 186 * S, 32 * S, woodDark);

            FillRect(tex, 20 * S, 32 * S, 64 * S, 42 * S, ink);
            FillRect(tex, 22 * S, 34 * S, 62 * S, 40 * S, woodMid);
            FillRect(tex, 22 * S, 38 * S, 62 * S, 40 * S, woodLight);

            FillRect(tex, 156 * S, 32 * S, 200 * S, 42 * S, ink);
            FillRect(tex, 158 * S, 34 * S, 198 * S, 40 * S, woodMid);
            FillRect(tex, 158 * S, 38 * S, 198 * S, 40 * S, woodLight);

            // 3. Tampo amplo de tábuas da mesa
            FillRect(tex, 42 * S, 50 * S, 178 * S, 64 * S, ink);
            FillRect(tex, 44 * S, 52 * S, 176 * S, 62 * S, woodMid);
            FillRect(tex, 44 * S, 58 * S, 176 * S, 62 * S, woodLight);
            FillRect(tex, 44 * S, 52 * S, 176 * S, 55 * S, woodDark);

            // 4. Toalha xadrez vermelha e creme sobre a mesa com dobra caída na frente
            int clothLeft = 70 * S;
            int clothRight = 152 * S;
            int clothTop = 64 * S;
            int clothDrop = 40 * S;
            FillRect(tex, clothLeft - 2, clothDrop - 2, clothRight + 2, clothTop + 2, ink);
            int cell = 8 * S;
            for (int y = clothDrop; y <= clothTop; y++)
            {
                bool isFrontFold = y < 56 * S;
                int cy = (y - clothDrop) / cell;
                for (int x = clothLeft; x <= clothRight; x++)
                {
                    int cx = (x - clothLeft) / cell;
                    bool isRed = ((cx + cy) % 2 == 0);
                    Color c = isRed
                        ? (isFrontFold ? clothRedDark : clothRed)
                        : (isFrontFold ? clothCreamShade : clothCream);
                    tex.SetPixel(x, y, c);
                }
            }
            // Borda inferior ondulada sutil da toalha
            FillRect(tex, clothLeft, clothDrop, clothRight, clothDrop + 2, ink);

            // 5. Cesta de piquenique de vime sobre a toalha (com alça, maçã e potinho de mel)
            int bx0 = 92 * S, bx1 = 136 * S, by0 = 64 * S, by1 = 88 * S;
            // Alça arqueada da cesta
            DrawCurvedBranch(tex, new Vector2(96 * S, by1), new Vector2(114 * S, 108 * S), new Vector2(132 * S, by1), 4.0f, 3.6f, ink, wickerDark);
            // Corpo trançado
            FillRect(tex, bx0 - 2, by0 - 2, bx1 + 2, by1 + 2, ink);
            FillRect(tex, bx0, by0, bx1, by1, wicker);
            for (int wx = bx0 + 6 * S; wx < bx1; wx += 7 * S)
                FillRect(tex, wx, by0, wx + 2, by1, wickerDark);
            for (int wy = by0 + 6 * S; wy < by1; wy += 7 * S)
                FillRect(tex, bx0, wy, bx1, wy + 2, wickerDark);
            // Tampa entreaberta com maçã e mel
            FillRect(tex, bx0 - 2 * S, by1 - 2, bx1 + 2 * S, by1 + 5 * S, ink);
            FillRect(tex, bx0 - S, by1, bx1 + S, by1 + 4 * S, woodLight);
            FillCircle(tex, 102 * S, by1 + 7 * S, 5 * S, ink);
            FillCircle(tex, 102 * S, by1 + 7 * S, 4 * S, new Color(0.88f, 0.22f, 0.20f, 1f));
            FillRect(tex, 118 * S, by1 + 2 * S, 129 * S, by1 + 12 * S, ink);
            FillRect(tex, 119 * S, by1 + 3 * S, 128 * S, by1 + 11 * S, new Color(0.96f, 0.78f, 0.24f, 1f));

            tex.Apply();
            cachedPicnicTable = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.08f), 92f * S);
            return cachedPicnicTable;
        }
    }
}
