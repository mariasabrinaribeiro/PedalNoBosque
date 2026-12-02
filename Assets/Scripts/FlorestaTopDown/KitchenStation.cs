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

        public void Setup()
        {
            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            Texture2D tex = Resources.Load<Texture2D>("Floresta/barraca_cozinha");
            if (tex != null)
            {
                // 4.45u de altura proporcional: claramente maior que a ciclista (3.3u) e menor que as copas das árvores (~7u).
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.1396f), tex.height / 4.45f);
            }
            else
            {
                sr.sprite = ParkSpriteFactory.CreateKitchenStallSprite();
            }
            // Camada 2: assentada na borda da relva atrás da pista, nunca tangenciando a roda traseira da bicicleta
            sr.sortingOrder = WorldDepth.PropsBehindTrail;
            sr.color = new Color(1f, 0.98f, 0.94f, 1f);
            transform.localScale = Vector3.one;

            BiomePropsFactory.AddContactShadow(transform, new Vector3(0f, 0.02f, 0f), new Vector2(3.25f, 0.36f), WorldDepth.PropsBehindTrail - 1);

            CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 4.2f;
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
