using UnityEngine;
using System.Collections.Generic;

//Converts trees from Terrain editor into interactable gameobjects
//Later converted to editor script due to gameobjects created in game not saving
public class TreeConverter : MonoBehaviour
{
    public Terrain terrain;

    [Tooltip("Keyword to filter tree prefab names (e.g., 'mushroom')")]
    public string filterKeyword = "mushroom";

    //Parent gameobject now
    [Tooltip("Parent name for converted trees")]
    public string parentObjectName = "Mushroom";

    void Start()
    {
        if (terrain == null)
        {
            Debug.LogError("Terrain not assigned.");
            return;
        }

        TerrainData terrainData = terrain.terrainData;
        Vector3 terrainPos = terrain.transform.position;
        TreePrototype[] prototypes = terrainData.treePrototypes;
        List<TreeInstance> remainingTrees = new List<TreeInstance>();

        GameObject mushroomParent = new GameObject(parentObjectName);

        foreach (TreeInstance treeInstance in terrainData.treeInstances)
        {
            int prototypeIndex = treeInstance.prototypeIndex;
            GameObject prefab = prototypes[prototypeIndex].prefab;
            string prefabName = prefab.name.ToLower();

            if (prefabName.Contains(filterKeyword.ToLower()))
            {
                //Converts to world position
                Vector3 worldPos = Vector3.Scale(treeInstance.position, terrainData.size) + terrainPos;

                //Instantiates tree at same location as Terrain tree
                GameObject tree = Instantiate(prefab, worldPos, Quaternion.identity);
                tree.transform.localScale = new Vector3(treeInstance.widthScale, treeInstance.heightScale, treeInstance.widthScale);
                tree.name = prefab.name;
                tree.transform.SetParent(mushroomParent.transform);
            }
            else
            {
                //All other terrain objects remain in terrain
                remainingTrees.Add(treeInstance);
            }
        }

        //Removes converted trees from terrain
        terrainData.treeInstances = remainingTrees.ToArray();

        Debug.Log("Trees converted and removed from terrain.");
    }
}
