using UnityEngine;
using FlorestaBicicleta;

namespace FlorestaTopDown
{
    /// <summary>
    /// Barraca / Cozinha do Parque onde a menina pega lanches prontos
    /// (Refrigerante, Suco, Coxinha, Doces, Pipoca) e prepara Sanduíche e Hot Dog!
    /// </summary>
    public class KitchenStation : MonoBehaviour
    {
        public bool playerInside { get; private set; } = false;

        private static Sprite cachedKioskSprite;

        public void Setup()
        {
            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            if (cachedKioskSprite == null)
            {
                Texture2D tex = Resources.Load<Texture2D>("Floresta/barraca_cozinha");
                if (tex != null)
                {
                    Texture2D kioskTex = FlorestaSpriteFactory.GetReadableTextureCopy(tex);
                    if (kioskTex != null && kioskTex.isReadable)
                    {
                        // Adapta as faixas rosas do toldo para verde-musgo e creme, transformando a barraca em quiosque do bosque
                        Color[] px = kioskTex.GetPixels();
                        int kw = kioskTex.width;
                        int kh = kioskTex.height;
                        int minY = Mathf.RoundToInt(kh * 0.50f);
                        int maxY = Mathf.RoundToInt(kh * 0.74f);
                        for (int y = minY; y < maxY; y++)
                        {
                            int row = y * kw;
                            for (int x = 0; x < kw; x++)
                            {
                                Color c = px[row + x];
                                if (c.a > 0.2f && c.r > c.g * 1.22f && c.r > c.b * 1.15f)
                                {
                                    float shade = Mathf.Clamp01((c.r + c.g + c.b) / (3f * 0.72f));
                                    Color moss = Color.Lerp(
                                        new Color(0.24f, 0.37f, 0.18f, c.a),
                                        new Color(0.42f, 0.57f, 0.29f, c.a),
                                        shade);
                                    px[row + x] = moss;
                                }
                            }
                        }

                        // Suaviza o amarelo da frente do balcão tomando a madeira castanha suave do banco (banco_praca.png) como referência
                        int frontMinY = Mathf.RoundToInt(kh * 0.15f);
                        int frontMaxY = Mathf.RoundToInt(kh * 0.335f);
                        int frontMinX = Mathf.RoundToInt(kw * 0.27f);
                        int frontMaxX = Mathf.RoundToInt(kw * 0.73f);
                        for (int y = frontMinY; y < frontMaxY; y++)
                        {
                            float vy = Mathf.SmoothStep(0f, 1f, Mathf.Min(y - frontMinY, frontMaxY - 1 - y) / 10f);
                            int row = y * kw;
                            for (int x = frontMinX; x < frontMaxX; x++)
                            {
                                float vx = Mathf.SmoothStep(0f, 1f, Mathf.Min(x - frontMinX, frontMaxX - 1 - x) / 14f);
                                float mask = vy * vx;
                                if (mask <= 0.01f) continue;

                                Color c = px[row + x];
                                if (c.a > 0.2f && c.r > 0.36f && c.r > c.b * 1.32f && c.g > c.b * 1.14f)
                                {
                                    Color benchWood = new Color(
                                        c.r * 0.94f,
                                        c.g * 0.85f,
                                        Mathf.Min(1f, c.b * 1.10f + 0.025f),
                                        c.a);
                                    px[row + x] = Color.Lerp(c, benchWood, 0.65f * mask);
                                }
                            }
                        }
                        kioskTex.SetPixels(px);
                        kioskTex.Apply();
                        kioskTex.filterMode = FilterMode.Bilinear;
                        kioskTex.wrapMode = TextureWrapMode.Clamp;
                        tex = kioskTex;
                    }
                    cachedKioskSprite = Sprite.Create(
                        tex,
                        new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.1396f),
                        tex.height / 3.36f,
                        0,
                        SpriteMeshType.FullRect);
                }
                else
                {
                    cachedKioskSprite = ParkSpriteFactory.CreateKitchenStallSprite();
                }
            }
            sr.sprite = cachedKioskSprite;
            // Camada de mobiliário/estrutura de margem: sempre atrás de animais (6) e da bicicleta (10)
            sr.sortingOrder = WorldDepth.BenchAndFurniture;

            BiomePropsFactory.AddContactShadow(
                transform,
                new Vector3(0f, -0.02f, 0f),
                new Vector2(3.10f, 0.40f),
                WorldDepth.PropsBehindTrail);
            AddMarketStallDetails();

            CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 3.2f;
        }

        private void AddMarketStallDetails()
        {
            const float stallScaleRatio = 3.36f / 3.82f;
            int detailOrder = WorldDepth.BenchAndFurniture + 1;

            // Travessa de madeira fina entre o telhado e o toldo verde-musgo/creme para deixar o encaixe claro
            GameObject trimObj = new GameObject("TravessaMadeiraFina");
            trimObj.transform.SetParent(transform, false);
            trimObj.transform.localPosition = new Vector3(0f, 2.25f * stallScaleRatio, -0.005f);
            trimObj.transform.localScale = Vector3.one * stallScaleRatio;
            SpriteRenderer trimSr = trimObj.AddComponent<SpriteRenderer>();
            trimSr.sprite = GetOrCreateWoodenCrossbeamSprite();
            trimSr.sortingOrder = detailOrder;

            // Pequena placa de madeira identificando a "Cozinha do Bosque"
            GameObject signObj = new GameObject("PlacaCozinha");
            signObj.transform.SetParent(transform, false);
            signObj.transform.localPosition = new Vector3(0f, 2.74f * stallScaleRatio, -0.01f);
            signObj.transform.localScale = Vector3.one * stallScaleRatio;
            SpriteRenderer signSr = signObj.AddComponent<SpriteRenderer>();
            signSr.sprite = GetOrCreateWoodenSignSprite();
            signSr.sortingOrder = detailOrder;

            GameObject signTextObj = new GameObject("PlacaCozinhaTexto");
            signTextObj.transform.SetParent(signObj.transform, false);
            signTextObj.transform.localPosition = new Vector3(0f, 0.01f, -0.01f);
            TMPro.TextMeshPro signTmp = signTextObj.AddComponent<TMPro.TextMeshPro>();
            signTmp.rectTransform.sizeDelta = new Vector2(2.1f, 0.42f);
            signTmp.text = "Cozinha do Bosque";
            signTmp.fontSize = 1.65f;
            signTmp.fontStyle = TMPro.FontStyles.Bold;
            signTmp.alignment = TMPro.TextAlignmentOptions.Center;
            signTmp.color = new Color32(255, 246, 220, 255);
            signTmp.outlineWidth = 0.16f;
            signTmp.outlineColor = new Color32(58, 34, 16, 255);
            signTmp.enableWordWrapping = false;
            signTmp.sortingOrder = detailOrder + 1;
            // Os 3 grupos de alimentos ilustrados da própria arte (potes, sucos e sanduíches) permanecem apoiados na madeira,
            // sem medalhões/balões redondos extras sobre o balcão para reservar os balões apenas aos pedidos dos animais.
        }

        private static Sprite cachedWoodenCrossbeamSprite;

        private static Sprite GetOrCreateWoodenCrossbeamSprite()
        {
            if (cachedWoodenCrossbeamSprite != null) return cachedWoodenCrossbeamSprite;
            const int w = 232;
            const int h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * h];
            Color ink = new Color(0.24f, 0.13f, 0.07f, 0.98f);
            Color woodDark = new Color(0.45f, 0.27f, 0.14f, 0.98f);
            Color woodMid = new Color(0.62f, 0.40f, 0.22f, 0.98f);
            Color woodLight = new Color(0.75f, 0.52f, 0.30f, 0.98f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (y < 2 || y >= h - 2 || x < 2 || x >= w - 2)
                    {
                        px[y * w + x] = ink;
                        continue;
                    }
                    float grain = Mathf.Sin(y * 0.8f + Mathf.Sin(x * 0.07f) * 1.2f) * 0.5f + 0.5f;
                    Color c = Color.Lerp(woodDark, woodMid, (y / (float)(h - 1)) * 0.6f + grain * 0.4f);
                    if (y >= h - 4) c = Color.Lerp(c, woodLight, 0.45f);
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            cachedWoodenCrossbeamSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 96f);
            return cachedWoodenCrossbeamSprite;
        }

        private static Sprite cachedWoodenSignSprite;

        private static Sprite GetOrCreateWoodenSignSprite()
        {
            if (cachedWoodenSignSprite != null) return cachedWoodenSignSprite;
            const int w = 160;
            const int h = 38;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * h];
            Color ink = new Color(0.24f, 0.13f, 0.07f, 0.98f);
            Color woodDark = new Color(0.46f, 0.27f, 0.14f, 0.98f);
            Color woodMid = new Color(0.62f, 0.39f, 0.21f, 0.98f);
            Color woodLight = new Color(0.74f, 0.50f, 0.28f, 0.98f);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    bool border = (x < 3 || x >= w - 3 || y < 3 || y >= h - 3);
                    if (border)
                    {
                        px[y * w + x] = ink;
                        continue;
                    }
                    float grain = Mathf.Sin(y * 0.65f + Mathf.Sin(x * 0.08f) * 1.4f) * 0.5f + 0.5f;
                    Color baseCol = Color.Lerp(woodDark, woodMid, v * 0.65f + grain * 0.35f);
                    if (y >= h - 6) baseCol = Color.Lerp(baseCol, woodLight, 0.45f);
                    px[y * w + x] = baseCol;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            cachedWoodenSignSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 82f);
            return cachedWoodenSignSprite;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<TopDownBikeController>() != null)
                playerInside = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<TopDownBikeController>() != null)
                playerInside = false;
        }
    }
}
