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
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.1396f), tex.height / 3.65f);
            }
            else
            {
                sr.sprite = ParkSpriteFactory.CreateKitchenStallSprite();
            }
            // Camada 2 (Floresta de Fundo / Estruturas Recuadas): fica atrás da margem e nunca tangencia a roda traseira da bicicleta
            sr.sortingOrder = WorldDepth.PropsBehindTrail;
            sr.color = new Color(0.93f, 0.96f, 0.93f, 0.96f);
            transform.localScale = new Vector3(0.86f, 0.86f, 1f);

            BiomePropsFactory.AddContactShadow(transform, new Vector3(0f, 0.02f, 0f), new Vector2(2.60f, 0.30f), WorldDepth.PropsBehindTrail - 1);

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
