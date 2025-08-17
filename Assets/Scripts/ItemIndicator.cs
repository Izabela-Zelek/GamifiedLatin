using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
//Displays latin name of object the player is looking at
public class ItemIndicator : MonoBehaviour
{
    public Camera playerCamera;
    public float reach = 5f;
    public GameObject itemIndicator;
    public TMP_Text itemName;

    void Update()
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, reach))
        {
            LatinName latinNameComp = hit.collider.GetComponent<LatinName>();
            if (latinNameComp != null && !string.IsNullOrEmpty(latinNameComp.latinName))
            {
                itemIndicator.SetActive(true);
                itemName.text = latinNameComp.latinName;
            }
            else
            {
                itemIndicator.SetActive(false);
            }
        }
        else
        {
            itemIndicator.SetActive(false);
        }
    }
}
