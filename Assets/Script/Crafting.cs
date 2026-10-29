using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Recipe
{
    public GameObject part1;
    public GameObject part2;
    public GameObject part3;
    public GameObject resultPrefab;
    public bool isTower;
}

public class Crafting : MonoBehaviour
{
    public WorkSlot slot1; // Slot -> WorkSlot으로 변경
    public WorkSlot slot2; // Slot -> WorkSlot으로 변경
    public WorkSlot slot3; // Slot -> WorkSlot으로 변경
    public Recipe[] recipes;
    public Transform spawnPoint;
    public Transform[] towerPoint;

    public int invenCount = 0;

    public void Craft()
    {
        List<GameObject> currentIngredients = new List<GameObject>();
        if (slot1.currentObject != null) currentIngredients.Add(slot1.currentObject);
        if (slot2.currentObject != null) currentIngredients.Add(slot2.currentObject);
        if (slot3.currentObject != null) currentIngredients.Add(slot3.currentObject);

        if (currentIngredients.Count == 0)
        {
            Debug.Log("재료가 부족합니다!");
            return;
        }

        bool crafted = false;

        for (int i = 0; i < recipes.Length; i++)
        {
            List<GameObject> recipeParts = new List<GameObject>();
            if (recipes[i].part1 != null) recipeParts.Add(recipes[i].part1);
            if (recipes[i].part2 != null) recipeParts.Add(recipes[i].part2);
            if (recipes[i].part3 != null) recipeParts.Add(recipes[i].part3);

            if (currentIngredients.Count != recipeParts.Count) continue;

            if (IsMatcheIngredients(currentIngredients, recipeParts))
            {
                if (recipes[i].isTower)
                {
                    if (invenCount < towerPoint.Length)
                    {
                        Instantiate(recipes[i].resultPrefab, towerPoint[invenCount].position, Quaternion.identity);
                        invenCount++;
                    }
                    else
                    {
                        Debug.LogWarning("더 이상 타워를 설치할 공간이 없습니다!");
                        return;
                    }
                }
                else
                {
                    Instantiate(recipes[i].resultPrefab, spawnPoint.position, Quaternion.identity);
                }

                if (slot1.currentObject != null) { Destroy(slot1.currentObject); slot1.currentObject = null; }
                if (slot2.currentObject != null) { Destroy(slot2.currentObject); slot2.currentObject = null; }
                if (slot3.currentObject != null) { Destroy(slot3.currentObject); slot3.currentObject = null; }

                crafted = true;
                break;
            }
        }

        if (!crafted)
        {
            Debug.Log("일치하는 조합법이 없습니다!");
        }
    }

    private bool IsMatcheIngredients(List<GameObject> current, List<GameObject> required)
    {
        List<string> currentNames = new List<string>();
        foreach (var obj in current) currentNames.Add(obj.name.Replace("(Clone)", "").Trim());

        List<string> requiredNames = new List<string>();
        foreach (var obj in required) requiredNames.Add(obj.name.Replace("(Clone)", "").Trim());

        foreach (string name in requiredNames)
        {
            if (currentNames.Contains(name))
            {
                currentNames.Remove(name);
            }
            else
            {
                return false;
            }
        }

        return currentNames.Count == 0;
    }
}