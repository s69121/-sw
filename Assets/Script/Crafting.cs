using Unity.Mathematics;
using UnityEditor.Experimental.GraphView;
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
        for(int i = 0; i < recipes.Length; i++){
            if (slot1.currentObject == null || slot2.currentObject == null) continue;

            if (slot1.currentObject.name.Contains(recipes[i].part1.name) && slot2.currentObject.name.Contains(recipes[i].part2.name) && slot3.currentObject.name.Contains(recipes[i].part3.name)) {

                if (recipes[i].isTower && invenCount < towerPoint.Length) Instantiate(recipes[i].resultPrefab, towerPoint[invenCount++].position, Quaternion.identity);

                else Instantiate(recipes[i].resultPrefab, spawnPoint.position, Quaternion.identity);

                Destroy(slot1.currentObject);
                Destroy(slot2.currentObject);
                Destroy(slot3.currentObject);

                slot1.currentObject = null;
                slot2.currentObject = null;
                slot3.currentObject = null;


                break;
            }
        }

    }
}
