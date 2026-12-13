using System;
using System.Collections.Generic;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Serviço desacoplado de receitas e estoque da Cozinha do Bosque (P3.1).
    /// Centraliza ingredientes necessários, validação e consumo atômico de estoque.
    /// </summary>
    public static class KitchenRecipeService
    {
        public static readonly FoodType[] BasicStockFoods =
        {
            FoodType.Nozes, FoodType.Cenoura, FoodType.Maca, FoodType.Mel, FoodType.Sementes, FoodType.FrutasSilvestres,
            FoodType.Pao, FoodType.Suco, FoodType.Pipoca, FoodType.Coxinha, FoodType.Doces, FoodType.Refrigerante
        };

        public static FoodType[] GetIngredients(FoodType recipe)
        {
            switch (recipe)
            {
                case FoodType.Sanduiche:          return new[] { FoodType.Pao, FoodType.Maca, FoodType.Mel };
                case FoodType.SaladaFrutasBosque: return new[] { FoodType.Maca, FoodType.Cenoura, FoodType.Sementes, FoodType.Mel };
                case FoodType.CestaDaLua:         return new[] { FoodType.Nozes, FoodType.Maca, FoodType.Sementes, FoodType.Mel };
                case FoodType.TortinhaDeMaca:     return new[] { FoodType.Maca, FoodType.Mel };
                case FoodType.GeleiaSilvestre:    return new[] { FoodType.FrutasSilvestres, FoodType.Mel };
                default:                          return Array.Empty<FoodType>();
            }
        }

        public static bool HasIngredients(FoodType recipe, Func<FoodType, int> getStock)
        {
            if (getStock == null) return false;
            FoodType[] ingredients = GetIngredients(recipe);
            if (ingredients.Length == 0) return true;

            var needed = new Dictionary<FoodType, int>();
            for (int i = 0; i < ingredients.Length; i++)
            {
                if (!needed.ContainsKey(ingredients[i])) needed[ingredients[i]] = 0;
                needed[ingredients[i]]++;
            }

            foreach (var item in needed)
                if (getStock(item.Key) < item.Value) return false;

            return true;
        }

        public static bool TryConsumeIngredients(FoodType recipe, Func<FoodType, int> getStock, Action<FoodType, int> changeStock)
        {
            if (changeStock == null || !HasIngredients(recipe, getStock)) return false;
            FoodType[] ingredients = GetIngredients(recipe);
            for (int i = 0; i < ingredients.Length; i++)
                changeStock(ingredients[i], -1);
            return true;
        }

        public static string GetMissingIngredientsMessage(FoodType recipe, Func<FoodType, int> getStock)
        {
            var missing = new List<string>();
            FoodType[] ingredients = GetIngredients(recipe);
            for (int i = 0; i < ingredients.Length; i++)
            {
                if (getStock == null || getStock(ingredients[i]) <= 0)
                    missing.Add(FoodInfo.GetDisplayName(ingredients[i]));
            }
            return missing.Count == 0
                ? "O estoque da cozinha precisa ter os ingredientes e a cesta precisa de um espaço para o prato."
                : "Faltam no estoque da cozinha: " + string.Join(", ", missing) + ".";
        }
    }
}
