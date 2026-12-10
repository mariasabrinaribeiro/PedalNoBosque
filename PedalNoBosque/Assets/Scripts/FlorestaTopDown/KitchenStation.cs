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

            // Faixa sutil de sombra/textura sob a borda do toldo da barraca
            GameObject trimObj = new GameObject("ToldoDetalhe");
            trimObj.transform.SetParent(transform, false);
            trimObj.transform.localPosition = new Vector3(0f, 2.22f * stallScaleRatio, 0f);
            trimObj.transform.localScale = Vector3.one * stallScaleRatio;
            SpriteRenderer trimSr = trimObj.AddComponent<SpriteRenderer>();
            trimSr.sprite = BiomePropsFactory.CreateStallAwningDetailSprite();
            trimSr.sortingOrder = detailOrder;

            // Variedade extra de frutas, legumes e doces expostos sobre o balcão da barraca
            (FoodType kind, Vector3 pos, float scale)[] displayItems =
            {
                (FoodType.Maca,             new Vector3(-0.92f * stallScaleRatio, 1.12f * stallScaleRatio, 0f), 0.24f * stallScaleRatio),
                (FoodType.Cenoura,          new Vector3(-0.56f * stallScaleRatio, 1.10f * stallScaleRatio, 0f), 0.25f * stallScaleRatio),
                (FoodType.FrutasSilvestres, new Vector3(-0.18f * stallScaleRatio, 1.11f * stallScaleRatio, 0f), 0.23f * stallScaleRatio),
                (FoodType.Mel,              new Vector3( 0.22f * stallScaleRatio, 1.13f * stallScaleRatio, 0f), 0.24f * stallScaleRatio),
                (FoodType.Pao,              new Vector3( 0.60f * stallScaleRatio, 1.11f * stallScaleRatio, 0f), 0.24f * stallScaleRatio),
                (FoodType.Doces,            new Vector3( 0.94f * stallScaleRatio, 1.12f * stallScaleRatio, 0f), 0.23f * stallScaleRatio)
            };

            for (int i = 0; i < displayItems.Length; i++)
            {
                Sprite itemSp = ParkSpriteFactory.CreateFoodSprite(displayItems[i].kind);
                if (itemSp == null) continue;
                GameObject itemObj = new GameObject($"ItemBalcao_{displayItems[i].kind}");
                itemObj.transform.SetParent(transform, false);
                itemObj.transform.localPosition = displayItems[i].pos;
                itemObj.transform.localScale = Vector3.one * displayItems[i].scale;
                SpriteRenderer isr = itemObj.AddComponent<SpriteRenderer>();
                isr.sprite = itemSp;
                isr.sortingOrder = detailOrder;
            }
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
