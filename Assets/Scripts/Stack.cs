using UnityEngine;
using System.Collections.Generic;

public class Stack : MonoBehaviour
{
    public List<GameObject> StackElements = new List<GameObject>();
    public Material safeMaterial;
    public Material dangerMaterial;

    public bool IsFinish { get; private set; }

    // Danger slices per difficulty tier: {min, max} (both inclusive). Each tier is harder than the last.
    static readonly int[,] DangerRange = { { 1, 1 }, { 1, 2 }, { 2, 2 }, { 2, 3 }, { 2, 4 } };

    // Reusable list, so building a stack allocates nothing.
    static readonly List<int> dangerIndices = new List<int>();

    public void generateRandomStack(bool isfirststack = false, int difficulty = 0)
    {
        IsFinish = false;
        // A recycled stack may have a slice hidden from its last use, so show them all again.
        // sharedMaterial avoids creating a new material copy for every slice of every stack.
        foreach (var element in StackElements)
        {
            element.SetActive(true);
            element.GetComponent<Renderer>().sharedMaterial = safeMaterial;
            element.tag = "Safe";
        }

        if (isfirststack)
        {
            StackElements[2].SetActive(false);
            return;
        }

        int tier = Mathf.Clamp(difficulty, 0, DangerRange.GetLength(0) - 1);
        int dangerCount = Random.Range(DangerRange[tier, 0], DangerRange[tier, 1] + 1);

        int emptyIndex = Random.Range(0, StackElements.Count);
        dangerIndices.Clear();
        while (dangerIndices.Count < dangerCount)
        {
            int i = Random.Range(0, StackElements.Count);
            if (i != emptyIndex && !dangerIndices.Contains(i)) dangerIndices.Add(i);
        }

        StackElements[emptyIndex].SetActive(false);
        foreach (var i in dangerIndices)
        {
            StackElements[i].GetComponent<Renderer>().sharedMaterial = dangerMaterial;
            StackElements[i].tag = "Danger";
        }
    }

    // The last platform of a level: a full ring with no gap and no danger.
    public void SetupFinish(Material finishMaterial)
    {
        IsFinish = true;
        foreach (var element in StackElements)
        {
            element.SetActive(true);
            element.GetComponent<Renderer>().sharedMaterial = finishMaterial;
            element.tag = "Finish";
        }
    }
}
