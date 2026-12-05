using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class KopiRecipe
{
    public string drinkId;
    public string displayName;
    public int kopiNeeded;
    public int sugarNeeded;
    public int milkNeeded;

    public KopiRecipe(string id, string name, int kopi, int sugar, int milk)
    {
        drinkId = id;
        displayName = name;
        kopiNeeded = kopi;
        sugarNeeded = sugar;
        milkNeeded = milk;
    }
}

public class RecipeManager : MonoBehaviour
{
    public List<KopiRecipe> allRecipes = new List<KopiRecipe>();

        void Awake()
        {
            allRecipes = new List<KopiRecipe>
            {
                // 3 Core Base Drinks
                new KopiRecipe("kopi_o", "Kopi O", 1, 2, 0),
                new KopiRecipe("kopi_c", "Kopi C", 1, 2, 1),
                new KopiRecipe("kopi",   "Kopi",   1, 2, 2)

                // other Kopi reicpes 
                // new KopiRecipe("kopi_o_siew_dai", "Kopi O Siew Dai", 1, 1, 0),
                // new KopiRecipe("kopi_o_kosong",   "Kopi O Kosong",   1, 0, 0),
                // new KopiRecipe("kopi_c_siew_dai", "Kopi C Siew Dai", 1, 1, 1),
                // new KopiRecipe("kopi_c_kosong",   "Kopi C Kosong",   1, 0, 1),
                // new KopiRecipe("kopi_siew_dai",   "Kopi Siew Dai",   1, 1, 2),
                // new KopiRecipe("kopi_kosong",     "Kopi Kosong",     1, 0, 2)
            };
        }

    public KopiRecipe GetRandomRecipe(List<string> collectedIds)
    {
        List<KopiRecipe> uncollected = allRecipes.FindAll(r => !collectedIds.Contains(r.drinkId));
        List<KopiRecipe> pool = uncollected.Count > 0 ? uncollected : allRecipes;
        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }
}
