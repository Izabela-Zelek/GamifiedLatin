using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Defines item available to be kept in inventory
[CreateAssetMenu(fileName ="Item", menuName = "Scriptable Objects/Item")]
public class ItemData : ScriptableObject
{
    [Header("Properties")]
    public float cooldown;
    public itemType item_type;
    public Sprite item_sprite;
}

public enum itemType { Axe, Dog, Spear, Sword, BrownShroom, RedShroom, PurpleShroom, Wood, WhiteFlower};