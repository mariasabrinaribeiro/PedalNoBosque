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

        private static Texture2D GetReadableTextureCopy(Texture2D source)
        {
            if (source == null) return null;
            RenderTexture rt = RenderTexture.GetTemporary(
                source.width, source.height, 0,
                RenderTextureFormat.Default, RenderTextureReadWrite.Default);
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

        public const float BackgroundCenterWorldY = 0.60f;
        public const float BackgroundWorldHeight  = 12.80f;
        public const float RoadBottomWorldY       = -5.80f;

        /// <summary>
        /// Panorama contínuo e periódico (sem costura nem espelhamento flipX!) de céu limpo,
        /// montanhas nevadas distantes, colinas suaves e horizonte de pinheiros inspirado na arte
        /// oficial de PEDAL NO BOSQUE, cobrindo Y = [-5.80 .. +7.00].
        /// </summary>
        public static Sprite LoadForestBackgroundSprite(float cameraWorldHeight)
        {
            if (cachedSeamlessBgSprite != null) return cachedSeamlessBgSprite;

            // Reutiliza a arte panorâmica já aprovada para o Vale das Flores. A faixa inferior
            // é coberta pela trilha contínua; o recorte mantém céu, montanhas e vale no estilo
            // original do jogo sem trocar os sprites da ciclista ou criar um fundo desconectado.
            Texture2D referenceBackground = Resources.Load<Texture2D>("Floresta/bg_floresta");
            if (referenceBackground != null)
            {
                Texture2D readable = GetReadableTextureCopy(referenceBackground);
                if (readable != null)
                {
                    const float targetTileWidth = 34f;
                    float backdropPixelsPerUnit = readable.width / targetTileWidth;
                    int cropHeight = Mathf.Clamp(
                        Mathf.RoundToInt(BackgroundWorldHeight * backdropPixelsPerUnit),
                        readable.height / 2,
                        readable.height);
                    int cropY = readable.height - cropHeight;
                    Color[] tilePixels = readable.GetPixels(0, cropY, readable.width, cropHeight);
                    SmoothHorizontalTileSeam(tilePixels, readable.width, cropHeight);

                    Texture2D tileTexture = new Texture2D(readable.width, cropHeight, TextureFormat.RGBA32, false);
                    tileTexture.name = "ValeDasFlores_BackdropTile";
                    tileTexture.filterMode = FilterMode.Bilinear;
                    tileTexture.wrapMode = TextureWrapMode.Clamp;
                    tileTexture.SetPixels(tilePixels);
                    tileTexture.Apply();
                    Object.Destroy(readable);

                    cachedSeamlessBgSprite = Sprite.Create(
                        tileTexture,
                        new Rect(0, 0, tileTexture.width, tileTexture.height),
                        new Vector2(0.5f, 0.5f),
                        backdropPixelsPerUnit);
                    return cachedSeamlessBgSprite;
                }
            }

            const int w = 2048;
            const int h = 768;
            const float ppu = h / BackgroundWorldHeight; // 60 PPU exatos
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;

            Color[] px = new Color[w * h];

            Color skyTop         = new Color(0.36f, 0.64f, 0.90f, 1f);
            Color skyMid         = new Color(0.56f, 0.80f, 0.96f, 1f);
            Color skyHorizon     = new Color(0.79f, 0.91f, 0.98f, 1f);

            Color peakShade      = new Color(0.50f, 0.64f, 0.82f, 1f);
            Color peakLit        = new Color(0.67f, 0.79f, 0.92f, 1f);
            Color snowLit        = new Color(0.95f, 0.98f, 1.00f, 1f);
            Color snowShadow     = new Color(0.76f, 0.85f, 0.95f, 1f);
            Color mountainHaze   = new Color(0.77f, 0.88f, 0.95f, 1f);

            Color ridgeFar       = new Color(0.50f, 0.66f, 0.64f, 1f);
            Color ridgeMid       = new Color(0.42f, 0.59f, 0.48f, 1f);
            Color pineSil        = new Color(0.30f, 0.45f, 0.37f, 1f);
            Color valleySunGrass = new Color(0.54f, 0.68f, 0.46f, 1f);
            Color valleyMidGrass = new Color(0.45f, 0.58f, 0.39f, 1f);
            Color valleyBase     = new Color(0.37f, 0.49f, 0.33f, 1f);

            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w; // [0..1) estritamente periódico

                // Cadeia de montanhas nevadas (Y mundo ~ +0.4 .. +2.9)
                float mShape = 0.50f
                    + 0.28f * Mathf.Cos(u * Mathf.PI * 4f + 0.4f)
                    + 0.16f * Mathf.Sin(u * Mathf.PI * 6f - 0.8f)
                    + 0.08f * Mathf.Cos(u * Mathf.PI * 10f + 1.2f)
                    + 0.04f * Mathf.Sin(u * Mathf.PI * 18f);
                float mountainY = 0.75f + Mathf.Clamp01(mShape) * 2.25f;
                // Inclinação para lado iluminado vs sombreado
                float mSlope = -Mathf.Sin(u * Mathf.PI * 4f + 0.4f) * 0.55f + Mathf.Cos(u * Mathf.PI * 6f - 0.8f) * 0.35f;

                // Colina distante azul-esverdeada (Y ~ -0.15 .. +1.25)
                float farHillY = 0.42f
                    + 0.52f * Mathf.Sin(u * Mathf.PI * 4f + 1.9f)
                    + 0.24f * Mathf.Cos(u * Mathf.PI * 8f - 0.5f);

                // Colina média verde suave (Y ~ -0.95 .. +0.25)
                float midHillY = -0.35f
                    + 0.44f * Mathf.Cos(u * Mathf.PI * 4f - 1.1f)
                    + 0.20f * Mathf.Sin(u * Mathf.PI * 10f + 0.7f);

                // Linha distante de pinheiros no pé da colina (Y ~ -1.50 .. -0.70)
                float pineTreeWave = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 44f)) * 0.22f
                    + Mathf.Abs(Mathf.Cos(u * Mathf.PI * 76f + 0.8f)) * 0.14f;
                float pineTopY = -1.25f + 0.22f * Mathf.Sin(u * Mathf.PI * 6f) + pineTreeWave;

                // Campina ondulante de sol por trás da margem da trilha (Y ~ -2.05 .. -1.35)
                float meadowHorizonY = -1.70f
                    + 0.26f * Mathf.Sin(u * Mathf.PI * 4f + 0.6f)
                    + 0.12f * Mathf.Cos(u * Mathf.PI * 12f);

                for (int y = 0; y < h; y++)
                {
                    float yWorld = -5.80f + (y / (float)(h - 1)) * BackgroundWorldHeight;

                    // Gradiente de céu
                    float skyT = Mathf.Clamp01((yWorld - 0.5f) / 6.3f);
                    Color skyCol = skyT < 0.45f
                        ? Color.Lerp(skyHorizon, skyMid, skyT / 0.45f)
                        : Color.Lerp(skyMid, skyTop, (skyT - 0.45f) / 0.55f);

                    Color col = skyCol;

                    // Montanha nevada distante (sem contorno preto!)
                    if (yWorld <= mountainY)
                    {
                        float lit = Mathf.Clamp01(0.5f + mSlope);
                        Color rockCol = Color.Lerp(peakShade, peakLit, lit);
                        float distFromPeak = mountainY - yWorld;
                        float snowLine = 0.55f + 0.20f * Mathf.Sin(u * Mathf.PI * 16f);
                        if (distFromPeak < snowLine)
                        {
                            float snowBlend = TerrainHeightProfile.SmoothRange(snowLine, snowLine * 0.55f, distFromPeak);
                            Color snowCol = Color.Lerp(snowShadow, snowLit, lit);
                            rockCol = Color.Lerp(rockCol, snowCol, snowBlend);
                        }
                        float baseMist = TerrainHeightProfile.SmoothRange(1.55f, 0.25f, yWorld);
                        rockCol = Color.Lerp(rockCol, mountainHaze, baseMist * 0.68f);

                        float edgeAA = Mathf.Clamp01((mountainY - yWorld) * 18f);
                        col = Color.Lerp(skyCol, rockCol, edgeAA);
                    }

                    // Colina distante com névoa suave
                    if (yWorld <= farHillY)
                    {
                        float mist = TerrainHeightProfile.SmoothRange(farHillY, farHillY - 0.9f, yWorld);
                        Color fhCol = Color.Lerp(Color.Lerp(ridgeFar, mountainHaze, 0.35f), ridgeFar, mist);
                        float edgeAA = Mathf.Clamp01((farHillY - yWorld) * 18f);
                        col = Color.Lerp(col, fhCol, edgeAA);
                    }

                    // Colina média verde-suave
                    if (yWorld <= midHillY)
                    {
                        float shade = TerrainHeightProfile.SmoothRange(midHillY, midHillY - 1.1f, yWorld);
                        Color mhCol = Color.Lerp(ridgeMid, Color.Lerp(ridgeMid, valleySunGrass, 0.35f), 1f - shade);
                        float edgeAA = Mathf.Clamp01((midHillY - yWorld) * 18f);
                        col = Color.Lerp(col, mhCol, edgeAA);
                    }

                    // Linha de pinheiros distantes dessaturada com névoa
                    if (yWorld <= pineTopY)
                    {
                        float pHaze = TerrainHeightProfile.SmoothRange(pineTopY - 0.55f, pineTopY, yWorld);
                        Color pCol = Color.Lerp(pineSil, mountainHaze, pHaze * 0.38f);
                        float edgeAA = Mathf.Clamp01((pineTopY - yWorld) * 20f);
                        col = Color.Lerp(col, pCol, edgeAA);
                    }

                    // Campina ondulante até a base (-5.80f) para eliminar qualquer fresta azul!
                    if (yWorld <= meadowHorizonY)
                    {
                        float depth = Mathf.Clamp01((meadowHorizonY - yWorld) / 3.2f);
                        float sunBand = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 6f - yWorld * 1.4f);
                        Color mCol = Color.Lerp(valleySunGrass, valleyMidGrass, depth * 0.65f);
                        mCol = Color.Lerp(mCol, valleyBase, TerrainHeightProfile.SmoothRange(0.45f, 1.0f, depth) * 0.65f);
                        mCol = Color.Lerp(mCol, valleySunGrass, sunBand * 0.22f * (1f - depth));
                        float edgeAA = Mathf.Clamp01((meadowHorizonY - yWorld) * 22f);
                        col = Color.Lerp(col, mCol, edgeAA);
                    }

                    col.a = 1f;
                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();

            cachedSeamlessBgSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
            return cachedSeamlessBgSprite;
        }

        private static void SmoothHorizontalTileSeam(Color[] pixels, int width, int height)
        {
            if (pixels == null || width < 16 || height < 1) return;
            int seamWidth = Mathf.Clamp(width / 24, 2, width / 4);
            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                Color seamColor = Color.Lerp(pixels[row], pixels[row + width - 1], 0.5f);
                for (int x = 0; x < seamWidth; x++)
                {
                    float blend = x / (float)(seamWidth - 1);
                    int left = row + x;
                    int right = row + width - 1 - x;
                    Color leftOriginal = pixels[left];
                    Color rightOriginal = pixels[right];
                    pixels[left] = Color.Lerp(seamColor, leftOriginal, blend);
                    pixels[right] = Color.Lerp(seamColor, rightOriginal, blend);
                }
            }
        }

        /// <summary>
        /// Faixa contínua e periódica (1.00x fixa no mundo, SEM espelhamento flipX!) cobrindo
        /// desde a margem superior (-2.05f), passando pela estrada arenosa dourada (-3.64f..-2.44f, rodas em -3.45f)
        /// e estendendo todo o prado verde florido inferior até Y = -5.80f — eliminando qualquer faixa azul vazia
        /// e garantindo que chão, flores e pedras musgosas andem perfeitamente juntos com a bicicleta!
        /// </summary>
        public static Sprite LoadForestRoadStripSprite(float cameraWorldHeight)
        {
            if (cachedSeamlessRoadStripSprite != null) return cachedSeamlessRoadStripSprite;

            const int w = 2048;
            const int h = 300; // 3.75 unidades a 80 PPU => cobre [-5.80 .. -2.05]
            const float ppu = 80f;
            Texture2D stripTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            stripTex.filterMode = FilterMode.Bilinear;
            stripTex.wrapMode = TextureWrapMode.Repeat;

            Color[] px = new Color[w * h];

            Color meadowDeep       = new Color(0.27f, 0.38f, 0.23f, 1f);
            Color meadowMid        = new Color(0.36f, 0.49f, 0.29f, 1f);
            Color meadowSun        = new Color(0.46f, 0.59f, 0.36f, 1f);
            Color grassTuftDark    = new Color(0.21f, 0.33f, 0.19f, 1f);
            Color grassTuftLight   = new Color(0.52f, 0.64f, 0.39f, 1f);

            Color dirtCenterSun    = new Color(0.91f, 0.78f, 0.56f, 1f);
            Color dirtWarmMid      = new Color(0.86f, 0.70f, 0.47f, 1f);
            Color dirtTrack        = new Color(0.76f, 0.58f, 0.37f, 1f);
            Color dirtEdgeShade    = new Color(0.72f, 0.55f, 0.35f, 1f);

            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w; // periódico em [0..1)
                float topEdgeWorld = -2.44f
                    + 0.032f * Mathf.Sin(u * Mathf.PI * 6f)
                    + 0.018f * Mathf.Cos(u * Mathf.PI * 14f + 0.7f);
                float botEdgeWorld = -3.64f
                    + 0.028f * Mathf.Cos(u * Mathf.PI * 8f + 0.5f)
                    + 0.016f * Mathf.Sin(u * Mathf.PI * 18f);

                float meander = 0.024f * Mathf.Sin(u * Mathf.PI * 6f) + 0.012f * Mathf.Cos(u * Mathf.PI * 14f);
                float rutTop = -2.76f + meander;
                float rutBot = -3.38f + meander * 0.85f;
                float dapple = 0.5f + 0.30f * Mathf.Sin(u * Mathf.PI * 10f) + 0.18f * Mathf.Cos(u * Mathf.PI * 22f);

                for (int y = 0; y < h; y++)
                {
                    float yWorld = RoadBottomWorldY + (y / (float)(h - 1)) * (h / ppu);

                    // Base de grama rica cobrindo todo o prado inferior (-5.80..-3.64) e a margem superior (-2.44..-2.05)
                    float vMeadow = Mathf.Clamp01((yWorld - RoadBottomWorldY) / 2.60f);
                    float grassStripe = Mathf.Sin(u * Mathf.PI * 24f + yWorld * 3.1f) * 0.035f
                                      + Mathf.Cos(u * Mathf.PI * 40f - yWorld * 2.2f) * 0.025f;
                    Color gCol = Color.Lerp(meadowDeep, meadowMid, TerrainHeightProfile.SmoothRange(0.05f, 0.65f, vMeadow));
                    gCol = Color.Lerp(gCol, meadowSun, TerrainHeightProfile.SmoothRange(0.50f, 0.98f, vMeadow) * 0.85f);
                    float grain = (TrailHash2(x & 511, y) - 0.5f) * 0.05f + grassStripe;
                    gCol = new Color(
                        Mathf.Clamp01(gCol.r + grain * 0.8f),
                        Mathf.Clamp01(gCol.g + grain),
                        Mathf.Clamp01(gCol.b + grain * 0.6f), 1f);

                    // Máscara suave da estrada de terra (-3.64..-2.44)
                    float inBot = TerrainHeightProfile.SmoothRange(botEdgeWorld - 0.05f, botEdgeWorld + 0.04f, yWorld);
                    float inTop = 1f - TerrainHeightProfile.SmoothRange(topEdgeWorld - 0.04f, topEdgeWorld + 0.05f, yWorld);
                    float trailMask = inBot * inTop;

                    Color finalCol = gCol;
                    if (trailMask > 0.002f)
                    {
                        float vNorm = Mathf.Clamp01((yWorld - botEdgeWorld) / Mathf.Max(0.05f, topEdgeWorld - botEdgeWorld));
                        float centerRidge = 1f - Mathf.Abs(vNorm - 0.50f) * 2f;
                        Color roadCol = Color.Lerp(dirtWarmMid, dirtCenterSun, TerrainHeightProfile.SmoothRange(0.15f, 0.88f, centerRidge));

                        float edgeDark = 1f - TerrainHeightProfile.SmoothRange(0f, 0.22f, Mathf.Min(vNorm, 1f - vNorm));
                        roadCol = Color.Lerp(roadCol, dirtEdgeShade, edgeDark * 0.60f);

                        float d1 = (yWorld - rutTop) / 0.09f;
                        float d2 = (yWorld - rutBot) / 0.09f;
                        float ruts = Mathf.Clamp01((Mathf.Exp(-d1 * d1) + Mathf.Exp(-d2 * d2)) * 0.36f);
                        roadCol = Color.Lerp(roadCol, dirtTrack, ruts);

                        roadCol = Color.Lerp(roadCol, new Color(0.97f, 0.88f, 0.68f, 1f), TerrainHeightProfile.SmoothRange(0.55f, 0.92f, dapple) * 0.22f);

                        float rGrain = (TrailHash2(x & 511, y) - 0.5f) * 0.055f + (TrailHash2((x / 2) & 255, y / 2) - 0.5f) * 0.04f;
                        roadCol = new Color(
                            Mathf.Clamp01(roadCol.r + rGrain),
                            Mathf.Clamp01(roadCol.g + rGrain * 0.92f),
                            Mathf.Clamp01(roadCol.b + rGrain * 0.80f), 1f);

                        finalCol = Color.Lerp(gCol, roadCol, trailMask);
                    }

                    // Transição alfa suave apenas na borda superior da margem gramada (-2.24..-2.05) para fundir com o vale distante
                    if (yWorld > -2.26f)
                    {
                        float topFeather = 1f - TerrainHeightProfile.SmoothRange(-2.26f, -2.05f, yWorld);
                        finalCol.a = topFeather;
                    }
                    px[y * w + x] = finalCol;
                }
            }

            // Seixos miúdos e pétalas quentes discretas na estrada (sem pedregulhos cinzas gigantes!)
            Color pebbleMid = new Color(0.68f, 0.54f, 0.39f, 1f);
            Color pebbleHi  = new Color(0.86f, 0.76f, 0.59f, 1f);
            for (int i = 0; i < 80; i++)
            {
                int pxX = 16 + Mathf.RoundToInt(TrailHash2(i * 17, 91) * (w - 32));
                float yW = -3.55f + TrailHash2(i * 29, 97) * 1.02f;
                int pxY = Mathf.RoundToInt((yW - RoadBottomWorldY) * ppu);
                DrawTrailPetalOrPebble(px, w, h, pxX, pxY, 2 + (i % 3), 1 + (i % 2), pebbleMid, pebbleHi, false);
            }

            // Tufos de grama e florzinhas delicadas nas margens superior (-2.44f) e inferior (-3.64f) da estrada
            // e espalhadas pelo prado inferior (-5.45f..-3.72f) — todas 1.00x travadas com o chão!
            for (int i = 0; i < 110; i++)
            {
                int tx = 14 + Mathf.RoundToInt(TrailHash2(i * 61, 131) * (w - 28));
                float u = tx / (float)w;
                float topEdgeWorld = -2.44f + 0.032f * Mathf.Sin(u * Mathf.PI * 6f);
                float botEdgeWorld = -3.64f + 0.028f * Mathf.Cos(u * Mathf.PI * 8f + 0.5f);
                int topY = Mathf.RoundToInt((topEdgeWorld - RoadBottomWorldY) * ppu) - 3;
                int botY = Mathf.RoundToInt((botEdgeWorld - RoadBottomWorldY) * ppu) - 4;
                DrawTrailGrassTuft(px, w, h, tx, topY, 8 + (i % 5), grassTuftDark, grassTuftLight);
                DrawTrailGrassTuft(px, w, h, tx, botY, 9 + ((i + 2) % 6), grassTuftDark, grassTuftLight);
            }

            // Lâminas de grama altas, pedrinhas musgosas e florzinhas roxas/brancas no prado inferior (-5.40..-3.80)
            Color stoneInk = new Color(0.24f, 0.16f, 0.12f, 0.88f);
            Color stoneFill = new Color(0.54f, 0.57f, 0.52f, 1f);
            Color stoneHi = new Color(0.75f, 0.77f, 0.71f, 1f);
            Color stoneShade = new Color(0.36f, 0.40f, 0.35f, 1f);
            for (int r = 0; r < 10; r++)
            {
                int rxPos = 90 + Mathf.RoundToInt(((r + 0.5f) / 10f) * (w - 180));
                float yW = -4.95f + TrailHash2(r * 19, 41) * 1.05f;
                int ryPos = Mathf.RoundToInt((yW - RoadBottomWorldY) * ppu);
                int radX = 16 + (r % 3) * 5;
                int radY = 9 + (r % 2) * 3;
                DrawTrailSteppingStone(px, w, h, rxPos, ryPos, radX, radY, stoneFill, stoneHi, stoneShade, stoneInk);
                DrawTrailGrassTuft(px, w, h, rxPos - radX + 2, ryPos - 2, 11, grassTuftDark, grassTuftLight);
                DrawTrailGrassTuft(px, w, h, rxPos + radX - 2, ryPos - 2, 10, grassTuftDark, grassTuftLight);
            }

            Color[] wildFlowerCols =
            {
                new Color(0.74f, 0.56f, 0.92f, 1f), // Lavanda
                new Color(0.99f, 0.97f, 0.90f, 1f), // Margarida creme
                new Color(1.00f, 0.88f, 0.34f, 1f), // Flor amarela
                new Color(0.98f, 0.62f, 0.74f, 1f)  // Rosa suave
            };
            for (int f = 0; f < 130; f++)
            {
                int fx = 16 + Mathf.RoundToInt(TrailHash2(f * 37, 211) * (w - 32));
                float yW = (f % 4 == 0)
                    ? (-2.40f + TrailHash2(f * 41, 223) * 0.14f)  // Margem superior
                    : (-5.35f + TrailHash2(f * 43, 227) * 1.62f); // Prado inferior
                int fy = Mathf.RoundToInt((yW - RoadBottomWorldY) * ppu);
                DrawTrailGrassTuft(px, w, h, fx, fy - 4, 8 + (f % 5), grassTuftDark, grassTuftLight);
                Color fc = wildFlowerCols[f % wildFlowerCols.Length];
                Color fHi = Color.Lerp(fc, Color.white, 0.40f);
                DrawTrailPetalOrPebble(px, w, h, fx + 1, fy + 4, 3, 3, fc, fHi, false);
                if (f % 3 == 0)
                {
                    DrawTrailPetalOrPebble(px, w, h, fx - 5, fy + 2, 2, 2, fc, fHi, false);
                    DrawTrailPetalOrPebble(px, w, h, fx + 6, fy + 1, 2, 2, fc, fHi, false);
                }
            }

            stripTex.SetPixels(px);
            stripTex.Apply();

            cachedSeamlessRoadStripSprite = Sprite.Create(
                stripTex,
                new Rect(0, 0, w, h),
                new Vector2(0.5f, 0f),
                ppu);
            return cachedSeamlessRoadStripSprite;
        }

        private static float TrailHash2(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7FFFFFFF) / 2147483647f;
        }

        private static void BlendTrailPx(Color[] buf, int w, int h, int x, int y, Color col, float alpha)
        {
            if (x < 0 || x >= w || y < 0 || y >= h || alpha <= 0.001f) return;
            int idx = y * w + x;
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

        public static Sprite LoadGirlBikeSprite()
        {
            // Pivô Y = 83/1024 (0.08105f) corresponde exatamente à base inferior dos pneus em girl_bike.png
            return LoadResourceSprite("Floresta/girl_bike", 3.3f, 83f / 1024f);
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
            cachedGirlBikeNoPuppySprite = Sprite.Create(copy, new Rect(0, 0, w, h), new Vector2(0.5f, 83f / 1024f), ppu);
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
            if (src == null)
            {
                bool happy = state == PuppyAnimState.Feliz || state == PuppyAnimState.RecebendoCarinho;
                bool resting = state == PuppyAnimState.Descansando;
                Sprite open = PedalIllustrations.Load(happy ? "PuppyHappy" : "PuppyCalm", 0.95f, 0.20f);
                Sprite closed = PedalIllustrations.Load(happy ? "PuppyJoy" : "PuppyBlink", 0.95f, 0.20f);
                if (open == null || closed == null) return null;

                frames = new[] { resting ? closed : open, closed };
                cachedBasketPuppyStateFrames[key] = frames;
                return frames;
            }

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
