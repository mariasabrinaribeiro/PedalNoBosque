using UnityEngine;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Carrega as artes 2D ilustradas de Assets/Resources/Floresta/
    /// (com fallback seguro caso algum arquivo ainda não tenha sido importado).
    /// </summary>
    public static class FlorestaSpriteFactory
    {
        public enum AnimalKind
        {
            Esquilo,
            Coelho,
            Gato,
            Lobo,
            Quati
        }

        public enum PuppyAnimState
        {
            Feliz,
            Correndo,
            Parado,
            Farejando,
            Curioso,
            RecebendoCarinho,
            NaCestinha,
            Descansando
        }

        private static Sprite cachedSeamlessBgSprite;
        private static Sprite cachedSeamlessRoadStripSprite;
        private static Sprite cachedGirlBikeNoPuppySprite;
        private static Sprite cachedRealWalkingGirlSprite;
        private static Sprite[] cachedWalkingGirlFrames;
        private static Sprite cachedRealRunningPuppySprite;
        private static readonly System.Collections.Generic.Dictionary<int, Sprite[]> cachedPuppyStateFrames =
            new System.Collections.Generic.Dictionary<int, Sprite[]>();
        private static readonly System.Collections.Generic.Dictionary<int, Sprite[]> cachedBasketPuppyStateFrames =
            new System.Collections.Generic.Dictionary<int, Sprite[]>();
        private static Sprite cachedRealParkedBikeSprite;
        private static Texture2D cachedReadableGirlBikeTex;
        private static Texture2D cachedReadableBgTex;

        private static Texture2D GetReadableBgTexture()
        {
            if (cachedReadableBgTex != null) return cachedReadableBgTex;
            Texture2D raw = Resources.Load<Texture2D>("Floresta/bg_floresta");
            if (raw == null) return null;
            cachedReadableBgTex = GetReadableTextureCopy(raw);
            return cachedReadableBgTex;
        }

        private static Texture2D GetReadableTextureCopy(Texture2D source)
        {
            if (source == null) return null;

            // Em Color Space Linear (m_ActiveColorSpace: 1), copiar direto via GetPixels32 quando
            // isReadable == true preserva 100% das cores sRGB originais sem lavar o verde ou a protagonista.
            if (source.isReadable)
            {
                Texture2D directCopy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                directCopy.filterMode = FilterMode.Bilinear;
                directCopy.wrapMode = TextureWrapMode.Clamp;
                directCopy.SetPixels32(source.GetPixels32());
                directCopy.Apply();
                return directCopy;
            }

            RenderTexture rt = RenderTexture.GetTemporary(
                source.width, source.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.filterMode = FilterMode.Bilinear;
            copy.wrapMode = TextureWrapMode.Clamp;
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return copy;
        }

        private static Texture2D GetReadableGirlBikeTexture()
        {
            if (cachedReadableGirlBikeTex != null) return cachedReadableGirlBikeTex;
            Texture2D raw = Resources.Load<Texture2D>("Floresta/girl_bike");
            if (raw == null) return null;
            cachedReadableGirlBikeTex = GetReadableTextureCopy(raw);
            return cachedReadableGirlBikeTex;
        }

        private static Sprite LoadResourceSprite(string resourcePath, float targetWorldHeight, float pivotY = 0f)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;

            float ppu = tex.height / Mathf.Max(0.1f, targetWorldHeight);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, pivotY), ppu);
        }

        private const int PeriodicSeamOverlapPx = 192;

        /// <summary>
        /// Converte uma imagem horizontal em um tile verdadeiramente periódico (sem precisar de flipX!),
        /// fundindo suavemente os últimos PeriodicSeamOverlapPx pixels sobre os primeiros com curva
        /// quíntica C2 e ondulação orgânica por linha para eliminar qualquer linha vertical ou recorte.
        /// </summary>
        private static Color[] MakeHorizontallyPeriodic(Color[] src, int srcW, int h, out int outW, bool organicWave = true)
        {
            int overlap = Mathf.Clamp(PeriodicSeamOverlapPx, 32, srcW / 4);
            outW = srcW - overlap;
            Color[] dst = new Color[outW * h];

            for (int y = 0; y < h; y++)
            {
                int sRow = y * srcW;
                int dRow = y * outW;
                int waveShift = organicWave
                    ? Mathf.RoundToInt(Mathf.Sin(y * 0.035f) * 10f + Mathf.Cos(y * 0.085f) * 5f)
                    : 0;

                for (int x = 0; x < outW; x++)
                {
                    // Região de fusão ampla com pequena ondulação lateral para evitar borda reta perceptível
                    int shiftedX = x + waveShift;
                    if (shiftedX >= 0 && shiftedX < overlap)
                    {
                        float t = Mathf.Clamp01(shiftedX / (float)overlap);
                        // Curva quíntica (derivada 1ª e 2ª nulas nas extremidades => sem faixa de Mach)
                        t = t * t * t * (t * (t * 6f - 15f) + 10f);
                        int rightIdx = Mathf.Clamp(srcW - overlap + x, 0, srcW - 1);
                        Color rightWrap = src[sRow + rightIdx];
                        Color leftOrig = src[sRow + x];
                        dst[dRow + x] = Color.Lerp(rightWrap, leftOrig, t);
                    }
                    else if (shiftedX < 0)
                    {
                        int rightIdx = Mathf.Clamp(srcW - overlap + x, 0, srcW - 1);
                        dst[dRow + x] = src[sRow + rightIdx];
                    }
                    else
                    {
                        dst[dRow + x] = src[sRow + x];
                    }
                }
            }
            return dst;
        }

        /// <summary>
        /// Carrega a paisagem de bg_floresta.png como tile periódico contínuo (flipX = false),
        /// estendendo o recorte inferior 38px por trás do fade superior de EstradaFisica_* e
        /// prolongando o céu superior para eliminar qualquer recorte retangular nas bordas.
        /// </summary>
        public static Sprite LoadForestBackgroundSprite(float cameraWorldHeight)
        {
            if (cachedSeamlessBgSprite != null) return cachedSeamlessBgSprite;
            Texture2D src = GetReadableBgTexture();
            if (src == null)
            {
                cachedSeamlessBgSprite = LoadResourceSprite("Floresta/bg_floresta", cameraWorldHeight, 0.5f);
                return cachedSeamlessBgSprite;
            }

            int w = src.width;
            int h = src.height;
            int groundStripHeight = Mathf.Clamp(Mathf.RoundToInt(h * 0.216f), 150, h - 1);
            int minSafeBgY = Mathf.Clamp(Mathf.RoundToInt(h * 0.165f), 0, groundStripHeight);
            int bgStartY = Mathf.Max(minSafeBgY, groundStripHeight - 38);
            int sceneryHeight = h - bgStartY;
            int skyPadRows = 96;
            int totalH = sceneryHeight + skyPadRows;

            Color[] rawPixels = src.GetPixels(0, bgStartY, w, sceneryHeight);
            Color[] periodicPixels = MakeHorizontallyPeriodic(rawPixels, w, sceneryHeight, out int outW, organicWave: true);

            Color[] paddedPixels = new Color[outW * totalH];
            System.Array.Copy(periodicPixels, 0, paddedPixels, 0, outW * sceneryHeight);

            // Estende suavemente o topo do céu sem alterar a altura do horizonte/montanhas
            int topSrcRow = (sceneryHeight - 1) * outW;
            for (int py = 0; py < skyPadRows; py++)
            {
                int dstRow = (sceneryHeight + py) * outW;
                for (int x = 0; x < outW; x++)
                    paddedPixels[dstRow + x] = periodicPixels[topSrcRow + x];
            }

            Texture2D seamlessTex = new Texture2D(outW, totalH, TextureFormat.RGBA32, false);
            seamlessTex.filterMode = FilterMode.Bilinear;
            seamlessTex.wrapMode = TextureWrapMode.Repeat;
            seamlessTex.SetPixels(paddedPixels);
            seamlessTex.Apply();

            float ppu = h / Mathf.Max(0.1f, cameraWorldHeight);
            float pivotY = (sceneryHeight * 0.5f) / totalH;
            cachedSeamlessBgSprite = Sprite.Create(
                seamlessTex,
                new Rect(0, 0, outW, totalH),
                new Vector2(0.5f, pivotY),
                ppu,
                0,
                SpriteMeshType.FullRect);
            return cachedSeamlessBgSprite;
        }

        /// <summary>
        /// Extrai a faixa da trilha da arte unificada e prolonga o rodape com pixels reais da propria imagem.
        /// O pivo preserva a base original, sem deslocar fisica, colisores, pontes ou colinas.
        /// </summary>
        public static Sprite LoadForestRoadStripSprite(float cameraWorldHeight)
        {
            if (cachedSeamlessRoadStripSprite != null) return cachedSeamlessRoadStripSprite;
            Texture2D src = GetReadableBgTexture();
            if (src == null) return null;

            int rawW = src.width;
            int stripH = Mathf.Clamp(Mathf.RoundToInt(src.height * 0.216f), 150, src.height);
            int featherRows = 26;
            float ppu = src.height / Mathf.Max(0.1f, cameraWorldHeight);
            // Margem inferior generosa (1.35u) para cobrir qualquer câmera/aspecto sem expor borda inferior
            int extraBottomRows = Mathf.Max(90, Mathf.RoundToInt(1.35f * ppu));

            Color[] rawStrip = src.GetPixels(0, 0, rawW, stripH);
            Color[] srcPixels1x = MakeHorizontallyPeriodic(rawStrip, rawW, stripH, out int w1x);

            // Transição alfa suave no topo da borda gramada superior (funde com CenarioFloresta_* que sobrepõe 38px)
            for (int y = stripH - featherRows; y < stripH; y++)
            {
                float alpha = 1f - (y - (stripH - featherRows)) / (float)featherRows;
                alpha = alpha * alpha * (3f - 2f * alpha);
                int rowOffset = y * w1x;
                for (int x = 0; x < w1x; x++)
                {
                    Color c = srcPixels1x[rowOffset + x];
                    c.a *= alpha;
                    srcPixels1x[rowOffset + x] = c;
                }
            }

            // Gera a faixa da estrada + grama frontal em resolução 2x (~145 PPU) para eliminar o aspecto borrado/pixelizado!
            const int S = 2;
            int w = w1x * S;
            int stripH2 = stripH * S;
            int extraBottomRows2 = extraBottomRows * S;
            int totalH = stripH2 + extraBottomRows2;

            Texture2D stripTex = new Texture2D(w, totalH, TextureFormat.RGBA32, false);
            stripTex.filterMode = FilterMode.Bilinear;
            stripTex.wrapMode = TextureWrapMode.Repeat;

            Color[] outPixels = new Color[w * totalH];
            // Copia a faixa superior de bg_floresta.png com interpolação bilinear suave para 2x (mantendo periodicidade horizontal)
            for (int y = 0; y < stripH2; y++)
            {
                float sy = (y + 0.5f) / S - 0.5f;
                int y0 = Mathf.Clamp(Mathf.FloorToInt(sy), 0, stripH - 1);
                int y1 = Mathf.Clamp(y0 + 1, 0, stripH - 1);
                float fy = Mathf.Clamp01(sy - y0);
                int dstRow = (extraBottomRows2 + y) * w;
                int srcRow0 = y0 * w1x;
                int srcRow1 = y1 * w1x;
                for (int x = 0; x < w; x++)
                {
                    float sx = (x + 0.5f) / S - 0.5f;
                    int x0 = ((Mathf.FloorToInt(sx) % w1x) + w1x) % w1x;
                    int x1 = (x0 + 1) % w1x;
                    float fx = sx - Mathf.Floor(sx);
                    Color c0 = Color.Lerp(srcPixels1x[srcRow0 + x0], srcPixels1x[srcRow0 + x1], fx);
                    Color c1 = Color.Lerp(srcPixels1x[srcRow1 + x0], srcPixels1x[srcRow1 + x1], fx);
                    outPixels[dstRow + x] = Color.Lerp(c0, c1, fy);
                }
            }

            // Amostra a cor real do gramado na borda inferior de bg_floresta.png por coluna (filtrando pétalas de flores)
            // para eliminar 100% qualquer linha horizontal ou salto de tonalidade na emenda inferior.
            Color[] sampledColGrass = new Color[w];
            int sampleRows = Mathf.Min(6, stripH);
            for (int x = 0; x < w; x++)
            {
                float sx = (x + 0.5f) / S - 0.5f;
                int x0 = ((Mathf.FloorToInt(sx) % w1x) + w1x) % w1x;
                Color sum = new Color(0f, 0f, 0f, 0f);
                int count = 0;
                for (int sy = 0; sy < sampleRows; sy++)
                {
                    Color p = srcPixels1x[sy * w1x + x0];
                    if (p.g >= p.r * 0.96f && p.g >= p.b * 1.05f)
                    {
                        sum += p;
                        count++;
                    }
                }
                sampledColGrass[x] = count > 0
                    ? (sum / count)
                    : new Color(0.38f, 0.58f, 0.22f, 1f);
            }

            // Suavização horizontal nas cores amostradas + média global do prado para evitar listras verticais
            Color[] smoothColGrass = new Color[w];
            Color meadowSum = new Color(0f, 0f, 0f, 0f);
            const int blurRadius = 18;
            for (int x = 0; x < w; x++)
            {
                Color acc = new Color(0f, 0f, 0f, 0f);
                for (int dx = -blurRadius; dx <= blurRadius; dx++)
                {
                    int nx = ((x + dx) % w + w) % w;
                    acc += sampledColGrass[nx];
                }
                smoothColGrass[x] = acc / (blurRadius * 2 + 1);
                meadowSum += smoothColGrass[x];
            }
            Color meadowAvg = meadowSum / Mathf.Max(1, w);
            Color meadowBottom = new Color(
                meadowAvg.r * 0.90f,
                meadowAvg.g * 0.92f,
                meadowAvg.b * 0.89f,
                1f);

            Color grassLit   = new Color(0.50f, 0.71f, 0.28f, 1f);
            Color grassShade = new Color(0.26f, 0.44f, 0.17f, 1f);

            // Extensão inferior contínua preservando 100% da nitidez de bg_floresta.png (sobreposição de apenas 3-4px na borda)
            int overlapIntoBg = 4 * S;
            int maxBlendY = Mathf.Min(totalH - 1, extraBottomRows2 + overlapIntoBg);
            for (int y = 0; y <= maxBlendY; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w; // Estritamente periódico [0..1) => ZERO emenda entre tiles!
                    float waveA = Mathf.Sin(u * Mathf.PI * 6f + 0.4f) * 0.5f + 0.5f;
                    float waveB = Mathf.Cos(u * Mathf.PI * 14f - 0.7f) * 0.5f + 0.5f;
                    float seamJitter = ((waveA - 0.5f) * 2.2f + (waveB - 0.5f) * 1.2f) * S;
                    float effectiveSeamY = extraBottomRows2 + 1.5f * S + seamJitter;

                    if (y > effectiveSeamY + 2.5f * S) continue;

                    float distBelowSeam = Mathf.Max(0f, effectiveSeamY - y);
                    float depthT = Mathf.Clamp01(distBelowSeam / Mathf.Max(1f, extraBottomRows2 - 1));
                    float relaxT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distBelowSeam / (14f * S)));

                    Color colTop = Color.Lerp(smoothColGrass[x], meadowAvg, relaxT);
                    Color baseCol = Color.Lerp(colTop, meadowBottom, depthT * 0.75f);

                    // Manchas suaves e orgânicas de sol/sombra no gramado
                    float sunPatch = Mathf.Sin(u * Mathf.PI * 10f + depthT * 3.1f) * 0.5f + 0.5f;
                    float softMod = sunPatch * waveA;
                    baseCol = Color.Lerp(baseCol, grassLit, softMod * 0.12f * (1f - depthT * 0.40f));
                    baseCol = Color.Lerp(baseCol, grassShade, (1f - waveB) * 0.06f * (0.3f + depthT * 0.7f));
                    baseCol.a = 1f;

                    if (y < extraBottomRows2)
                    {
                        outPixels[row + x] = baseCol;
                    }
                    else
                    {
                        float span = Mathf.Max(1f, (effectiveSeamY + 2.5f * S) - extraBottomRows2);
                        float overT = Mathf.Clamp01(1f - (y - extraBottomRows2) / span);
                        overT = overT * overT * (3f - 2f * overT);
                        Color orig = outPixels[row + x];
                        Color merged = Color.Lerp(orig, baseCol, overT);
                        merged.a = orig.a;
                        outPixels[row + x] = merged;
                    }
                }
            }

            // Tufos nítidos e variados de lâminas de grama na transição e pelo gramado inferior (sem repetição espelhada)
            Color tuftInk   = new Color(0.18f, 0.34f, 0.13f, 0.92f);
            Color tuftMid   = new Color(0.35f, 0.57f, 0.22f, 1f);
            Color tuftLight = new Color(0.52f, 0.75f, 0.28f, 1f);
            Color speckWhite  = new Color(0.97f, 0.96f, 0.89f, 1f);
            Color speckYellow = new Color(0.98f, 0.85f, 0.30f, 1f);
            Color speckPink   = new Color(0.94f, 0.62f, 0.74f, 1f);

            int seamTufts = 96;
            for (int i = 0; i < seamTufts; i++)
            {
                int tx = Mathf.RoundToInt(TrailHash2(i * 37 + 11, 19) * w);
                int ty = extraBottomRows2 - 14 * S + Mathf.RoundToInt(TrailHash2(i * 53 + 7, 29) * 18f * S);
                int th = (7 + Mathf.RoundToInt(TrailHash2(i * 71, 41) * 7f)) * S;
                DrawPixelArtGrassTuft(outPixels, w, totalH, tx, ty, th, tuftInk, tuftMid, tuftLight);
            }

            int sparseTufts = 44;
            for (int i = 0; i < sparseTufts; i++)
            {
                int tx = Mathf.RoundToInt(TrailHash2(i * 43 + 5, 83) * w);
                int ty = 6 * S + Mathf.RoundToInt(TrailHash2(i * 61 + 3, 97) * Mathf.Max(8 * S, extraBottomRows2 - 14 * S));
                int th = (6 + Mathf.RoundToInt(TrailHash2(i * 89 + 1, 53) * 5f)) * S;
                DrawPixelArtGrassTuft(outPixels, w, totalH, tx, ty, th, tuftInk, tuftMid, tuftLight);

                if (i % 3 == 1 && ty > extraBottomRows2 * 0.18f)
                {
                    Color fc = (i % 9 == 1) ? speckWhite : ((i % 9 == 4) ? speckYellow : speckPink);
                    DrawPixelArtDot(outPixels, w, totalH, tx + 3, ty + th - 2, 3, fc);
                    if (i % 6 == 1)
                        DrawPixelArtDot(outPixels, w, totalH, tx - 4, ty + th - 4, 2, fc);
                }
            }

            // Detalhes sutis de superfície sobre a trilha de terra (pedriscos, folhas secas e marcas suaves — sem alterar o trajeto!)
            int trailMinY = extraBottomRows2 + Mathf.RoundToInt(stripH2 * 0.30f);
            int trailMaxY = extraBottomRows2 + Mathf.RoundToInt(stripH2 * 0.64f);
            Color pebbleLight = new Color(0.86f, 0.78f, 0.62f, 0.82f);
            Color pebbleShade = new Color(0.56f, 0.44f, 0.30f, 0.55f);
            Color dryLeafGold = new Color(0.76f, 0.54f, 0.22f, 0.78f);
            Color dryLeafMoss = new Color(0.46f, 0.54f, 0.22f, 0.72f);

            for (int i = 0; i < 64; i++)
            {
                int px = Mathf.RoundToInt(TrailHash2(i * 41, 17) * w);
                int py = trailMinY + Mathf.RoundToInt(TrailHash2(i * 59, 23) * Mathf.Max(4, trailMaxY - trailMinY));
                bool isLeaf = (i % 3 == 0);
                if (isLeaf)
                {
                    Color lc = (i % 6 == 0) ? dryLeafGold : dryLeafMoss;
                    BlendTrailPx(outPixels, w, totalH, px - 1, py, lc, 0.65f);
                    BlendTrailPx(outPixels, w, totalH, px, py, lc, 0.80f);
                    BlendTrailPx(outPixels, w, totalH, px + 1, py + 1, lc, 0.72f);
                    BlendTrailPx(outPixels, w, totalH, px + 2, py + 1, lc, 0.50f);
                }
                else
                {
                    BlendTrailPx(outPixels, w, totalH, px, py - 1, pebbleShade, 0.48f);
                    BlendTrailPx(outPixels, w, totalH, px + 1, py - 1, pebbleShade, 0.44f);
                    BlendTrailPx(outPixels, w, totalH, px, py, pebbleLight, 0.78f);
                    BlendTrailPx(outPixels, w, totalH, px + 1, py, pebbleLight, 0.70f);
                }
            }

            stripTex.SetPixels(outPixels);
            stripTex.Apply();

            cachedSeamlessRoadStripSprite = Sprite.Create(
                stripTex,
                new Rect(0, 0, w, totalH),
                new Vector2(0.5f, extraBottomRows2 / (float)totalH),
                ppu * S,
                0,
                SpriteMeshType.FullRect);
            return cachedSeamlessRoadStripSprite;
        }

        private static void DrawPixelArtGrassTuft(
            Color[] buf, int w, int h, int cx, int baseY, int heightPx,
            Color dark, Color mid, Color light)
        {
            for (int sx = -7; sx <= 7; sx++)
                BlendTrailPx(buf, w, h, cx + sx, baseY - 1, dark, 0.32f * (1f - Mathf.Abs(sx) / 8f));

            int[] bladeOffsets = { -4, 0, 4 };
            float[] bladeLeans = { -0.32f, 0.04f, 0.32f };
            for (int b = 0; b < 3; b++)
            {
                int bh = (b == 1) ? heightPx : Mathf.Max(8, heightPx - 4);
                for (int step = 0; step < bh; step++)
                {
                    float t = step / (float)Mathf.Max(1, bh - 1);
                    int px = cx + bladeOffsets[b] + Mathf.RoundToInt(bladeLeans[b] * step);
                    int py = baseY + step;
                    Color c = t < 0.38f ? dark : (t < 0.76f ? mid : light);
                    float a = 0.86f;
                    BlendTrailPx(buf, w, h, px, py, c, a);
                    if (t < 0.65f)
                        BlendTrailPx(buf, w, h, px + 1, py, c, a * 0.65f);
                }
            }
        }

        private static void DrawPixelArtDot(Color[] buf, int w, int h, int cx, int cy, int size, Color col)
        {
            for (int dy = 0; dy < size; dy++)
                for (int dx = 0; dx < size; dx++)
                    BlendTrailPx(buf, w, h, cx + dx, cy + dy, col, 0.90f);
        }
        private static float TrailHash2(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7FFFFFFF) / 2147483647f;
        }

        // Harmônico de cosseno (derivada zero em x=0 e x=w-1) => emenda espelhada flipX 100% invisível!
        private static float TrailMirrorWave(float x, float w, int freq)
        {
            return Mathf.Cos(Mathf.PI * freq * x / Mathf.Max(1f, w - 1f));
        }

        private static void BlendTrailPx(Color[] buf, int w, int h, int x, int y, Color col, float alpha)
        {
            if (y < 0 || y >= h || alpha <= 0.001f || w <= 0) return;
            // Envolve horizontalmente (módulo w) para que tufos e pedriscos cruzem a borda do tile sem recorte reto!
            int wx = ((x % w) + w) % w;
            int idx = y * w + wx;
            Color dst = buf[idx];
            float a = Mathf.Clamp01(alpha);
            buf[idx] = new Color(
                Mathf.Lerp(dst.r, col.r, a),
                Mathf.Lerp(dst.g, col.g, a),
                Mathf.Lerp(dst.b, col.b, a),
                dst.a);
        }

        private static void DrawTrailSteppingStone(
            Color[] buf, int w, int h, int cx, int cy, int rx, int ry,
            Color fill, Color highlight, Color shadow, Color outline)
        {
            Color soilShadow = new Color(0.36f, 0.24f, 0.14f, 1f);
            for (int dy = -ry - 4; dy <= ry + 3; dy++)
            {
                for (int dx = -rx - 4; dx <= rx + 4; dx++)
                {
                    float nx = dx / (float)(rx + 3);
                    float ny = (dy + 2) / (float)(ry + 2);
                    float d = nx * nx + ny * ny;
                    if (d < 1f)
                        BlendTrailPx(buf, w, h, cx + dx, cy + dy, soilShadow, (1f - d) * 0.34f);
                }
            }

            for (int dy = -ry - 2; dy <= ry + 2; dy++)
            {
                for (int dx = -rx - 2; dx <= rx + 2; dx++)
                {
                    float angle = Mathf.Atan2(dy, dx);
                    float wobble = 1f + 0.09f * Mathf.Sin(angle * 3f + cx * 0.13f) + 0.05f * Mathf.Cos(angle * 5f + cy * 0.21f);
                    float nx = dx / (float)(rx * wobble);
                    float ny = dy / (float)(ry * wobble);
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d > 1.12f) continue;

                    if (d > 0.90f)
                    {
                        float oa = (1f - TerrainHeightProfile.SmoothRange(0.94f, 1.12f, d)) * 0.54f;
                        BlendTrailPx(buf, w, h, cx + dx, cy + dy, outline, oa);
                    }
                    else
                    {
                        float topShade = TerrainHeightProfile.SmoothRange(-0.7f, 0.75f, ny);
                        Color baseC = Color.Lerp(shadow, fill, 0.35f + 0.65f * topShade);
                        if (ny > 0.15f && d < 0.72f)
                            baseC = Color.Lerp(baseC, highlight, TerrainHeightProfile.SmoothRange(0.15f, 0.75f, ny) * 0.52f);
                        float speckle = (TrailHash2(cx + dx, cy + dy) - 0.5f) * 0.075f;
                        baseC = new Color(
                            Mathf.Clamp01(baseC.r + speckle),
                            Mathf.Clamp01(baseC.g + speckle),
                            Mathf.Clamp01(baseC.b + speckle * 0.8f), 1f);
                        BlendTrailPx(buf, w, h, cx + dx, cy + dy, baseC, 0.92f);
                    }
                }
            }
        }

        private static void DrawTrailGrassTuft(Color[] buf, int w, int h, int cx, int cy, int size, Color darkG, Color lightG)
        {
            for (int b = -2; b <= 2; b++)
            {
                int bx = cx + b * 3;
                int bh = size - Mathf.Abs(b) * 2;
                for (int t = 0; t <= bh; t++)
                {
                    float frac = t / (float)Mathf.Max(1, bh);
                    int px = bx + Mathf.RoundToInt(b * frac * 1.4f);
                    int py = cy + t;
                    Color gc = Color.Lerp(darkG, lightG, frac);
                    BlendTrailPx(buf, w, h, px, py, gc, 0.88f);
                    BlendTrailPx(buf, w, h, px + 1, py, gc, 0.60f);
                }
            }
        }

        private static void DrawTrailPetalOrPebble(Color[] buf, int w, int h, int cx, int cy, int rx, int ry, Color col, Color hi, bool tilt)
        {
            for (int dy = -ry - 1; dy <= ry + 1; dy++)
            {
                for (int dx = -rx - 1; dx <= rx + 1; dx++)
                {
                    float rdx = tilt ? (dx * 0.86f - dy * 0.5f) : dx;
                    float rdy = tilt ? (dx * 0.5f + dy * 0.86f) : dy;
                    float d = (rdx * rdx) / Mathf.Max(1f, rx * rx) + (rdy * rdy) / Mathf.Max(1f, ry * ry);
                    if (d <= 1.15f)
                    {
                        float a = (1f - TerrainHeightProfile.SmoothRange(0.65f, 1.15f, d)) * 0.85f;
                        BlendTrailPx(buf, w, h, cx + dx, cy + dy, dy > 0 ? hi : col, a);
                    }
                }
            }
        }

        private static void PaintCozyForestTrailOntoStrip(Color[] px, int w, int stripH, int fullBgHeight)
        {
            float yScale = fullBgHeight / 768f;
            Color dirtCenterSun = new Color(0.87f, 0.72f, 0.49f, 1f);
            Color dirtWarmMid   = new Color(0.79f, 0.61f, 0.39f, 1f);
            Color dirtTrack     = new Color(0.67f, 0.49f, 0.30f, 1f);
            Color dirtEdgeShade = new Color(0.55f, 0.40f, 0.24f, 1f);
            Color sunPoolCol    = new Color(0.96f, 0.86f, 0.63f, 1f);
            Color canopyShadow  = new Color(0.52f, 0.40f, 0.25f, 1f);
            Color mossEdgeDark  = new Color(0.28f, 0.48f, 0.20f, 1f);
            Color mossEdgeLight = new Color(0.54f, 0.74f, 0.26f, 1f);

            int minY = Mathf.Clamp(Mathf.RoundToInt(40f * yScale), 0, stripH - 1);
            int maxY = Mathf.Clamp(Mathf.RoundToInt(132f * yScale), minY + 1, stripH - 1);

            // 1. Trilha de terra dourada/canela com bordas onduladas, rastros de bicicleta e luz filtrada das árvores
            for (int x = 0; x < w; x++)
            {
                float topEdge = (117.5f + 3.2f * TrailMirrorWave(x, w, 4) + 1.8f * TrailMirrorWave(x, w, 10) + 0.9f * TrailMirrorWave(x, w, 22)) * yScale;
                float botEdge = (50.5f  + 2.8f * TrailMirrorWave(x, w, 6) + 1.6f * TrailMirrorWave(x, w, 14) + 0.8f * TrailMirrorWave(x, w, 26)) * yScale;

                float meander = (2.4f * TrailMirrorWave(x, w, 4) + 1.1f * TrailMirrorWave(x, w, 10)) * yScale;
                float trackTopY = 98f * yScale + meander;
                float trackBotY = 69f * yScale + meander * 0.85f;
                float trackSigma = 6.5f * yScale;

                float dapple = Mathf.Clamp01(
                    0.5f + 0.32f * TrailMirrorWave(x, w, 6) * TrailMirrorWave(x, w, 4)
                         + 0.22f * TrailMirrorWave(x, w, 14)
                         + 0.14f * TrailMirrorWave(x, w, 24));

                for (int y = minY; y <= maxY; y++)
                {
                    float inBot = TerrainHeightProfile.SmoothRange(botEdge - 5.5f * yScale, botEdge + 3.5f * yScale, y);
                    float inTop = 1f - TerrainHeightProfile.SmoothRange(topEdge - 4.0f * yScale, topEdge + 5.5f * yScale, y);
                    float trailMask = inBot * inTop;

                    float nearBotBorder = (1f - TerrainHeightProfile.SmoothRange(botEdge - 3f * yScale, botEdge + 7f * yScale, y))
                                        * TerrainHeightProfile.SmoothRange(botEdge - 8f * yScale, botEdge - 1f * yScale, y);
                    float nearTopBorder = TerrainHeightProfile.SmoothRange(topEdge - 7f * yScale, topEdge + 2f * yScale, y)
                                        * (1f - TerrainHeightProfile.SmoothRange(topEdge + 1f * yScale, topEdge + 8f * yScale, y));
                    float borderBand = Mathf.Clamp01(nearBotBorder + nearTopBorder);

                    if (trailMask > 0.001f)
                    {
                        float vNorm = Mathf.Clamp01((y - botEdge) / Mathf.Max(1f, topEdge - botEdge));
                        float centerRidge = 1f - Mathf.Abs(vNorm - 0.52f) * 2f;
                        Color c = Color.Lerp(dirtWarmMid, dirtCenterSun, TerrainHeightProfile.SmoothRange(0.15f, 0.90f, centerRidge));

                        float edgeDarken = 1f - TerrainHeightProfile.SmoothRange(0f, 0.22f, Mathf.Min(vNorm, 1f - vNorm));
                        c = Color.Lerp(c, dirtEdgeShade, edgeDarken * 0.65f);

                        float dt1 = (y - trackTopY) / Mathf.Max(1f, trackSigma);
                        float dt2 = (y - trackBotY) / Mathf.Max(1f, trackSigma);
                        float trackWear = Mathf.Clamp01((Mathf.Exp(-dt1 * dt1) + Mathf.Exp(-dt2 * dt2)) * 0.56f);
                        c = Color.Lerp(c, dirtTrack, trackWear);

                        float sunFactor = TerrainHeightProfile.SmoothRange(0.56f, 0.88f, dapple) * (0.4f + 0.6f * centerRidge);
                        float shadeFactor = TerrainHeightProfile.SmoothRange(0.42f, 0.14f, dapple);
                        c = Color.Lerp(c, sunPoolCol, sunFactor * 0.42f);
                        c = Color.Lerp(c, canopyShadow, shadeFactor * 0.26f);

                        float grain = (TrailHash2(x / 2, y / 2) - 0.5f) * 0.08f + (TrailHash2(x, y) - 0.5f) * 0.04f;
                        c = new Color(
                            Mathf.Clamp01(c.r + grain),
                            Mathf.Clamp01(c.g + grain * 0.92f),
                            Mathf.Clamp01(c.b + grain * 0.78f), 1f);

                        BlendTrailPx(px, w, stripH, x, y, c, trailMask);
                    }

                    if (borderBand > 0.05f && TrailHash2(x / 3, y / 2) > 0.32f)
                    {
                        Color mc = Color.Lerp(mossEdgeDark, mossEdgeLight, TrailHash2(x / 5 + 17, y / 3));
                        BlendTrailPx(px, w, stripH, x, y, mc, borderBand * 0.58f);
                    }
                }
            }

            // 2. Pedras chatas artesanais de trilha de bosque em agrupamentos orgânicos (nunca cortadas nas bordas!)
            Color stoneOutline = new Color(0.32f, 0.22f, 0.14f, 1f);
            Color[] stoneFills =
            {
                new Color(0.84f, 0.77f, 0.66f, 1f),
                new Color(0.76f, 0.67f, 0.56f, 1f),
                new Color(0.83f, 0.69f, 0.56f, 1f),
                new Color(0.73f, 0.72f, 0.62f, 1f)
            };
            Color[] stoneHis =
            {
                new Color(0.96f, 0.91f, 0.81f, 1f),
                new Color(0.90f, 0.83f, 0.73f, 1f),
                new Color(0.94f, 0.82f, 0.70f, 1f),
                new Color(0.88f, 0.87f, 0.78f, 1f)
            };
            Color[] stoneShades =
            {
                new Color(0.62f, 0.53f, 0.42f, 1f),
                new Color(0.55f, 0.47f, 0.37f, 1f),
                new Color(0.60f, 0.46f, 0.35f, 1f),
                new Color(0.50f, 0.51f, 0.41f, 1f)
            };

            float[] clusterFracs = { 0.06f, 0.15f, 0.25f, 0.36f, 0.46f, 0.57f, 0.68f, 0.79f, 0.89f, 0.95f };
            for (int c = 0; c < clusterFracs.Length; c++)
            {
                int baseX = Mathf.Clamp(Mathf.RoundToInt(clusterFracs[c] * w), 40, w - 40);
                int mainY = Mathf.RoundToInt((66f + TrailHash2(c * 13, 7) * 34f) * yScale);
                int rx = Mathf.RoundToInt((14f + TrailHash2(c * 19, 3) * 11f) * yScale);
                int ry = Mathf.RoundToInt((6f + TrailHash2(c * 23, 5) * 4f) * yScale);
                int pal = c % stoneFills.Length;
                DrawTrailSteppingStone(px, w, stripH, baseX, mainY, rx, ry, stoneFills[pal], stoneHis[pal], stoneShades[pal], stoneOutline);

                for (int k = 0; k < 2; k++)
                {
                    int ox = (k == 0 ? -1 : 1) * (rx + Mathf.RoundToInt((10f + TrailHash2(c * 31 + k, 11) * 14f) * yScale));
                    int oy = Mathf.RoundToInt((TrailHash2(c * 37 + k, 17) - 0.5f) * 24f * yScale);
                    int sx = baseX + ox;
                    int sy = Mathf.Clamp(mainY + oy, Mathf.RoundToInt(58f * yScale), Mathf.RoundToInt(108f * yScale));
                    if (sx > 34 && sx < w - 34)
                    {
                        int srx = Mathf.RoundToInt((7f + TrailHash2(c * 41 + k, 19) * 7f) * yScale);
                        int sry = Mathf.RoundToInt((4f + TrailHash2(c * 43 + k, 23) * 3f) * yScale);
                        int spal = (pal + k + 1) % stoneFills.Length;
                        DrawTrailSteppingStone(px, w, stripH, sx, sy, srx, sry, stoneFills[spal], stoneHis[spal], stoneShades[spal], stoneOutline);
                    }
                }
            }

            // 3. Seixos miúdos, pétalas delicadas, folhas caídas e tufinhos de grama nas bordas da trilha
            Color pebbleMid = new Color(0.64f, 0.52f, 0.38f, 1f);
            Color pebbleHi  = new Color(0.84f, 0.74f, 0.58f, 1f);
            for (int i = 0; i < 65; i++)
            {
                int pxX = 24 + Mathf.RoundToInt(TrailHash2(i * 17, 91) * (w - 48));
                int pxY = Mathf.RoundToInt((55f + TrailHash2(i * 29, 97) * 58f) * yScale);
                DrawTrailPetalOrPebble(px, w, stripH, pxX, pxY, 2 + (i % 3), 1 + (i % 2), pebbleMid, pebbleHi, false);
            }

            Color[] petalCols =
            {
                new Color(0.98f, 0.58f, 0.70f, 1f),
                new Color(0.99f, 0.86f, 0.34f, 1f),
                new Color(0.98f, 0.96f, 0.88f, 1f),
                new Color(0.46f, 0.72f, 0.24f, 1f),
                new Color(0.90f, 0.62f, 0.24f, 1f)
            };
            for (int i = 0; i < 38; i++)
            {
                int lx = 26 + Mathf.RoundToInt(TrailHash2(i * 53, 101) * (w - 52));
                int ly = Mathf.RoundToInt((55f + TrailHash2(i * 59, 107) * 58f) * yScale);
                Color pc = petalCols[i % petalCols.Length];
                Color hi = Color.Lerp(pc, Color.white, 0.35f);
                DrawTrailPetalOrPebble(px, w, stripH, lx, ly, 3, 2, pc, hi, true);
            }

            for (int i = 0; i < 48; i++)
            {
                int tx = 20 + Mathf.RoundToInt(TrailHash2(i * 61, 131) * (w - 40));
                float topEdge = (117.5f + 3.2f * TrailMirrorWave(tx, w, 4) + 1.8f * TrailMirrorWave(tx, w, 10)) * yScale;
                float botEdge = (50.5f  + 2.8f * TrailMirrorWave(tx, w, 6) + 1.6f * TrailMirrorWave(tx, w, 14)) * yScale;
                DrawTrailGrassTuft(px, w, stripH, tx, Mathf.RoundToInt(topEdge - 4f * yScale), Mathf.RoundToInt((7 + (i % 4)) * yScale), mossEdgeDark, mossEdgeLight);
                DrawTrailGrassTuft(px, w, stripH, tx, Mathf.RoundToInt(botEdge - 5f * yScale), Mathf.RoundToInt((7 + ((i + 2) % 4)) * yScale), mossEdgeDark, mossEdgeLight);
                if (i % 4 == 0)
                {
                    Color fc = (i % 8 == 0) ? new Color(1f, 0.92f, 0.34f, 1f) : new Color(1f, 0.62f, 0.74f, 1f);
                    DrawTrailPetalOrPebble(px, w, stripH, tx + 2, Mathf.RoundToInt(topEdge + 2f * yScale), 3, 3, fc, Color.white, false);
                }
            }
        }

        public static Sprite LoadGirlBikeSprite()
        {
            // Pivô Y = 68/1024 corresponde ao pixel exato da base inferior dos dois pneus em girl_bike.png (1024x1024).
            return LoadResourceSprite("Floresta/girl_bike", 3.3f, 68f / 1024f);
        }

        /// <summary>
        /// Cópia em memória de girl_bike.png removendo apenas a cabecinha estática do cachorrinho acima da borda
        /// da cestinha de vime (x=682..832, y=510..645) para que o cachorrinho expressivo animado (basketPuppySR)
        /// se encaixe perfeitamente na cestinha sem nenhuma duplicação! O arquivo original em disco permanece intacto.
        /// </summary>
        public static Sprite LoadGirlBikeWithoutBasketPuppySprite()
        {
            if (cachedGirlBikeNoPuppySprite != null) return cachedGirlBikeNoPuppySprite;
            Texture2D src = GetReadableGirlBikeTexture();
            if (src == null) return LoadGirlBikeSprite();

            int w = src.width, h = src.height;
            Texture2D copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.filterMode = FilterMode.Bilinear;
            copy.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = src.GetPixels();

            for (int y = 510; y <= 645 && y < h; y++)
            {
                int row = y * w;
                int minX = (y >= 542) ? 674 : 684;
                for (int x = minX; x <= 834 && x < w; x++)
                {
                    pixels[row + x] = Color.clear;
                }
            }

            copy.SetPixels(pixels);
            copy.Apply();
            float ppu = h / 3.3f;
            cachedGirlBikeNoPuppySprite = Sprite.Create(copy, new Rect(0, 0, w, h), new Vector2(0.5f, 68f / 1024f), ppu);
            return cachedGirlBikeNoPuppySprite;
        }

        /// <summary>
        /// Extrai a PRÓPRIA protagonista de girl_bike.png (1024x1024) para quando ela desce da bicicleta,
        /// removendo a pose sentada de pedalar e desenhando as pernas, braços e pés em postura natural
        /// em pé e caminhando (3 quadros animados: Parada, Passo Direito, Passo Esquerdo).
        /// </summary>
        public static Sprite ExtractRealWalkingGirlSprite()
        {
            if (cachedRealWalkingGirlSprite != null) return cachedRealWalkingGirlSprite;
            Sprite[] frames = GetWalkingGirlSprites();
            cachedRealWalkingGirlSprite = (frames != null && frames.Length > 0) ? frames[0] : null;
            return cachedRealWalkingGirlSprite;
        }

        public static Sprite[] GetWalkingGirlSprites()
        {
            if (cachedWalkingGirlFrames != null && cachedWalkingGirlFrames.Length == 3 && cachedWalkingGirlFrames[0] != null)
                return cachedWalkingGirlFrames;

            Texture2D src = GetReadableGirlBikeTexture();
            if (src == null) return null;

            cachedWalkingGirlFrames = new Sprite[3];
            for (int f = 0; f < 3; f++)
            {
                cachedWalkingGirlFrames[f] = BuildWalkingGirlFrameFromSource(src, f);
            }
            cachedRealWalkingGirlSprite = cachedWalkingGirlFrames[0];
            return cachedWalkingGirlFrames;
        }

        private static Sprite BuildWalkingGirlFrameFromSource(Texture2D src, int frameIndex)
        {
            int cropX0 = 200, cropX1 = 640;
            int cropY0 = 140, cropY1 = 915;
            int outW = cropX1 - cropX0 + 1;
            int outH = cropY1 - cropY0 + 1;
            Texture2D outTex = NewTex(outW, outH);

            // 1. Copia a cabeça, capacete azul, cabelo ao vento e torso de blusa listrada da menina (sy = 496..915)
            // removendo completamente o braço esticado de pedalar (sx > 488 e sy < 602) e a calça dobrada sentada,
            // preservando 100% da identidade original sem deixar nenhum resto de guidão ou cotovelo esticado!
            for (int sy = 496; sy <= cropY1; sy++)
            {
                for (int sx = cropX0; sx <= cropX1; sx++)
                {
                    if (sx > 488 && sy < 602) continue;
                    if (sx > 504 && sy < 626) continue;

                    Color c = src.GetPixel(sx, sy);
                    if (c.a < 0.08f) continue;

                    // Remove restos azuis da calça dobrada na base do recorte (abaixo da barra da camisa)
                    if (sy < 516 && c.b > c.r + 0.06f) continue;

                    outTex.SetPixel(sx - cropX0, sy - cropY0, c);
                }
            }

            Color ink = new Color(0.16f, 0.08f, 0.06f, 1f);
            Color skin = new Color(0.98f, 0.78f, 0.64f, 1f);
            Color skinShadow = new Color(0.90f, 0.67f, 0.53f, 1f);
            Color shirtCoral = new Color(0.93f, 0.49f, 0.37f, 1f);
            Color shirtCream = new Color(0.99f, 0.93f, 0.84f, 1f);
            Color jeansDark = new Color(0.22f, 0.40f, 0.60f, 1f);
            Color jeansMid = new Color(0.30f, 0.52f, 0.74f, 1f);
            Color jeansLight = new Color(0.42f, 0.64f, 0.85f, 1f);
            Color shoePink = new Color(0.92f, 0.56f, 0.67f, 1f);
            Color shoeSole = new Color(0.97f, 0.96f, 0.94f, 1f);

            // Deslocamento das duas pernas e do braço conforme o quadro:
            // frame 0 = Parada em pé ao lado da bicicleta
            // frame 1 = Caminhando (passo direito à frente)
            // frame 2 = Caminhando (passo esquerdo à frente)
            int backFootOffset = (frameIndex == 1) ? -36 : (frameIndex == 2 ? 32 : -14);
            int frontFootOffset = (frameIndex == 1) ? 36 : (frameIndex == 2 ? -30 : 14);
            int armSwingX = (frameIndex == 1) ? -22 : (frameIndex == 2 ? 26 : 4);

            // Proporção Cozy Storybook fiel a girl_bike.png (pernas proporcionais, não alongadas!)
            int hipCenterX = 428 - cropX0; // 228
            int hipY = 494 - cropY0;       // 354
            int ankleY = 268 - cropY0;     // 128

            // 2. Perna de trás (dois passes: contorno liso primeiro, preenchimento jeans depois — ZERO listras!)
            DrawStandingLeg(outTex, hipCenterX - 10, hipY, hipCenterX + backFootOffset, ankleY,
                ink, jeansDark, jeansMid, shoePink, shoeSole);

            // 3. Cintura / quadril da calça jeans unindo suavemente à blusa listrada
            DrawEllipse(outTex, hipCenterX, hipY + 4, 42, 24, ink);
            DrawEllipse(outTex, hipCenterX, hipY + 4, 38, 20, jeansMid);
            DrawEllipse(outTex, hipCenterX + 4, hipY + 6, 22, 12, jeansLight);

            // Barra inferior da blusa listrada sobre o cós da calça (cobre suavemente o corte inferior)
            DrawEllipse(outTex, hipCenterX + 2, hipY + 20, 44, 14, ink);
            DrawEllipse(outTex, hipCenterX + 2, hipY + 20, 40, 11, shirtCoral);
            DrawEllipse(outTex, hipCenterX + 2, hipY + 23, 36, 5, shirtCream);

            // 4. Perna da frente (dois passes lisos + tênis rosa e branco)
            DrawStandingLeg(outTex, hipCenterX + 9, hipY, hipCenterX + frontFootOffset, ankleY,
                ink, jeansMid, jeansLight, shoePink, shoeSole);

            // 5. Braço natural relaxado ao lado do corpo em DOIS PASSES (contorno liso + pele lisa, ZERO anéis!)
            int shoulderX = 462 - cropX0;
            int shoulderY = 588 - cropY0;
            int handX = shoulderX + 6 + armSwingX;
            int handY = 470 - cropY0;

            // Passe 1: contorno ink contínuo do braço e mão
            int steps = 28;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int ax = Mathf.RoundToInt(Mathf.Lerp(shoulderX + 2, handX, t));
                int ay = Mathf.RoundToInt(Mathf.Lerp(shoulderY - 16, handY, t));
                DrawCircle(outTex, ax, ay, 13, ink);
            }
            DrawCircle(outTex, handX + 1, handY - 2, 13, ink);

            // Passe 2: preenchimento suave de pele e sombra do braço e mão
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int ax = Mathf.RoundToInt(Mathf.Lerp(shoulderX + 2, handX, t));
                int ay = Mathf.RoundToInt(Mathf.Lerp(shoulderY - 16, handY, t));
                DrawCircle(outTex, ax, ay, 9, skin);
                DrawCircle(outTex, ax - 3, ay, 4, skinShadow);
            }
            DrawCircle(outTex, handX + 1, handY - 2, 9, skin);

            // Manga listrada no ombro por cima da junção do braço (cobre suavemente o corte do ombro)
            DrawEllipse(outTex, shoulderX, shoulderY - 6, 22, 24, ink);
            DrawEllipse(outTex, shoulderX, shoulderY - 6, 18, 20, shirtCoral);
            DrawEllipse(outTex, shoulderX, shoulderY - 2, 17, 7, shirtCream);
            DrawEllipse(outTex, shoulderX, shoulderY - 14, 15, 5, shirtCream);

            outTex.Apply();
            float ppu = 1024f / 3.3f;
            return Sprite.Create(
                outTex,
                new Rect(0, 0, outW, outH),
                new Vector2(hipCenterX / (float)outW, (ankleY - 16f) / outH),
                ppu);
        }

        private static void DrawStandingLeg(
            Texture2D tex, int hipX, int hipY, int footX, int ankleY,
            Color ink, Color jeansMain, Color jeansHigh, Color shoePink, Color shoeSole)
        {
            int kneeX = (hipX + footX) / 2 + 5;
            int kneeY = (hipY + ankleY) / 2 + 4;
            int steps = 28;

            // Passe 1: contorno ink contínuo da coxa + canela (zero anéis internos!)
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int lx = Mathf.RoundToInt(Mathf.Lerp(hipX, kneeX, t));
                int ly = Mathf.RoundToInt(Mathf.Lerp(hipY, kneeY, t));
                int rad = Mathf.RoundToInt(Mathf.Lerp(26f, 21f, t));
                DrawCircle(tex, lx, ly, rad + 4, ink);
            }
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int lx = Mathf.RoundToInt(Mathf.Lerp(kneeX, footX, t));
                int ly = Mathf.RoundToInt(Mathf.Lerp(kneeY, ankleY, t));
                int rad = Mathf.RoundToInt(Mathf.Lerp(21f, 16f, t));
                DrawCircle(tex, lx, ly, rad + 4, ink);
            }

            // Passe 2: preenchimento jeans contínuo e liso
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int lx = Mathf.RoundToInt(Mathf.Lerp(hipX, kneeX, t));
                int ly = Mathf.RoundToInt(Mathf.Lerp(hipY, kneeY, t));
                int rad = Mathf.RoundToInt(Mathf.Lerp(26f, 21f, t));
                DrawCircle(tex, lx, ly, rad, jeansMain);
            }
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int lx = Mathf.RoundToInt(Mathf.Lerp(kneeX, footX, t));
                int ly = Mathf.RoundToInt(Mathf.Lerp(kneeY, ankleY, t));
                int rad = Mathf.RoundToInt(Mathf.Lerp(21f, 16f, t));
                DrawCircle(tex, lx, ly, rad, jeansMain);
            }

            // Passe 3: brilho suave na frente da calça jeans
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int lx = Mathf.RoundToInt(Mathf.Lerp(hipX, kneeX, t));
                int ly = Mathf.RoundToInt(Mathf.Lerp(hipY, kneeY, t));
                int rad = Mathf.RoundToInt(Mathf.Lerp(14f, 10f, t));
                DrawCircle(tex, lx + 5, ly, rad, jeansHigh);
            }
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int lx = Mathf.RoundToInt(Mathf.Lerp(kneeX, footX, t));
                int ly = Mathf.RoundToInt(Mathf.Lerp(kneeY, ankleY, t));
                int rad = Mathf.RoundToInt(Mathf.Lerp(10f, 7f, t));
                DrawCircle(tex, lx + 4, ly, rad, jeansHigh);
            }

            // Barra dobrada da calça jeans
            DrawEllipse(tex, footX, ankleY + 12, 20, 8, ink);
            DrawEllipse(tex, footX, ankleY + 12, 16, 5, jeansHigh);

            // Meia branca e tênis rosa/branco apoiado horizontalmente no chão
            DrawEllipse(tex, footX + 10, ankleY - 3, 29, 16, ink);
            DrawEllipse(tex, footX + 10, ankleY - 2, 25, 13, shoePink);
            DrawEllipse(tex, footX + 10, ankleY - 12, 27, 6, ink);
            DrawEllipse(tex, footX + 10, ankleY - 11, 24, 4, shoeSole);
            DrawCircle(tex, footX + 14, ankleY + 3, 4, Color.white);
        }

        /// <summary>
        /// Extrai o PRÓPRIO cachorrinho dourado de girl_bike.png (1024x1024) e gera os 8 estados animados
        /// em estilo Cozy Storybook 2D com olhos vivos e expressivos, boca aberta em um sorriso alegre,
        /// linguinha rosada para fora, orelhas com movimento suave e rabinho abanando!
        /// </summary>
        public static Sprite ExtractRealRunningPuppySprite()
        {
            if (cachedRealRunningPuppySprite != null) return cachedRealRunningPuppySprite;
            Sprite[] happyFrames = GetPuppyStateFrames(PuppyAnimState.Feliz);
            cachedRealRunningPuppySprite = (happyFrames != null && happyFrames.Length > 0) ? happyFrames[0] : null;
            return cachedRealRunningPuppySprite;
        }

        public static Sprite[] GetPuppyStateFrames(PuppyAnimState state)
        {
            int key = (int)state;
            if (cachedPuppyStateFrames.TryGetValue(key, out Sprite[] frames) && frames != null && frames.Length > 0 && frames[0] != null)
                return frames;

            Texture2D src = GetReadableGirlBikeTexture();
            if (src == null) return null;

            bool inBasket = (state == PuppyAnimState.NaCestinha);
            frames = new Sprite[2]
            {
                BuildExpressivePuppyFrame(src, state, 0, inBasket),
                BuildExpressivePuppyFrame(src, state, 1, inBasket)
            };
            cachedPuppyStateFrames[key] = frames;
            return frames;
        }

        /// <summary>
        /// Gera quadros animados do cachorrinho NA CESTINHA para qualquer expressão (Feliz, Curioso,
        /// Farejando, RecebendoCarinho, Descansando), alinhados ao pixel exato da cestinha de girl_bike.png!
        /// </summary>
        public static Sprite[] GetBasketPuppyStateFrames(PuppyAnimState state)
        {
            int key = (int)state;
            if (cachedBasketPuppyStateFrames.TryGetValue(key, out Sprite[] frames) && frames != null && frames.Length > 0 && frames[0] != null)
                return frames;

            Texture2D src = GetReadableGirlBikeTexture();
            if (src == null) return null;

            frames = new Sprite[2]
            {
                BuildExpressivePuppyFrame(src, state, 0, true),
                BuildExpressivePuppyFrame(src, state, 1, true)
            };
            cachedBasketPuppyStateFrames[key] = frames;
            return frames;
        }

        private static Sprite BuildExpressivePuppyFrame(Texture2D src, PuppyAnimState state, int phase, bool isInBasket)
        {
            int outW = 240, outH = 225;
            Texture2D outTex = NewTex(outW, outH);

            // Paleta original exata do cachorrinho dourado de girl_bike.png
            Color ink = new Color(0.14f, 0.07f, 0.05f, 1f);
            Color furDark = new Color(0.776f, 0.545f, 0.325f, 1f);
            Color furMid = new Color(0.906f, 0.706f, 0.482f, 1f);
            Color furHigh = new Color(0.955f, 0.805f, 0.565f, 1f);
            Color collarRed = new Color(0.92f, 0.32f, 0.34f, 1f);
            Color medalGold = new Color(1f, 0.86f, 0.24f, 1f);
            Color mouthDark = new Color(0.38f, 0.12f, 0.14f, 1f);
            Color tonguePink = new Color(1.00f, 0.46f, 0.58f, 1f);
            Color tongueLight = new Color(1.00f, 0.72f, 0.80f, 1f);
            Color blushPink = new Color(0.98f, 0.55f, 0.58f, 0.82f);

            bool isResting = (state == PuppyAnimState.Descansando);
            bool isSniffing = (state == PuppyAnimState.Farejando);
            bool isRunning = (state == PuppyAnimState.Correndo);
            bool isPetted = (state == PuppyAnimState.RecebendoCarinho);
            bool isCurious = (state == PuppyAnimState.Curioso);
            bool isHappy = (state == PuppyAnimState.Feliz || state == PuppyAnimState.NaCestinha);

            // Quando fora da cestinha (a pé), desenhamos corpinho, rabinho conectado abanando, patinhas animadas, pescoço e coleirinha
            if (!isInBasket)
            {
                int bodyY = isResting ? 38 : (isSniffing ? 50 : (phase == 1 && isRunning ? 60 : 54));

                // 1. Rabinho dourado conectado diretamente ao quadril, abanando com movimento alegre entre phase 0 e phase 1
                int tailTipY = isResting ? (bodyY + 8) : (isPetted || isHappy || isRunning ? (phase == 0 ? bodyY + 28 : bodyY + 14) : (phase == 0 ? bodyY + 22 : bodyY + 14));
                int tailTipX = isResting ? 64 : (phase == 0 ? 64 : 70);
                DrawEllipse(outTex, tailTipX + 8, tailTipY - 4, 24, 11, ink);
                DrawEllipse(outTex, tailTipX + 8, tailTipY - 4, 20, 7, furMid);
                DrawEllipse(outTex, tailTipX + 6, tailTipY - 2, 14, 4, furHigh);

                // 2. Patinhas animadas conforme o estado (Correndo, Parado/Feliz, Farejando, Descansando)
                int[] pawX = isRunning
                    ? (phase == 0 ? new[] { 66, 94, 134, 160 } : new[] { 86, 108, 120, 142 })
                    : (isResting ? new[] { 72, 96, 136, 158 } : new[] { 76, 100, 128, 150 });
                int pawBaseY = isResting ? 19 : 28;

                for (int i = 0; i < pawX.Length; i++)
                {
                    int px = pawX[i];
                    int py = pawBaseY + ((isRunning && ((i + phase) % 2 == 0)) ? 7 : 0);
                    DrawEllipse(outTex, px, py, 14, isResting ? 9 : 17, ink);
                    DrawEllipse(outTex, px, py + 1, 10, isResting ? 6 : 13, (i % 2 == 0) ? furDark : furMid);
                    DrawEllipse(outTex, px + 3, py - (isResting ? 4 : 10), 13, 8, ink);
                    DrawEllipse(outTex, px + 3, py - (isResting ? 3 : 9), 9, 5, furHigh);
                }

                // 3. Tronco, pescocinho conectado e barriguinha macia do cachorrinho
                DrawEllipse(outTex, 114, bodyY, 48, isResting ? 22 : 29, ink);
                DrawEllipse(outTex, 114, bodyY, 43, isResting ? 18 : 24, furMid);
                DrawEllipse(outTex, 118, bodyY - 4, 30, 15, furHigh);
                // Pescoço dourado ligando suavemente o tronco à cabeça (zero espaço vazio!)
                DrawEllipse(outTex, 130, bodyY + 22, 24, 16, ink);
                DrawEllipse(outTex, 130, bodyY + 22, 20, 13, furMid);
                DrawEllipse(outTex, 132, bodyY + 20, 14, 9, furHigh);

                // 4. Coleirinha vermelha charmosa com medalhinha dourada sobre o pescoço
                int collarY = isSniffing ? bodyY + 8 : bodyY + 17;
                DrawEllipse(outTex, 130, collarY, 27, 9, ink);
                DrawEllipse(outTex, 130, collarY, 23, 6, collarRed);
                DrawCircle(outTex, 144, collarY - 6, 7, ink);
                DrawCircle(outTex, 144, collarY - 6, 5, medalGold);
            }

            // 5. Copia a cabeça original do cachorrinho de girl_bike.png (x=675..830, y=504..638)
            // Quando fora da cestinha (!isInBasket), recorta apenas a cabeça/pescoço (sy >= 532)
            // removendo as patinhas apoiadas na cesta e a borda de vime para um corpo 100% limpo!
            int srcX0 = 675, srcX1 = 830;
            int srcY0 = 504, srcY1 = 638;
            int copyMinY = isInBasket ? 504 : 532;
            int destOffsetX = isInBasket ? 40 : (isSniffing ? 50 : (isCurious && phase == 1 ? 42 : 40));
            int destOffsetY = isInBasket
                ? (isResting ? 24 : (phase == 1 ? 30 : 28))
                : (isResting ? 26 : (isSniffing ? 32 : (phase == 1 ? 52 : 48)));
            int earLift = (isCurious || isRunning || isPetted) ? (phase == 0 ? 5 : 1) : (isResting ? -2 : (phase == 0 ? 3 : 0));

            for (int sy = copyMinY; sy <= srcY1; sy++)
            {
                for (int sx = srcX0; sx <= srcX1; sx++)
                {
                    // Remove pontinha do guidão/rabo da cesta no canto inferior esquerdo
                    if (sx < 698 && sy < 544) continue;
                    // Quando a pé, remove a patinha direita apoiada na borda da cesta (sx > 792 && sy < 546)
                    if (!isInBasket && sx > 790 && sy < 548) continue;

                    Color c = src.GetPixel(sx, sy);
                    if (c.a < 0.12f) continue;

                    bool isLeftEar = (sx <= 722 && sy >= 542 && sy <= 616);
                    int dx = (sx - srcX0) + destOffsetX;
                    int dy = (sy - srcY0) + destOffsetY + (isLeftEar ? earLift : 0);
                    if (dx >= 0 && dx < outW && dy >= 0 && dy < outH)
                    {
                        outTex.SetPixel(dx, dy, c);
                    }
                }
            }

            // Coordenadas faciais EXATAS medidas em girl_bike.png (1024x1024):
            // Olho esquerdo: (752, 580) | Olho direito: (793, 586)
            // Focinho: (783, 569)       | Boca + linguinha: (781, 547)
            int leftEyeX = destOffsetX + (752 - srcX0);   // +77
            int leftEyeY = destOffsetY + (580 - srcY0);   // +76
            int rightEyeX = destOffsetX + (793 - srcX0);  // +118
            int rightEyeY = destOffsetY + (586 - srcY0);  // +82
            int mouthX = destOffsetX + (781 - srcX0);     // +106
            int mouthY = destOffsetY + (547 - srcY0);     // +43

            // 6. Olhos expressivos no local exato dos olhinhos originais (ZERO olhos duplicados!)
            if (isPetted || isResting)
            {
                // Cobre exatamente os olhos originais com o pelo dourado claro antes de desenhar o arco feliz/sereno
                DrawEllipse(outTex, leftEyeX, leftEyeY, 9, 10, furHigh);
                DrawEllipse(outTex, rightEyeX, rightEyeY, 9, 10, furHigh);

                // Olhinhos semicerrados em arco contente (^ ^) ou tranquilos descansando
                for (int ex = -7; ex <= 7; ex++)
                {
                    int archY = isResting ? -Mathf.Abs(ex) / 2 : (4 - Mathf.Abs(ex) / 2);
                    DrawCircle(outTex, leftEyeX + ex, leftEyeY + archY, 2, ink);
                    DrawCircle(outTex, rightEyeX + ex, rightEyeY + archY, 2, ink);
                }
            }
            else
            {
                // Mantém os olhos originais nítidos e reforça o brilho vivo de alegria com duplo ponto de luz
                DrawCircle(outTex, leftEyeX - 2, leftEyeY + 3, 2, Color.white);
                DrawCircle(outTex, rightEyeX - 2, rightEyeY + 3, 2, Color.white);
                if (phase == 0 && (isHappy || isRunning || isCurious))
                {
                    outTex.SetPixel(leftEyeX + 2, leftEyeY - 2, Color.white);
                    outTex.SetPixel(rightEyeX + 2, rightEyeY - 2, Color.white);
                }
            }

            // Bochechinhas rosadas alegres sob os olhos (no ponto exato!)
            DrawEllipse(outTex, leftEyeX - 8, leftEyeY - 14, 6, 4, blushPink);
            DrawEllipse(outTex, rightEyeX + 5, rightEyeY - 14, 5, 3, blushPink);

            // 7. Sorriso alegre + linguinha rosada bem visível e animada no local EXATO da boca (781, 547)!
            if (!isResting)
            {
                // Abertura alegre da boca
                DrawEllipse(outTex, mouthX, mouthY + 2, 11, 7, ink);
                DrawEllipse(outTex, mouthX, mouthY + 2, 8, 5, mouthDark);

                // Linguinha rosada vibrante para fora (balançando suavemente entre phase 0 e phase 1!)
                int tongueOffsetX = (phase == 0) ? 1 : 3;
                int tongueOffsetY = (phase == 0) ? -4 : -7;
                DrawEllipse(outTex, mouthX + tongueOffsetX, mouthY + tongueOffsetY, 8, 9, ink);
                DrawEllipse(outTex, mouthX + tongueOffsetX, mouthY + tongueOffsetY, 6, 7, tonguePink);
                DrawEllipse(outTex, mouthX + tongueOffsetX - 1, mouthY + tongueOffsetY + 2, 3, 4, tongueLight);
            }
            else
            {
                // Sorriso calmo e tranquilo descansando (cobre a boca aberta original e desenha sorriso sereno)
                DrawEllipse(outTex, mouthX, mouthY, 13, 10, furHigh);
                for (int mx = -8; mx <= 8; mx++)
                {
                    int sy = -Mathf.Abs(mx) / 3;
                    DrawCircle(outTex, mouthX + mx, mouthY + 2 + sy, 2, ink);
                }
                DrawEllipse(outTex, mouthX + 3, mouthY - 2, 4, 4, ink);
                DrawEllipse(outTex, mouthX + 3, mouthY - 2, 2, 3, tonguePink);
            }

            outTex.Apply();
            // Na cestinha: PPU idêntico ao de girl_bike.png (1024 / 3.3 = 310.303) para encaixe perfeito!
            // A pé: 265 PPU (~17% maior) para o rosto, sorriso e linguinha rosada brilharem mesmo em telas pequenas!
            float ppu = isInBasket ? (1024f / 3.3f) : 265f;
            float pivotY = isInBasket ? (28f / outH) : (12f / outH);
            return Sprite.Create(
                outTex,
                new Rect(0, 0, outW, outH),
                new Vector2(0.52f, pivotY),
                ppu);
        }

        /// <summary>
        /// Extrai a PRÓPRIA bicicleta rosa com cesta de vime de girl_bike.png (1024x1024),
        /// removendo a menina e o cachorrinho para quando eles descem para explorar a pé!
        /// </summary>
        public static Sprite ExtractRealParkedBikeSprite()
        {
            if (cachedRealParkedBikeSprite != null) return cachedRealParkedBikeSprite;
            Texture2D src = GetReadableGirlBikeTexture();
            if (src == null) return null;

            int w = src.width, h = src.height;
            Texture2D outTex = NewTex(w, h);

            for (int y = 70; y <= 630; y++)
            {
                for (int x = 115; x <= 905; x++)
                {
                    // Remove o cachorrinho acima da borda da cesta (x=672..834, y=502..635)
                    if (x >= 672 && x <= 834 && y >= 502) continue;

                    // Remove o tronco, braços e cabeça da menina acima do selim/quadro
                    if (x >= 210 && x <= 582 && y >= 435) continue;
                    if (x >= 555 && x <= 620 && y >= 545) continue;

                    Color c = src.GetPixel(x, y);
                    if (c.a < 0.08f) continue;

                    // Remove a perna de calça jeans azul da menina (x=415..555, y=245..445)
                    if (x >= 415 && x <= 555 && y >= 245 && y <= 445)
                    {
                        bool isBlueJeans = c.b > c.r + 0.04f;
                        if (isBlueJeans) continue;
                    }
                    // Remove o tênis da menina junto ao pedal (x=428..524, y=155..255) mantendo o aro e quadro
                    if (x >= 435 && x <= 520 && y >= 158 && y <= 238)
                    {
                        bool isWheelOrCrank = x < 445 || y > 210;
                        if (!isWheelOrCrank) continue;
                    }

                    outTex.SetPixel(x, y, c);
                }
            }

            outTex.Apply();
            float ppu = h / 3.3f;
            cachedRealParkedBikeSprite = Sprite.Create(outTex, new Rect(0, 0, w, h), new Vector2(0.5f, 83f / 1024f), ppu);
            return cachedRealParkedBikeSprite;
        }

        public static Sprite LoadAnimalSprite(AnimalKind kind)
        {
            string fileName;
            float height;
            switch (kind)
            {
                case AnimalKind.Esquilo: fileName = "animal_esquilo"; height = 1.15f; break;
                case AnimalKind.Coelho:  fileName = "animal_coelho";  height = 1.15f; break;
                case AnimalKind.Gato:    fileName = "animal_gato";    height = 1.25f; break;
                case AnimalKind.Lobo:    fileName = "animal_lobo";    height = 2.1f;  break;
                case AnimalKind.Quati:   fileName = "animal_quati";   height = 1.45f; break;
                default:                 fileName = "animal_esquilo"; height = 1.15f; break;
            }
            return LoadResourceSprite($"Floresta/{fileName}", height, 0.05f);
        }

        // Ícones suaves de balão de comida e coração
        private static Texture2D NewTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);
            return tex;
        }

        private static void DrawCircle(Texture2D tex, int cx, int cy, int r, Color col)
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
                    if (dx * dx + dy * dy <= r2)
                        tex.SetPixel(x, y, col);
                }
            }
        }

        private static void DrawEllipse(Texture2D tex, int cx, int cy, int rx, int ry, Color col)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    float nx = (x - cx) / (float)Mathf.Max(1, rx);
                    float ny = (y - cy) / (float)Mathf.Max(1, ry);
                    if (nx * nx + ny * ny <= 1f)
                        tex.SetPixel(x, y, col);
                }
            }
        }

        private static void DrawTriangle(Texture2D tex, int x0, int y0, int x1, int y1, int x2, int y2, Color col)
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

        public static Sprite CreateFoodIconSprite()
        {
            Texture2D tex = NewTex(64, 64);
            DrawCircle(tex, 32, 32, 28, new Color(0.95f, 0.55f, 0.25f, 0.95f));
            DrawCircle(tex, 32, 32, 24, new Color(1f, 0.98f, 0.90f, 1f));
            DrawEllipse(tex, 32, 25, 14, 7, new Color(0.82f, 0.34f, 0.18f, 1f));
            DrawCircle(tex, 25, 35, 6, new Color(0.92f, 0.22f, 0.36f, 1f));
            DrawCircle(tex, 38, 35, 6, new Color(0.96f, 0.68f, 0.18f, 1f));
            DrawCircle(tex, 32, 40, 5, new Color(0.32f, 0.72f, 0.30f, 1f));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
        }

        public static Sprite CreateHeartIconSprite()
        {
            Texture2D tex = NewTex(64, 64);
            DrawCircle(tex, 32, 32, 28, new Color(1f, 0.95f, 0.97f, 0.92f));
            Color heart = new Color(0.98f, 0.24f, 0.46f, 1f);
            DrawCircle(tex, 24, 37, 10, heart);
            DrawCircle(tex, 40, 37, 10, heart);
            DrawTriangle(tex, 15, 33, 49, 33, 32, 14, heart);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}
