using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Defines a pickable item and sets it to inactive when its picked up
public class ItemPickup : MonoBehaviour, IPickable
{
    public ItemData itemScriptableObject;

    public void PickItem()
    {
        gameObject.SetActive(false);
    }
}
