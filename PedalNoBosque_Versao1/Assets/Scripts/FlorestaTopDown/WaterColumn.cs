using UnityEngine;
using FlorestaBicicleta;

namespace FlorestaTopDown
{
    /// <summary>
    /// Coluna de água / bebedouro no parque para hidratar o cachorrinho da cesta.
    /// </summary>
    public class WaterColumn : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<WaterColumn> ActiveWaterColumns = new System.Collections.Generic.List<WaterColumn>(); private void OnEnable() { if (!ActiveWaterColumns.Contains(this)) ActiveWaterColumns.Add(this); } private void OnDisable() { ActiveWaterColumns.Remove(this); } public void Setup()
        {
            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            Texture2D tex = Resources.Load<Texture2D>("Floresta/coluna_agua");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                // Proporção harmonizada de bebedouro de parque (1.68u de altura, coerente com a ciclista e a barraca)
                sr.sprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.0758f),
                    tex.height / 1.68f,
                    0,
                    SpriteMeshType.FullRect);
            }
            else
            {
                sr.sprite = ParkSpriteFactory.CreateWaterColumnSprite();
            }
            sr.sortingOrder = WorldDepth.InteractiveStations;

            // Sombra de contato suave e proporcional diretamente sob a base de pedra do bebedouro
            BiomePropsFactory.AddContactShadow(transform, new Vector3(0.02f, 0.01f, 0f), new Vector2(0.96f, 0.20f), WorldDepth.InteractiveStations - 1);

            CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 2.0f;
        }
    }
}
