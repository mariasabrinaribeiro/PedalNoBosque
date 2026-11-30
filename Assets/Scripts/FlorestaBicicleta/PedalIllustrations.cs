using System.Collections.Generic;
using UnityEngine;

namespace FlorestaBicicleta
{
    internal static class PedalIllustrations
    {
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        public static Sprite Load(string name, float worldHeight = 1f, float pivotY = 0.5f)
        {
            if (sprites.TryGetValue(name, out Sprite sprite)) return sprite;

            Texture2D art = Resources.Load<Texture2D>("PedalIllustrations/" + name);
            if (art == null) return null;

            sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height),
                new Vector2(0.5f, pivotY), art.height / worldHeight);
            sprites.Add(name, sprite);
            return sprite;
        }

        public static Sprite ForItem(CustomizationItemDef item)
        {
            switch (item.category)
            {
                case CustomizationCategory.Bicicletas: return Load("Bicycle");
                case CustomizationCategory.Cestas: return Load("Basket");
                case CustomizationCategory.Personagem: return Load("Outfit");
                case CustomizationCategory.Cachorrinho: return Load("ForestDog", 1.8f, 0.18f);
                case CustomizationCategory.Acessorios:
                    if (item.id == "acc_default") return null;
                    if (item.id == "acc_lanterna") return Load("Lantern");
                    if (item.id == "acc_capacete") return Load("Helmet");
                    return TrailCollectibleItem.GetOrCreateSprite(CollectibleKind.Flores);
                default: return null;
            }
        }
    }
}
