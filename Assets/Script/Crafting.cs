using UnityEngine;

[System.Serializable]
public class Recipe{
    public GameObject part1;
    public GameObject part2;
    public GameObject part3;
    public GameObject resultPrefab;
    public bool isTower;
}
public class Crafting : MonoBehaviour
{
    public Slot slot1;
    public Slot slot2;
    public Slot slot3;
    public Recipe[] recipes;
    public Transform spawnPoint;
    public Transform[] towerPoint;

    public int invenCount = 0;
    public void Craft()
    {
        if (slot1 == null || slot2 == null || slot3 == null || recipes == null) return;
        GameObject item1 = slot1.currentObject;
        GameObject item2 = slot2.currentObject;
        GameObject item3 = slot3.currentObject;
        if (item1 == null || item2 == null || item3 == null) return;

        foreach (Recipe recipe in recipes)
        {
            if (recipe == null || recipe.part1 == null || recipe.part2 == null ||
                recipe.part3 == null || recipe.resultPrefab == null) continue;

            if (!Matches(item1, recipe.part1) || !Matches(item2, recipe.part2) ||
                !Matches(item3, recipe.part3)) continue;

            Vector3 position;
            if (recipe.isTower)
            {
                if (towerPoint == null || invenCount < 0 || invenCount >= towerPoint.Length || towerPoint[invenCount] == null)
                    return;
                position = towerPoint[invenCount].position;
            }
            else
            {
                if (spawnPoint == null) return;
                position = spawnPoint.position;
            }

            GameObject crafted = Instantiate(recipe.resultPrefab, position, Quaternion.identity);
            if (crafted == null) return;
            if (recipe.isTower) invenCount++;

            slot1.currentObject = null;
            slot2.currentObject = null;
            slot3.currentObject = null;
            Destroy(item1);
            Destroy(item2);
            Destroy(item3);
            return;
        }
    }

    private static bool Matches(GameObject item, GameObject ingredient)
    {
        string itemName = item.name.Replace("(Clone)", "").Trim();
        return itemName.Contains(ingredient.name);
    }
}
