using System.Collections.Generic;
using UnityEngine;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Fábrica procedural 2D (estilo Cozy Storybook com contorno suave) para:
    /// - Cabelo comprido esvoaçante e rabo de cavalo da ciclista (sempre altos e seguros, longe da roda traseira);
    /// - Tiara delicada com enfeite de flores sobre o capacete/cabelo;
    /// - Enfeites extras da bicicleta (fitas no guidão, laço floral da cesta e florzinhas nos cubos das rodas);
    /// - Roupinhas personalizadas para o cachorrinho na cesta e para os outros animais da floresta.
    /// </summary>
    public static class StyleAccessoriesFactory
    {
        public enum HairStyle { CabeloComprido, RaboDeCavalo }
        public enum PuppyOutfitStyle { Natural, Bandana, Sueter, Capinha, ColeiraFlor }
        private static readonly Dictionary<string, Sprite> wardrobeSprites = new Dictionary<string, Sprite>();

        public static bool CanEquipWardrobeVisual(CustomizationItemDef item)
        {
            return item.category switch
            {
                CustomizationCategory.Personagem => item.id.StartsWith("char_roupa_") || GetWardrobePreview(item.id) != null,
                CustomizationCategory.Capacetes => item.id == "helmet_default" || GetWardrobePiece(item.id) != null,
                CustomizationCategory.Acessorios => item.id == "acc_default" || GetWardrobePiece(item.id) != null,
                CustomizationCategory.Cachorrinho => item.id is "puppy_default" or "puppy_lenco" or "puppy_sueter" or "puppy_capinha",
                _ => true
            };
        }

        public static Sprite GetWardrobePreview(string itemId)
        {
            if (itemId.StartsWith("char_roupa_"))
                return GetAutoCroppedOutfitPreview(itemId);
            if (itemId.StartsWith("bike_") || itemId.StartsWith("basket_"))
                return GetAutoBikeOrBasketPreview(itemId);
            if (itemId.StartsWith("wheel_"))
                return GetAutoWheelPreview(itemId);
            if (itemId.StartsWith("breed_"))
                return GetAutoDogBreedPreview(itemId);
            if (itemId.StartsWith("trail_"))
                return itemId == "trail_coracoes"
                    ? FlorestaSpriteFactory.CreateHeartIconSprite()
                    : StorybookUISpriteFactory.GetIcon(StorybookUISpriteFactory.UIIconKind.Star);
            if (itemId.StartsWith("bell_"))
                return StorybookUISpriteFactory.GetIcon(StorybookUISpriteFactory.UIIconKind.Bell);
            if (itemId == "char_rabo_cavalo") return GetMountedHair(itemId);
            if (itemId == "helmet_default")
            {
                if (wardrobeSprites.TryGetValue(itemId, out Sprite cached)) return cached;
                Sprite bike = FlorestaSpriteFactory.LoadGirlBikeSprite();
                if (bike == null) return null;
                float scale = bike.rect.width / 500f;
                Rect helmet = new Rect(176f * scale, 360f * scale, 135f * scale, 98f * scale);
                Sprite preview = Sprite.Create(bike.texture, helmet, new Vector2(.5f, .5f), bike.pixelsPerUnit);
                wardrobeSprites.Add(itemId, preview);
                return preview;
            }
            if (itemId == "acc_default")
                return StorybookUISpriteFactory.GetIcon(StorybookUISpriteFactory.UIIconKind.Bell);
            if (itemId is "puppy_default" or "puppy_lenco" or "puppy_sueter" or "puppy_capinha")
                return GetOrCreatePuppyOutfitSprite(GetPuppyWardrobeStyle(itemId));
            if (itemId == "char_default")
            {
                Sprite hair = GetMountedHair(itemId);
                if (hair == null) return null;
                const string previewKey = "char_default:preview";
                if (wardrobeSprites.TryGetValue(previewKey, out Sprite cached)) return cached;
                float scale = hair.rect.width / 500f;
                Rect crop = new Rect(77f * scale, 235f * scale, 143f * scale, 141f * scale);
                Sprite preview = Sprite.Create(hair.texture, FindPreviewBounds(hair.texture, crop),
                    new Vector2(.5f, .5f), hair.pixelsPerUnit);
                wardrobeSprites.Add(previewKey, preview);
                return preview;
            }
            return GetWardrobePiece(itemId, preview: true);
        }

        private static Sprite GetAutoCroppedOutfitPreview(string itemId)
        {
            if (wardrobeSprites.TryGetValue(itemId, out Sprite cached)) return cached;
            int idx = itemId switch
            {
                "char_roupa_branca_preta"  => 1,
                "char_roupa_rosa_branca"   => 2,
                "char_roupa_amarela_jeans" => 3,
                "char_roupa_azul_legging"  => 4,
                "char_roupa_verde_shorts"  => 5,
                _                          => 0
            };
            Sprite baseBike = FlorestaSpriteFactory.LoadGirlBikeSprite();
            Sprite themed = StyleThemeManager.GetOrCreateThemedBikeSprite(baseBike, GameVisualTheme.Bosque, idx, Color.white, Color.white);
            if (themed == null) return null;
            Rect r = new Rect(themed.texture.width * 0.24f, themed.texture.height * 0.22f,
                              themed.texture.width * 0.34f, themed.texture.height * 0.42f);
            Sprite sp = Sprite.Create(themed.texture, r, new Vector2(0.5f, 0.5f), themed.pixelsPerUnit);
            wardrobeSprites[itemId] = sp;
            return sp;
        }

        private static Sprite GetAutoBikeOrBasketPreview(string itemId)
        {
            if (wardrobeSprites.TryGetValue(itemId, out Sprite cached)) return cached;
            Sprite baseBike = FlorestaSpriteFactory.LoadGirlBikeSprite();
            if (baseBike == null) return null;

            Color tint = Color.white;
            if (PlayerProgressManager.Instance != null)
            {
                var def = PlayerProgressManager.Instance.Customizations.Find(c => c.id == itemId);
                if (def != null) tint = def.tintColor;
            }
            if (itemId == "bike_default" || itemId == "basket_default") tint = Color.white;

            bool isBike = itemId.StartsWith("bike_");
            Sprite themed = StyleThemeManager.GetOrCreateThemedBikeSprite(
                baseBike, GameVisualTheme.Bosque, 0,
                isBike ? tint : Color.white,
                isBike ? Color.white : tint);
            if (themed == null) return null;

            Rect r = isBike
                ? new Rect(0f, 0f, themed.texture.width, themed.texture.height)
                : new Rect(themed.texture.width * 0.63f, themed.texture.height * 0.38f,
                           themed.texture.width * 0.24f, themed.texture.height * 0.25f);
            Sprite sp = Sprite.Create(themed.texture, r, new Vector2(0.5f, 0.5f), themed.pixelsPerUnit);
            wardrobeSprites[itemId] = sp;
            return sp;
        }

        private static Sprite GetAutoWheelPreview(string itemId)
        {
            if (wardrobeSprites.TryGetValue(itemId, out Sprite cached)) return cached;
            Sprite baseBike = FlorestaSpriteFactory.LoadGirlBikeSprite();
            if (baseBike == null) return null;
            Sprite themed = StyleThemeManager.GetOrCreateThemedBikeSprite(baseBike, GameVisualTheme.Bosque, 0, Color.white, Color.white, itemId);
            if (themed == null) return null;
            Rect r = new Rect(themed.texture.width * 0.58f, 0f, themed.texture.width * 0.34f, themed.texture.height * 0.32f);
            Sprite sp = Sprite.Create(themed.texture, r, new Vector2(0.5f, 0.5f), themed.pixelsPerUnit);
            wardrobeSprites[itemId] = sp;
            return sp;
        }

        private static Sprite GetAutoDogBreedPreview(string itemId)
        {
            if (wardrobeSprites.TryGetValue(itemId, out Sprite cached)) return cached;
            string texName = itemId == "breed_1" ? "animal_cachorro_1" : (itemId == "breed_2" ? "animal_cachorro_2" : "animal_cachorro_0");
            Texture2D tex = Resources.Load<Texture2D>("Floresta/" + texName);
            if (tex == null) return null;
            float ppu = Mathf.Max(tex.width, tex.height) / 0.85f;
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.45f), ppu);
            wardrobeSprites[itemId] = sp;
            return sp;
        }

        public static PuppyOutfitStyle GetPuppyWardrobeStyle(string itemId)
        {
            return itemId switch
            {
                "puppy_lenco" => PuppyOutfitStyle.Bandana,
                "puppy_sueter" => PuppyOutfitStyle.Sueter,
                "puppy_capinha" => PuppyOutfitStyle.Capinha,
                _ => PuppyOutfitStyle.ColeiraFlor
            };
        }

        public static Sprite GetWardrobePiece(string itemId, bool preview = false)
        {
            Rect referenceCrop = itemId switch
            {
                "helmet_salvia" or "helmet_lavanda" or "helmet_raposa" or "helmet_ceu" => new Rect(180, 361, 130, 98),
                "char_colete_mel" or "char_colete_amora" or "char_colete_folha" or "char_capa_amarela" => new Rect(167, 237, 104, 92),
                "acc_lenco_amora" or "acc_cachecol_outono" or "acc_lenco_mel" => new Rect(199, 294, 54, 44),
                _ => Rect.zero
            };
            if (referenceCrop.width == 0f) return null;

            string cacheKey = preview ? itemId + ":preview" : itemId;
            if (wardrobeSprites.TryGetValue(cacheKey, out Sprite sprite)) return sprite;

            Texture2D texture = Resources.Load<Texture2D>("Floresta/Figurino/" + itemId);
            if (texture == null) return null;
            float scale = texture.width / 500f;
            Rect rect = preview
                ? FindPreviewBounds(texture, new Rect(referenceCrop.position * scale, referenceCrop.size * scale))
                : new Rect(0f, 0f, texture.width, texture.height);
            Vector2 pivot = preview ? new Vector2(.5f, .5f) : new Vector2(.5f, 68f / 1024f);
            sprite = Sprite.Create(texture, rect, pivot, texture.height / 3.3f, 0, SpriteMeshType.FullRect);
            wardrobeSprites.Add(cacheKey, sprite);
            return sprite;
        }

        private static Rect FindPreviewBounds(Texture2D texture, Rect fallback)
        {
            Texture2D readable = FlorestaSpriteFactory.GetReadableTextureCopy(texture);
            if (readable == null) return fallback;
            Color32[] pixels = readable.GetPixels32();
            int left = readable.width;
            int right = -1;
            int bottom = readable.height;
            int top = -1;
            for (int y = 0; y < readable.height; y++)
            {
                for (int x = 0; x < readable.width; x++)
                {
                    if (pixels[y * readable.width + x].a < 48) continue;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                    bottom = Mathf.Min(bottom, y);
                    top = Mathf.Max(top, y);
                }
            }
            Object.Destroy(readable);
            if (right < left || top < bottom) return fallback;

            const int padding = 4;
            return Rect.MinMaxRect(Mathf.Max(0, left - padding), Mathf.Max(0, bottom - padding),
                Mathf.Min(texture.width, right + padding + 1), Mathf.Min(texture.height, top + padding + 1));
        }
        public enum AnimalOutfitStyle { BandanaBosque, ColeteFloral, CoroaFlores, LacoFesta }

        private static Sprite cachedLongHair;
        private static readonly HashSet<string> missingHairSprites = new HashSet<string>();

        internal static Sprite GetMountedHair(string itemId)
        {
            string path = itemId == "char_rabo_cavalo"
                ? "Floresta/girl_ponytail_hair" : "Floresta/Figurino/girl_hair_long";
            if (wardrobeSprites.TryGetValue(path, out Sprite cached)) return cached;

            Sprite sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                if (missingHairSprites.Add(path))
                    Debug.LogWarning($"[Figurino] {itemId}: sprite ausente ou não importado como Sprite em Resources/{path}.png.");
                return null;
            }

            wardrobeSprites.Add(path, sprite);
            return sprite;
        }
        private static Sprite cachedTiaraFlowers;
        private static Sprite cachedHandlebarStreamers;
        private static Sprite cachedWheelFlowerHub;
        private static readonly Dictionary<PuppyOutfitStyle, Sprite> puppyOutfitCache = new Dictionary<PuppyOutfitStyle, Sprite>();
        private static readonly Dictionary<AnimalOutfitStyle, Sprite> animalOutfitCache = new Dictionary<AnimalOutfitStyle, Sprite>();

        private static Texture2D CreateTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);
            return tex;
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color src)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height || src.a <= 0.001f) return;
            Color dst = tex.GetPixel(x, y);
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return;
            Color outC = new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
                outA);
            tex.SetPixel(x, y, outC);
        }

        private static void FillCircle(Texture2D tex, float cx, float cy, float r, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r - 1));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + r + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r - 1));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + r + 1));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d <= r)
                    {
                        float aa = Mathf.Clamp01(r - d + 0.5f);
                        BlendPixel(tex, x, y, new Color(c.r, c.g, c.b, c.a * aa));
                    }
                }
            }
        }

        private static void FillEllipse(Texture2D tex, float cx, float cy, float rx, float ry, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 1));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + rx + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 1));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + ry + 1));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x - cx) / Mathf.Max(1f, rx);
                    float ny = (y - cy) / Mathf.Max(1f, ry);
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d <= 1f)
                    {
                        float aa = Mathf.Clamp01((1f - d) * Mathf.Min(rx, ry) + 0.5f);
                        BlendPixel(tex, x, y, new Color(c.r, c.g, c.b, c.a * aa));
                    }
                }
            }
        }

        private static void DrawBezierRibbon(
            Texture2D tex,
            Vector2 p0, Vector2 p1, Vector2 p2,
            float rStart, float rEnd,
            Color outline, Color fill, Color highlight)
        {
            const int steps = 110;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                Vector2 pt = u * u * p0 + 2f * u * t * p1 + t * t * p2;
                float r = Mathf.Lerp(rStart, rEnd, t);
                FillCircle(tex, pt.x, pt.y, r + 2.6f, outline);
            }
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                Vector2 pt = u * u * p0 + 2f * u * t * p1 + t * t * p2;
                float r = Mathf.Lerp(rStart, rEnd, t);
                FillCircle(tex, pt.x, pt.y, r, fill);
            }
            for (int i = 4; i <= steps - 6; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                Vector2 pt = u * u * p0 + 2f * u * t * p1 + t * t * p2;
                float r = Mathf.Lerp(rStart, rEnd, t) * 0.42f;
                FillCircle(tex, pt.x, pt.y + r * 0.72f, r, highlight);
            }
        }

        private static void DrawLittleFlower(Texture2D tex, float cx, float cy, float petalDist, float petalR, Color outline, Color petalCol, Color centerCol)
        {
            for (int a = 0; a < 5; a++)
            {
                float ang = a * Mathf.PI * 2f / 5f - Mathf.PI * 0.5f;
                float px = cx + Mathf.Cos(ang) * petalDist;
                float py = cy + Mathf.Sin(ang) * petalDist;
                FillCircle(tex, px, py, petalR + 1.8f, outline);
            }
            for (int a = 0; a < 5; a++)
            {
                float ang = a * Mathf.PI * 2f / 5f - Mathf.PI * 0.5f;
                float px = cx + Mathf.Cos(ang) * petalDist;
                float py = cy + Mathf.Sin(ang) * petalDist;
                FillCircle(tex, px, py, petalR, petalCol);
            }
            FillCircle(tex, cx, cy, petalR * 0.85f, centerCol);
        }

        /// <summary>
        /// Cabelo bem comprido esvoaçando alto no vento (longe da roda traseira!) com brilho sedoso e flores delicadas.
        /// Pivot na raiz direita (0.90, 0.52) para encaixar atrás da nuca/capacete da ciclista.
        /// </summary>
        public static Sprite GetOrCreateHairSprite(HairStyle style)
        {
            if (style == HairStyle.RaboDeCavalo)
                return GetMountedHair("char_rabo_cavalo");

            if (cachedLongHair != null && cachedLongHair.texture != null) return cachedLongHair;

            Texture2D illustrated = Resources.Load<Texture2D>("Floresta/girl_long_hair");
            if (illustrated == null)
            {
                Sprite loaded = Resources.Load<Sprite>("Floresta/girl_long_hair");
                if (loaded != null && loaded.texture != null) illustrated = loaded.texture;
            }
            if (illustrated != null)
            {
                float ppu = illustrated.width / 1.62f;
                cachedLongHair = Sprite.Create(
                    illustrated,
                    new Rect(0, 0, illustrated.width, illustrated.height),
                    new Vector2(0.90f, 0.58f),
                    ppu,
                    0,
                    SpriteMeshType.FullRect);
                return cachedLongHair;
            }

            return null;
        }

        /// <summary>Tiara dourada delicada com trio de flores e folhinhas sobre a cabeça/capacete da menina.</summary>
        public static Sprite GetOrCreateTiaraFlowersSprite()
        {
            if (cachedTiaraFlowers != null) return cachedTiaraFlowers;

            int w = 160, h = 96;
            Texture2D tex = CreateTex(w, h);

            Color ink = new Color(0.26f, 0.14f, 0.08f, 0.90f);
            Color goldDark = new Color(0.84f, 0.58f, 0.14f, 1f);
            Color goldLight = new Color(1f, 0.88f, 0.36f, 1f);
            Color leafDark = new Color(0.24f, 0.54f, 0.20f, 1f);
            Color leafLight = new Color(0.46f, 0.78f, 0.28f, 1f);

            // Arco dourado da tiara encaixado no contorno do capacete
            DrawBezierRibbon(tex, new Vector2(22, 28), new Vector2(80, 68), new Vector2(138, 30), 4.2f, 4.2f, ink, goldDark, goldLight);

            // Folhinhas verdes emoldurando as flores
            FillEllipse(tex, 42, 48, 12, 5.5f, leafDark);
            FillEllipse(tex, 42, 49, 8, 3.2f, leafLight);
            FillEllipse(tex, 118, 48, 12, 5.5f, leafDark);
            FillEllipse(tex, 118, 49, 8, 3.2f, leafLight);
            FillEllipse(tex, 80, 64, 14, 6f, leafDark);
            FillEllipse(tex, 80, 65, 9, 3.5f, leafLight);

            // Pontinha central de tiara (coroa delicada com joia perolada)
            FillCircle(tex, 80, 74, 6.5f, ink);
            FillCircle(tex, 80, 74, 4.5f, goldLight);
            FillCircle(tex, 80, 75, 2.2f, Color.white);

            // Trio de flores coloridas na tiara
            DrawLittleFlower(tex, 54, 52, 7.5f, 5.6f, ink, new Color(1f, 0.50f, 0.72f, 1f), new Color(1f, 0.90f, 0.28f, 1f));
            DrawLittleFlower(tex, 80, 60, 8.8f, 6.4f, ink, new Color(1f, 0.86f, 0.30f, 1f), new Color(1f, 0.52f, 0.68f, 1f));
            DrawLittleFlower(tex, 106, 52, 7.5f, 5.6f, ink, new Color(0.76f, 0.58f, 0.98f, 1f), new Color(1f, 0.92f, 0.36f, 1f));

            tex.Apply();
            cachedTiaraFlowers = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.34f), 195f, 0, SpriteMeshType.FullRect);
            return cachedTiaraFlowers;
        }

        /// <summary>Fitas coloridas esvoaçantes presas ao guidão da bicicleta (streamers).</summary>
        public static Sprite GetOrCreateHandlebarStreamersSprite()
        {
            if (cachedHandlebarStreamers != null) return cachedHandlebarStreamers;

            int w = 132, h = 76;
            Texture2D tex = CreateTex(w, h);
            Color ink = new Color(0.28f, 0.14f, 0.12f, 0.80f);

            DrawBezierRibbon(tex, new Vector2(118, 42), new Vector2(68, 56), new Vector2(14, 48), 4.2f, 1.8f, ink, new Color(1f, 0.44f, 0.68f, 1f), new Color(1f, 0.76f, 0.86f, 1f));
            DrawBezierRibbon(tex, new Vector2(118, 38), new Vector2(64, 34), new Vector2(10, 30), 3.8f, 1.6f, ink, new Color(1f, 0.82f, 0.26f, 1f), new Color(1f, 0.96f, 0.68f, 1f));
            DrawBezierRibbon(tex, new Vector2(118, 34), new Vector2(72, 18), new Vector2(22, 16), 3.6f, 1.6f, ink, new Color(0.38f, 0.84f, 0.94f, 1f), new Color(0.78f, 0.97f, 1f, 1f));

            // Lacinho prendendo as fitas no guidão
            FillCircle(tex, 118, 38, 6.5f, ink);
            FillCircle(tex, 118, 38, 4.5f, new Color(1f, 0.56f, 0.76f, 1f));

            tex.Apply();
            cachedHandlebarStreamers = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.90f, 0.50f), 190f, 0, SpriteMeshType.FullRect);
            return cachedHandlebarStreamers;
        }

        /// <summary>Florzinha dourada decorativa para o cubo das rodas da bicicleta.</summary>
        public static Sprite GetOrCreateWheelFlowerHubSprite()
        {
            if (cachedWheelFlowerHub != null) return cachedWheelFlowerHub;
            int s = 48;
            Texture2D tex = CreateTex(s, s);
            Color ink = new Color(0.26f, 0.14f, 0.10f, 0.85f);
            DrawLittleFlower(tex, 24, 24, 9.5f, 6.5f, ink, new Color(1f, 0.62f, 0.80f, 1f), new Color(1f, 0.88f, 0.30f, 1f));
            tex.Apply();
            cachedWheelFlowerHub = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 210f, 0, SpriteMeshType.FullRect);
            return cachedWheelFlowerHub;
        }

        /// <summary>Roupinha personalizada sobre o peito/pescoço do cachorrinho na cesta.</summary>
        public static Sprite GetOrCreatePuppyOutfitSprite(PuppyOutfitStyle style)
        {
            if (style == PuppyOutfitStyle.Natural) return null;
            if (puppyOutfitCache.TryGetValue(style, out Sprite cached) && cached != null) return cached;

            int w = 96, h = 76;
            Texture2D tex = CreateTex(w, h);
            Color ink = new Color(0.24f, 0.12f, 0.08f, 0.90f);

            switch (style)
            {
                case PuppyOutfitStyle.Bandana:
                    // Bandana triangular vermelha charmosa com bolinhas brancas
                    DrawBezierRibbon(tex, new Vector2(18, 48), new Vector2(48, 36), new Vector2(78, 48), 5f, 5f, ink, new Color(0.88f, 0.22f, 0.28f, 1f), new Color(1f, 0.44f, 0.48f, 1f));
                    for (int y = 14; y <= 46; y++)
                    {
                        float t = (y - 14f) / 32f;
                        int half = Mathf.RoundToInt(t * 27f);
                        for (int x = 48 - half; x <= 48 + half; x++)
                        {
                            bool border = x <= 48 - half + 2 || x >= 48 + half - 2 || y <= 16;
                            BlendPixel(tex, x, y, border ? ink : new Color(0.92f, 0.24f, 0.30f, 1f));
                        }
                    }
                    FillCircle(tex, 48, 31, 3.2f, new Color(1f, 0.96f, 0.86f, 1f));
                    FillCircle(tex, 38, 38, 2.5f, new Color(1f, 0.96f, 0.86f, 1f));
                    FillCircle(tex, 58, 38, 2.5f, new Color(1f, 0.96f, 0.86f, 1f));
                    break;

                case PuppyOutfitStyle.Sueter:
                    // Suéter listrado rosa/creme/turquesa aconchegante com golinha
                    FillEllipse(tex, 48, 30, 30, 20, ink);
                    FillEllipse(tex, 48, 30, 27, 17, new Color(0.98f, 0.54f, 0.72f, 1f));
                    for (int y = 18; y <= 40; y += 7)
                    {
                        Color stripe = ((y / 7) % 2 == 0) ? new Color(1f, 0.95f, 0.84f, 1f) : new Color(0.46f, 0.84f, 0.88f, 1f);
                        for (int x = 22; x <= 74; x++)
                        {
                            float nx = (x - 48f) / 26f;
                            float ny = (y - 30f) / 16f;
                            if (nx * nx + ny * ny <= 0.92f)
                            {
                                BlendPixel(tex, x, y, stripe);
                                BlendPixel(tex, x, y + 1, stripe);
                            }
                        }
                    }
                    DrawBezierRibbon(tex, new Vector2(24, 46), new Vector2(48, 40), new Vector2(72, 46), 4.5f, 4.5f, ink, new Color(1f, 0.94f, 0.82f, 1f), Color.white);
                    break;

                case PuppyOutfitStyle.Capinha:
                    // Capinha real azul-royal com borda dourada e estrelinha no fecho
                    FillEllipse(tex, 48, 28, 32, 21, ink);
                    FillEllipse(tex, 48, 28, 29, 18, new Color(0.28f, 0.50f, 0.88f, 1f));
                    FillEllipse(tex, 48, 31, 22, 12, new Color(0.42f, 0.66f, 0.96f, 1f));
                    DrawBezierRibbon(tex, new Vector2(20, 44), new Vector2(48, 38), new Vector2(76, 44), 4.8f, 4.8f, ink, new Color(0.96f, 0.76f, 0.24f, 1f), new Color(1f, 0.94f, 0.60f, 1f));
                    FillCircle(tex, 48, 40, 6.2f, ink);
                    FillCircle(tex, 48, 40, 4.4f, new Color(1f, 0.86f, 0.28f, 1f));
                    break;

                case PuppyOutfitStyle.ColeiraFlor:
                default:
                    // Coleira turquesa com medalhinha de flor rosa/dourada
                    DrawBezierRibbon(tex, new Vector2(18, 46), new Vector2(48, 36), new Vector2(78, 46), 5.5f, 5.5f, ink, new Color(0.28f, 0.76f, 0.74f, 1f), new Color(0.62f, 0.94f, 0.90f, 1f));
                    DrawLittleFlower(tex, 48, 34, 7f, 5.2f, ink, new Color(1f, 0.52f, 0.74f, 1f), new Color(1f, 0.88f, 0.28f, 1f));
                    break;
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 190f, 0, SpriteMeshType.FullRect);
            puppyOutfitCache[style] = sp;
            return sp;
        }

        /// <summary>Roupinha/acessório personalizado fofo para os animais da floresta na cena.</summary>
        public static Sprite GetOrCreateAnimalOutfitSprite(AnimalOutfitStyle style)
        {
            if (animalOutfitCache.TryGetValue(style, out Sprite cached) && cached != null) return cached;

            int w = 96, h = 72;
            Texture2D tex = CreateTex(w, h);
            Color ink = new Color(0.24f, 0.13f, 0.08f, 0.88f);

            switch (style)
            {
                case AnimalOutfitStyle.BandanaBosque:
                    DrawBezierRibbon(tex, new Vector2(18, 44), new Vector2(48, 35), new Vector2(78, 44), 4.6f, 4.6f, ink, new Color(0.92f, 0.32f, 0.36f, 1f), new Color(1f, 0.56f, 0.58f, 1f));
                    for (int y = 14; y <= 42; y++)
                    {
                        float t = (y - 14f) / 28f;
                        int half = Mathf.RoundToInt(t * 24f);
                        for (int x = 48 - half; x <= 48 + half; x++)
                        {
                            bool border = x <= 48 - half + 2 || x >= 48 + half - 2 || y <= 16;
                            BlendPixel(tex, x, y, border ? ink : new Color(0.94f, 0.34f, 0.38f, 1f));
                        }
                    }
                    FillCircle(tex, 48, 28, 3f, new Color(1f, 0.94f, 0.72f, 1f));
                    break;

                case AnimalOutfitStyle.ColeteFloral:
                    FillEllipse(tex, 48, 32, 28, 17, ink);
                    FillEllipse(tex, 48, 32, 25, 14, new Color(0.42f, 0.72f, 0.56f, 1f));
                    FillEllipse(tex, 48, 34, 19, 10, new Color(0.56f, 0.84f, 0.68f, 1f));
                    DrawLittleFlower(tex, 38, 32, 4.5f, 3.2f, ink, new Color(1f, 0.64f, 0.78f, 1f), new Color(1f, 0.90f, 0.32f, 1f));
                    DrawLittleFlower(tex, 58, 32, 4.5f, 3.2f, ink, new Color(1f, 0.92f, 0.42f, 1f), new Color(1f, 0.56f, 0.70f, 1f));
                    break;

                case AnimalOutfitStyle.CoroaFlores:
                    DrawBezierRibbon(tex, new Vector2(18, 30), new Vector2(48, 44), new Vector2(78, 30), 3.6f, 3.6f, ink, new Color(0.28f, 0.58f, 0.24f, 1f), new Color(0.50f, 0.80f, 0.32f, 1f));
                    DrawLittleFlower(tex, 32, 36, 5.5f, 4.0f, ink, new Color(1f, 0.54f, 0.74f, 1f), new Color(1f, 0.90f, 0.30f, 1f));
                    DrawLittleFlower(tex, 48, 42, 6.2f, 4.4f, ink, new Color(1f, 0.88f, 0.34f, 1f), new Color(1f, 0.54f, 0.70f, 1f));
                    DrawLittleFlower(tex, 64, 36, 5.5f, 4.0f, ink, new Color(0.76f, 0.60f, 0.98f, 1f), new Color(1f, 0.92f, 0.36f, 1f));
                    break;

                case AnimalOutfitStyle.LacoFesta:
                default:
                    FillEllipse(tex, 34, 36, 15, 11, ink);
                    FillEllipse(tex, 34, 36, 12, 8.5f, new Color(0.98f, 0.48f, 0.70f, 1f));
                    FillEllipse(tex, 62, 36, 15, 11, ink);
                    FillEllipse(tex, 62, 36, 12, 8.5f, new Color(0.98f, 0.48f, 0.70f, 1f));
                    FillCircle(tex, 48, 36, 8f, ink);
                    FillCircle(tex, 48, 36, 5.8f, new Color(1f, 0.82f, 0.32f, 1f));
                    break;
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 175f, 0, SpriteMeshType.FullRect);
            animalOutfitCache[style] = sp;
            return sp;
        }
    }
}
