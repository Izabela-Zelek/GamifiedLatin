using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
//Converted TreeConverter.cs into an Editor script to allow it to run without starting the game.
public class TreeConverterEditor : EditorWindow
{
    Terrain terrain;
    string filterKeyword = "tree";
    string parentObjectName = "Trees";

    [MenuItem("Tools/Convert Terrain Trees To GameObjects")]
    public static void ShowWindow()
    {
        GetWindow<TreeConverterEditor>("Tree Converter");
    }

    void OnGUI()
    {
        terrain = EditorGUILayout.ObjectField("Terrain", terrain, typeof(Terrain), true) as Terrain;
        filterKeyword = EditorGUILayout.TextField("Filter Keyword", filterKeyword);
        parentObjectName = EditorGUILayout.TextField("Parent Object Name", parentObjectName);

        if (GUILayout.Button("Convert Trees"))
        {
            if (terrain == null)
            {
                Debug.LogError("Please assign a Terrain.");
                return;
            }
            ConvertTrees();
        }
    }

    void ConvertTrees()
    {
        TerrainData terrainData = terrain.terrainData;
        Vector3 terrainPos = terrain.transform.position;
        TreePrototype[] prototypes = terrainData.treePrototypes;
        List<TreeInstance> remainingTrees = new List<TreeInstance>();

        GameObject mushroomParent = new GameObject(parentObjectName);

        Undo.RegisterCreatedObjectUndo(mushroomParent, "Create Parent Object");

        foreach (TreeInstance treeInstance in terrainData.treeInstances)
        {
            int prototypeIndex = treeInstance.prototypeIndex;
            GameObject prefab = prototypes[prototypeIndex].prefab;

            if (prefab == null)
            {
                Debug.LogWarning("Prefab is null for a tree prototype.");
                remainingTrees.Add(treeInstance);
                continue;
            }

            string prefabName = prefab.name.ToLower();

            if (prefabName.Contains(filterKeyword.ToLower()))
            {
                Vector3 worldPos = Vector3.Scale(treeInstance.position, terrainData.size) + terrainPos;

                GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(tree, "Instantiate Tree Prefab");
                tree.transform.position = worldPos;
                tree.transform.localScale = new Vector3(treeInstance.widthScale, treeInstance.heightScale, treeInstance.widthScale);
                tree.name = prefab.name;
                tree.transform.SetParent(mushroomParent.transform);
            }
            else
            {
                remainingTrees.Add(treeInstance);
            }
        }

        terrainData.treeInstances = remainingTrees.ToArray();
        EditorUtility.SetDirty(terrainData);
        EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);

        Debug.Log($"Converted trees and removed {terrainData.treeInstances.Length} trees from terrain.");
    }
}
