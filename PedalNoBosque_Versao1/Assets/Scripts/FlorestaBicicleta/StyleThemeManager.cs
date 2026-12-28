using System.Collections.Generic;
using UnityEngine;

namespace FlorestaBicicleta
{
    public enum GameVisualTheme
    {
        Bosque,
        Natal,
        Emo,
        Primavera
    }

    /// <summary>
    /// Gerencia os Temas Visuais escolhidos pelo jogador na entrada e a evolução de estilo
    /// da protagonista, do cachorrinho e da interface a cada 30 pontos ganhos no passeio.
    /// </summary>
    public static class StyleThemeManager
    {
        private static readonly Dictionary<GameVisualTheme, Sprite> hatCache = new Dictionary<GameVisualTheme, Sprite>();
        public static string GetMissionOutfitDisplayName(int outfitIndex) { switch (outfitIndex) { case 1: return "Blusa Branca & Calça Preta"; case 2: return "Camisa Rosa & Calça Branca"; case 3: return "Camisa Amarela & Jeans Escuro"; case 4: return "Manga Longa & Legging Preta"; case 5: return "Camisa Verde & Shorts Jeans"; default: return "Visual Original"; } } public static Sprite GetOrCreateThemedBikeSprite(Sprite baseSprite, GameVisualTheme style) => GetOrCreateThemedBikeSprite(baseSprite, style, 0);

        public static Sprite GetOrCreateThemedBikeSprite(Sprite baseSprite, GameVisualTheme style, int missionOutfitIndex)
        {
            return GetOrCreateThemedBikeSprite(baseSprite, style, missionOutfitIndex, Color.white, Color.white);
        }

        private static readonly Dictionary<(Sprite, GameVisualTheme, int, Color, Color, string), Sprite> equippedBikeCache =
            new Dictionary<(Sprite, GameVisualTheme, int, Color, Color, string), Sprite>();

        public static Sprite GetOrCreateThemedBikeSprite(Sprite baseSprite, GameVisualTheme style, int missionOutfitIndex,
            Color frameTint, Color basketTint)
        {
            return GetOrCreateThemedBikeSprite(baseSprite, style, missionOutfitIndex, frameTint, basketTint, "wheel_default");
        }

        public static Sprite GetOrCreateThemedBikeSprite(Sprite baseSprite, GameVisualTheme style, int missionOutfitIndex,
            Color frameTint, Color basketTint, string wheelId)
        {
            if (string.IsNullOrEmpty(wheelId)) wheelId = "wheel_default";
            if (baseSprite == null || (style == GameVisualTheme.Bosque && missionOutfitIndex <= 0
                && frameTint == Color.white && basketTint == Color.white && wheelId == "wheel_default")) return baseSprite;
            var key = (baseSprite, style, missionOutfitIndex, frameTint, basketTint, wheelId);
            if (equippedBikeCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D copy = FlorestaSpriteFactory.GetReadableTextureCopy(baseSprite.texture);
            if (copy == null || !copy.isReadable) return baseSprite;

            Color[] px = copy.GetPixels();
            int w = copy.width;
            int h = copy.height;
            // Região da cabeça/capacete em girl_bike.png (terço superior esquerdo/central)
            int minY = Mathf.RoundToInt(h * 0.68f);
            int maxY = h - 1;
            int minX = Mathf.RoundToInt(w * 0.18f);
            int maxX = Mathf.RoundToInt(w * 0.68f);

            for (int y = minY; y <= maxY; y++)
            {
                int row = y * w;
                for (int x = minX; x <= maxX; x++)
                {
                    Color c = px[row + x];
                    if (c.a < 0.2f) continue;

                    // Detecta o capacete ciano-turquesa (azul+verde bem maiores que vermelho)
                    bool isCyanHelmet = c.b > c.r * 1.25f && c.g > c.r * 1.15f && c.b > 0.35f;
                    // Faixa branca/clara no capacete
                    bool isHelmetStripe = isCyanHelmet && c.r > 0.55f && c.g > 0.78f && c.b > 0.78f;

                    if (isCyanHelmet)
                    {
                        float lum = Mathf.Clamp01((c.r * 0.25f + c.g * 0.45f + c.b * 0.45f));
                        if (style == GameVisualTheme.Natal)
                        {
                            // Capacete vermelho de Natal com faixa branca fofa
                            px[row + x] = isHelmetStripe
                                ? new Color(0.98f, 0.96f, 0.92f, c.a)
                                : Color.Lerp(new Color(0.58f, 0.08f, 0.12f, c.a), new Color(0.92f, 0.20f, 0.22f, c.a), lum);
                        }
                        else if (style == GameVisualTheme.Emo)
                        {
                            // Capacete roxo-escuro estilizado com faixa lilás
                            px[row + x] = isHelmetStripe
                                ? new Color(0.84f, 0.56f, 1.0f, c.a)
                                : Color.Lerp(new Color(0.14f, 0.08f, 0.24f, c.a), new Color(0.36f, 0.20f, 0.54f, c.a), lum);
                        }
                        else if (style == GameVisualTheme.Primavera)
                        {
                            // Capacete rosa-floral com faixa creme
                            px[row + x] = isHelmetStripe
                                ? new Color(1.0f, 0.96f, 0.86f, c.a)
                                : Color.Lerp(new Color(0.68f, 0.24f, 0.44f, c.a), new Color(0.98f, 0.54f, 0.74f, c.a), lum);
                        }
                    }
                }
            }

            if (missionOutfitIndex > 0) ApplyMissionOutfitPixels(px, w, h, missionOutfitIndex);
            ApplyEquipmentTint(px, w, h, frameTint, basketTint);
            if (wheelId != "wheel_default") ApplyWheelTint(px, w, h, wheelId);
            copy.SetPixels(px);
            copy.Apply();
            copy.filterMode = FilterMode.Bilinear;
            copy.wrapMode = TextureWrapMode.Clamp;

            Vector2 normPivot = new Vector2(baseSprite.pivot.x / baseSprite.rect.width, baseSprite.pivot.y / baseSprite.rect.height);
            Sprite themed = Sprite.Create(copy, baseSprite.rect, normPivot, baseSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            equippedBikeCache[key] = themed;
            return themed;
        }

        private static void ApplyEquipmentTint(Color[] pixels, int width, int height, Color frameTint, Color basketTint)
        {
            if (frameTint == Color.white && basketTint == Color.white) return;
            for (int y = Mathf.RoundToInt(height * .12f); y < height * .50f; y++)
            {
                float v = y / (float)height;
                for (int x = Mathf.RoundToInt(width * .11f); x < width * .88f; x++)
                {
                    float u = x / (float)width;
                    int index = y * width + x;
                    Color source = pixels[index];
                    if (source.a < .15f) continue;

                    // A cor rosa do quadro fica abaixo da roupa. Preserve os tênis e as rodas.
                    bool shoe = u > .39f && u < .57f && v < .27f;
                    bool pinkFrame = !shoe && v < .44f && source.r > source.g + .10f
                        && source.b > source.g + .025f && source.r > .42f;
                    bool wicker = u > .66f && u < .81f && v > .38f && source.r > source.g + .045f
                        && source.g > source.b + .055f;
                    if (pinkFrame && frameTint != Color.white)
                        pixels[index] = Color.Lerp(source, ShadeEquipment(frameTint, source), .96f);
                    else if (wicker && basketTint != Color.white)
                        pixels[index] = Color.Lerp(source, ShadeEquipment(basketTint, source), .92f);
                }
            }
        }

        private static Color ShadeEquipment(Color tint, Color source)
        {
            float light = Mathf.Lerp(.45f, 1.24f, Mathf.Clamp01((source.r + source.g + source.b) / 3f));
            return new Color(Mathf.Clamp01(tint.r * light), Mathf.Clamp01(tint.g * light), Mathf.Clamp01(tint.b * light), source.a);
        }

        private static void ApplyWheelTint(Color[] pixels, int width, int height, string wheelId)
        {
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                if (v > 0.30f) continue;
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    if (u > 0.38f && u < 0.58f) continue;
                    int idx = row + x;
                    Color s = pixels[idx];
                    if (s.a < 0.20f) continue;
                    float lum = (s.r + s.g + s.b) / 3f;
                    bool isDarkTireOrRim = lum < 0.45f || (Mathf.Abs(s.r - s.g) < 0.08f && Mathf.Abs(s.g - s.b) < 0.08f && lum < 0.78f);
                    if (!isDarkTireOrRim) continue;

                    Color target;
                    if (wheelId == "wheel_branca")
                        target = new Color(0.95f, 0.93f, 0.85f, s.a);
                    else if (wheelId == "wheel_dourada")
                        target = new Color(1f, 0.82f, 0.16f, s.a);
                    else
                        target = Color.HSVToRGB(Mathf.Repeat(u * 2.8f + v * 1.6f, 1f), 0.85f, 0.96f);

                    target.a = s.a;
                    pixels[idx] = Color.Lerp(s, target, 0.86f);
                }
            }
        }

        private static void ApplyMissionOutfitPixels(Color[] px, int w, int h, int outfitIndex)
        {
            Color shirtDark, shirtLight, pantsDark, pantsLight;
            switch (outfitIndex)
            {
                case 1: shirtDark = new Color(0.78f, 0.80f, 0.84f); shirtLight = new Color(0.98f, 0.98f, 0.99f); pantsDark = new Color(0.08f, 0.09f, 0.11f); pantsLight = new Color(0.22f, 0.23f, 0.27f); break;
                case 2: shirtDark = new Color(0.72f, 0.26f, 0.46f); shirtLight = new Color(0.98f, 0.56f, 0.74f); pantsDark = new Color(0.78f, 0.79f, 0.82f); pantsLight = new Color(0.98f, 0.98f, 0.96f); break;
                case 3: shirtDark = new Color(0.78f, 0.58f, 0.12f); shirtLight = new Color(0.99f, 0.86f, 0.30f); pantsDark = new Color(0.08f, 0.14f, 0.30f); pantsLight = new Color(0.18f, 0.28f, 0.52f); break;
                case 4: shirtDark = new Color(0.24f, 0.36f, 0.58f); shirtLight = new Color(0.46f, 0.62f, 0.86f); pantsDark = new Color(0.06f, 0.06f, 0.08f); pantsLight = new Color(0.17f, 0.17f, 0.21f); break;
                default: shirtDark = new Color(0.16f, 0.46f, 0.24f); shirtLight = new Color(0.36f, 0.76f, 0.46f); pantsDark = new Color(0.16f, 0.34f, 0.62f); pantsLight = new Color(0.32f, 0.54f, 0.82f); break;
            }
            int torsoMinY = Mathf.RoundToInt(h * 0.43f), torsoMaxY = Mathf.RoundToInt(h * 0.62f);
            int torsoMinX = Mathf.RoundToInt(w * 0.28f), torsoMaxX = Mathf.RoundToInt(w * 0.56f);
            int pantsMinY = Mathf.RoundToInt(h * 0.20f), pantsMaxY = Mathf.RoundToInt(h * 0.49f);
            int pantsMinX = Mathf.RoundToInt(w * 0.25f), pantsMaxX = Mathf.RoundToInt(w * 0.60f);
            int shortCutY = Mathf.RoundToInt(h * 0.34f);

            int maxLoopX = Mathf.Max(torsoMaxX, pantsMaxX);
            int minLoopX = Mathf.Min(torsoMinX, pantsMinX);
            for (int y = pantsMinY; y <= torsoMaxY; y++)
            {
                int row = y * w;
                for (int x = minLoopX; x <= maxLoopX; x++)
                {
                    Color c = px[row + x];
                    if (c.a < 0.2f) continue;
                    float lum = Mathf.Clamp01(c.r * 0.30f + c.g * 0.50f + c.b * 0.20f);
                    if (lum < 0.16f) continue;

                    if (y >= torsoMinY && y <= torsoMaxY && x >= torsoMinX && x <= torsoMaxX)
                    {
                        // Protege a ponta do cabelo castanho esvoaçante à esquerda/ombro
                        if (x < w * 0.36f && y > h * 0.55f) continue;
                        bool isBrownHair = c.r > c.g * 1.20f && c.g > c.b * 1.22f && c.r < 0.78f;
                        if (isBrownHair) continue;

                        bool isCoralOrCreamShirt = c.r > c.b * 1.12f && c.r > 0.46f && !(c.g > 0.62f && c.b > 0.48f && x > w * 0.46f && outfitIndex != 4);
                        if (isCoralOrCreamShirt)
                        {
                            Color tinted = Color.Lerp(shirtDark, shirtLight, Mathf.InverseLerp(0.22f, 0.92f, lum));
                            tinted.a = c.a;
                            px[row + x] = tinted;
                            continue;
                        }
                    }

                    if (y >= pantsMinY && y <= pantsMaxY && x >= pantsMinX && x <= pantsMaxX)
                    {
                        bool isBlueJeans = c.b > c.r * 1.12f && c.b > 0.24f;
                        if (isBlueJeans)
                        {
                            if (outfitIndex == 5 && y < shortCutY)
                            {
                                Color skin = Color.Lerp(new Color(0.76f, 0.55f, 0.43f), new Color(0.95f, 0.77f, 0.64f), Mathf.InverseLerp(0.20f, 0.85f, lum));
                                skin.a = c.a;
                                px[row + x] = skin;
                            }
                            else
                            {
                                Color tinted = Color.Lerp(pantsDark, pantsLight, Mathf.InverseLerp(0.20f, 0.85f, lum));
                                tinted.a = c.a;
                                px[row + x] = tinted;
                            }
                        }
                    }
                }
            }
        }

        public static GameVisualTheme ParseTheme(string id)
        {
            switch ((id ?? "").ToLowerInvariant())
            {
                case "natal":     return GameVisualTheme.Natal;
                case "emo":       return GameVisualTheme.Emo;
                case "primavera": return GameVisualTheme.Primavera;
                default:          return GameVisualTheme.Bosque;
            }
        }

        public static string ToId(GameVisualTheme theme)
        {
            switch (theme)
            {
                case GameVisualTheme.Natal:     return "natal";
                case GameVisualTheme.Emo:       return "emo";
                case GameVisualTheme.Primavera: return "primavera";
                default:                        return "bosque";
            }
        }

        public static string GetDisplayName(GameVisualTheme theme)
        {
            switch (theme)
            {
                case GameVisualTheme.Natal:     return "Natal Encantado";
                case GameVisualTheme.Emo:       return "Estilo Emo";
                case GameVisualTheme.Primavera: return "Primavera Florida";
                default:                        return "Bosque Clássico";
            }
        }

        public static GameVisualTheme CycleNext(GameVisualTheme current)
        {
            int next = ((int)current + 1) % 4;
            return (GameVisualTheme)next;
        }

        /// <summary>
        /// Cor principal dos cartões do HUD casada com o tema escolhido pelo jogador.
        /// </summary>
        public static Color GetHudCardColor(GameVisualTheme theme)
        {
            switch (theme)
            {
                case GameVisualTheme.Natal:     return new Color(0.28f, 0.10f, 0.12f, 0.94f);
                case GameVisualTheme.Emo:       return new Color(0.15f, 0.10f, 0.24f, 0.95f);
                case GameVisualTheme.Primavera: return new Color(0.18f, 0.30f, 0.24f, 0.94f);
                default:                        return new Color(0.08f, 0.21f, 0.16f, 0.94f);
            }
        }

        public static Color GetHudAccentColor(GameVisualTheme theme)
        {
            switch (theme)
            {
                case GameVisualTheme.Natal:     return new Color(0.95f, 0.78f, 0.32f, 0.85f);
                case GameVisualTheme.Emo:       return new Color(0.76f, 0.54f, 0.98f, 0.85f);
                case GameVisualTheme.Primavera: return new Color(0.98f, 0.68f, 0.82f, 0.85f);
                default:                        return new Color(0.96f, 0.86f, 0.60f, 0.72f);
            }
        }

        /// <summary>
        /// Determina o estágio de estilo da personagem/cachorro com base no tema escolhido + pontuação (a cada 30 pts).
        /// 0..29: tema escolhido | 30..59: Natal | 60..89: Emo | 90..119: Primavera + troca de visual do cachorro.
        /// </summary>
        public static GameVisualTheme GetEffectiveCharacterStyle(GameVisualTheme baseTheme, int score, out int tier)
        {
            tier = Mathf.Max(0, score / 150);
            if (tier == 0) return baseTheme;
            int idx = ((int)baseTheme + tier) % 4;
            return (GameVisualTheme)idx;
        }

        public static Color GetBikeTint(GameVisualTheme style)
        {
            switch (style)
            {
                case GameVisualTheme.Natal:     return new Color(1f, 0.92f, 0.92f, 1f);
                case GameVisualTheme.Emo:       return new Color(0.88f, 0.82f, 0.98f, 1f);
                case GameVisualTheme.Primavera: return new Color(1f, 0.94f, 0.98f, 1f);
                default:                        return Color.white;
            }
        }

        public static StyleAccessoriesFactory.PuppyOutfitStyle GetPuppyOutfitForStyle(GameVisualTheme style, int tier)
        {
            if (tier >= 3 && style == GameVisualTheme.Bosque) return StyleAccessoriesFactory.PuppyOutfitStyle.Capinha;
            switch (style)
            {
                case GameVisualTheme.Natal:     return StyleAccessoriesFactory.PuppyOutfitStyle.Sueter;
                case GameVisualTheme.Emo:       return StyleAccessoriesFactory.PuppyOutfitStyle.Bandana;
                case GameVisualTheme.Primavera: return StyleAccessoriesFactory.PuppyOutfitStyle.ColeiraFlor;
                default:                        return StyleAccessoriesFactory.PuppyOutfitStyle.Capinha;
            }
        }

        public static Sprite GetOrCreateThemeHatSprite(GameVisualTheme style)
        {
            if (style == GameVisualTheme.Bosque) return StyleAccessoriesFactory.GetOrCreateTiaraFlowersSprite();
            if (hatCache.TryGetValue(style, out Sprite cached) && cached != null) return cached;

            const int w = 76, h = 58;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);

            Color ink = new Color(0.22f, 0.10f, 0.07f, 1f);
            if (style == GameVisualTheme.Natal)
            {
                // Gorro de Natal aconchegante com pompom creme
                Color red = new Color(0.86f, 0.18f, 0.22f, 1f);
                Color cream = new Color(0.98f, 0.96f, 0.90f, 1f);
                DrawEllipse(tex, 38, 16, 26, 9, ink);
                DrawEllipse(tex, 38, 16, 24, 7, cream);
                for (int y = 20; y <= 46; y++)
                {
                    float t = (y - 20f) / 26f;
                    int halfW = Mathf.RoundToInt(Mathf.Lerp(21f, 4f, t));
                    int cx = Mathf.RoundToInt(Mathf.Lerp(38f, 22f, t * t));
                    for (int x = cx - halfW - 2; x <= cx + halfW + 2; x++)
                    {
                        if (x < 0 || x >= w) continue;
                        bool border = x < cx - halfW || x > cx + halfW;
                        tex.SetPixel(x, y, border ? ink : red);
                    }
                }
                DrawCircle(tex, 20, 47, 7, ink);
                DrawCircle(tex, 20, 47, 5, cream);
            }
            else if (style == GameVisualTheme.Emo)
            {
                // Boina / gorro estilizado roxo escuro com estrelinha lilás
                Color purpleDark = new Color(0.20f, 0.12f, 0.30f, 1f);
                Color lilac = new Color(0.84f, 0.56f, 1f, 1f);
                DrawEllipse(tex, 38, 22, 27, 15, ink);
                DrawEllipse(tex, 38, 22, 25, 13, purpleDark);
                DrawEllipse(tex, 38, 13, 25, 6, ink);
                DrawEllipse(tex, 38, 13, 23, 4, new Color(0.32f, 0.20f, 0.44f, 1f));
                DrawCircle(tex, 49, 23, 5, ink);
                DrawCircle(tex, 49, 23, 3.5f, lilac);
            }
            else // Primavera
            {
                Color vine = new Color(0.28f, 0.62f, 0.26f, 1f);
                Color pink = new Color(1f, 0.58f, 0.78f, 1f);
                Color yellow = new Color(1f, 0.88f, 0.36f, 1f);
                DrawEllipse(tex, 38, 16, 25, 7, ink);
                DrawEllipse(tex, 38, 16, 23, 5, vine);
                int[] fx = { 22, 38, 54 };
                foreach (int x in fx)
                {
                    DrawCircle(tex, x, 22, 7, ink);
                    DrawCircle(tex, x, 22, 5.5f, pink);
                    DrawCircle(tex, x, 22, 2.5f, yellow);
                }
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.32f), 86f);
            hatCache[style] = sp;
            return sp;
        }

        private static void DrawCircle(Texture2D tex, float cx, float cy, float r, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + r));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + r));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                        tex.SetPixel(x, y, c);
        }

        private static void DrawEllipse(Texture2D tex, float cx, float cy, float rx, float ry, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + rx));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + ry));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x - cx) / Mathf.Max(1f, rx);
                    float ny = (y - cy) / Mathf.Max(1f, ry);
                    if (nx * nx + ny * ny <= 1f) tex.SetPixel(x, y, c);
                }
        }
    }
}
