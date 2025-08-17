using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
//Defines mission structure
[System.Serializable]
public class Mission
{
    public string missionName;
    public string description;
    public itemType requiredItem;
    public string latinItem;
    public int targetCount;
    public int currentCount;
    public bool isCompleted = false;
    public bool isStarted = false;
}
//Handles player inventory and player interactions
//Following inventory tutorial - https://www.youtube.com/watch?v=HGol5qhqjOE and https://www.youtube.com/watch?v=Josw0x2geuQ
public class PlayerControls : MonoBehaviour
{
    [Header("General")]

    public List<itemType> inventoryList;
    public List<int> itemCount;
    public int selectedItem;
    public float playerReach;

    [Space(20)]
    [Header("Keys")]
    [SerializeField] KeyCode throwItemKey;
    [SerializeField] KeyCode pickUpItemKey;
    [SerializeField] KeyCode UICloseKey;

    [Space(20)]
    [Header("Item gameobjects")]
    [SerializeField] GameObject axe_item;
    [SerializeField] GameObject dog_item;
    [SerializeField] GameObject spear_item;
    [SerializeField] GameObject sword_item;
    [SerializeField] GameObject redShroom_item;
    [SerializeField] GameObject brownShroom_item;
    [SerializeField] GameObject purpleShroom_item;
    [SerializeField] GameObject wood_item;
    [SerializeField] GameObject whiteFlower_item;

    [SerializeField] Camera cam;
    [SerializeField] GameObject pickup_gameobject;

    [Space(20)]
    [Header("UI")]
    [SerializeField] Image[] inventorySlotImage = new Image[9];
    [SerializeField] Image[] backgroundSlotImage = new Image[9];
    [SerializeField] TMP_Text[] itemCountText = new TMP_Text[9];
    [SerializeField] Sprite emptySlotSprite;
    [SerializeField] TMP_Text heldItem;

    private Dictionary<itemType, GameObject> itemSetActive = new Dictionary<itemType, GameObject>() { };

    [Space(20)]
    [Header("Chatbox Controls")]
    [SerializeField] GameObject chatboxUI;
    [SerializeField] TMP_Text npcName;

    [Space(20)]
    [Header("Hotbar Controls")]
    [SerializeField] GameObject hotbarUI;
    [SerializeField] GameObject itemUI;
    [SerializeField] GameObject hotbarText;

    [Space(20)]
    [Header("Axe Controls")]
    [SerializeField] float swingAngle = 45f;
    [SerializeField] float swingDuration = 0.3f;
    public bool isSwinging = false;

    [Space(20)]
    [Header("Spear Controls")]
    [SerializeField] float stabDistance = 0.5f;    
    [SerializeField] float stabDuration = 0.3f;
    [SerializeField] float stabAngle = 45f;

    [Space(20)]
    [Header("Sword Controls")]
    [SerializeField] float slashAngle = 90f;
    [SerializeField] float slashDuration = 0.3f;

    [Header("Mission System")]
    public Mission currentMission = null;
    [SerializeField] TMP_Text missionUIText;
    [SerializeField] TMP_Text npcChatbox;

    private bool chatbox_Open = false;
    private int dialogueNr = 0;
    private NPCController npc;
    private int currentlyOnMission = 0;

    //Sets up player starting inventory
    void Start()
    {
        itemSetActive.Add(itemType.Axe, axe_item);
        itemSetActive.Add(itemType.Dog, dog_item);
        itemSetActive.Add(itemType.Spear, spear_item);
        itemSetActive.Add(itemType.Sword, sword_item);
        itemSetActive.Add(itemType.RedShroom, redShroom_item);
        itemSetActive.Add(itemType.BrownShroom, brownShroom_item);
        itemSetActive.Add(itemType.PurpleShroom, purpleShroom_item);
        itemSetActive.Add(itemType.Wood, wood_item);
        itemSetActive.Add(itemType.WhiteFlower, whiteFlower_item);

        NewItemSelect();

        foreach(TMP_Text text in itemCountText)
        {
            text.gameObject.SetActive(false);
        }
    }
    
    //Stops player movement when dictionary or chatbox is open
    //Handles player keyboard interactions
    void Update()
    {
        if (chatbox_Open)
        {
            if (currentMission.isStarted && npc.mission.missionNr == currentlyOnMission)
            {
                if (npc.mission.CheckDialogue() != -1 && !currentMission.isCompleted)
                {
                    dialogueNr = npc.mission.CheckDialogue();
                    npc.mission.ChangeDialogue();
                    npc.mission.completeAction(dialogueNr);
                    npcChatbox.text = npc.mission.startDialogue[dialogueNr];
                }
            }
            if (Input.GetKey(UICloseKey))
            {
                bool isSmallTalk = npc != null && (!npc.missionStarted || npc.mission.missionNr != currentlyOnMission);

                if (isSmallTalk || missionUIText.text != "" || npc.missionDelivered)
                {
                    chatboxUI.SetActive(false);
                    chatbox_Open = false;
                    gameObject.GetComponent<FirstPersonController>().enabled = true;
                    hotbarUI.SetActive(true);
                    itemUI.SetActive(true);
                    hotbarText.SetActive(true);
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    npc.mission.ResetValues();
                }
            }
            else if (Input.GetKeyDown(KeyCode.Mouse0) && !npc.mission.waitingForChoice)
            {
                if (npc != null && npc.missionStarted && currentMission != null && npc.mission.requiredItem == currentMission.requiredItem)
                {
                    if (dialogueNr < npc.mission.startDialogue.Length - 1 && !currentMission.isCompleted)
                    {
                        dialogueNr++;
                        npc.mission.completeAction(dialogueNr);
                        npcChatbox.text = npc.mission.startDialogue[dialogueNr];
                    }
                    else if (dialogueNr < npc.mission.endDialogue.Length - 1 && currentMission.isCompleted)
                    {
                        dialogueNr++;
                        npcChatbox.text = npc.mission.endDialogue[dialogueNr];
                    }
                    else
                    {
                        UpdateMissionUI();
                    }
                }
            }
        }
        else
        {
            //Item pickup
            int terrainLayer = LayerMask.NameToLayer("Terrain");
            int layermask = ~(1 << terrainLayer);
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hitinfo;

            if (Physics.Raycast(ray, out hitinfo, playerReach, layermask))
            {
                Transform hitTransform = hitinfo.collider.transform;
                IPickable item = hitinfo.collider.GetComponent<IPickable>();
                if (item != null)
                {
                    pickup_gameobject.SetActive(true);
                    if (Input.GetKey(pickUpItemKey))
                    {
                        if (inventoryList.Contains(hitinfo.collider.GetComponent<ItemPickup>().itemScriptableObject.item_type))
                        {
                            int index = inventoryList.IndexOf(hitinfo.collider.GetComponent<ItemPickup>().itemScriptableObject.item_type);
                            itemCount[index]++;
                            if (itemCount[index] > 1)
                            {
                                itemCountText[index].gameObject.SetActive(true);
                                itemCountText[index].text = itemCount[index].ToString();
                            }
                        }
                        else
                        {
                            inventoryList.Add(hitinfo.collider.GetComponent<ItemPickup>().itemScriptableObject.item_type);
                            itemCount.Add(1);
                        }
                        item.PickItem();
                        itemType pickedType = hitinfo.collider.GetComponent<ItemPickup>().itemScriptableObject.item_type;

                        if (currentMission != null && currentMission.isStarted && !currentMission.isCompleted && pickedType == currentMission.requiredItem)
                        {
                            currentMission.currentCount++;

                            if (currentMission.currentCount >= currentMission.targetCount)
                            {
                                currentMission.currentCount = currentMission.targetCount;
                                currentMission.isCompleted = true;
                            }
                            UpdateMissionUI();
                        }
                    }
                }
                else
                {
                    Transform parent = hitTransform.parent.parent;

                    if (parent != null && parent.GetComponent<NPCController>() != null)
                    {
                        pickup_gameobject.SetActive(true);
                        if (Input.GetKeyDown(pickUpItemKey))
                        {
                            chatboxUI.SetActive(true);
                            chatbox_Open = true;
                            npcName.text = parent.name;
                            gameObject.GetComponent<FirstPersonController>().enabled = false;
                            hotbarUI.SetActive(false);
                            itemUI.SetActive(false);
                            hotbarText.SetActive(false);
                            Cursor.lockState = CursorLockMode.None;
                            Cursor.visible = true;

                            npc = parent.GetComponent<NPCController>();

                            if (!npc.missionStarted && npc.mission.missionNr == currentlyOnMission)
                            {
                                //Starts mission
                                currentMission = new Mission
                                {
                                    missionName = npc.mission.requiredItem + " Collection",
                                    description = npc.mission.startDialogue[0],
                                    requiredItem = npc.mission.requiredItem,
                                    latinItem = npc.mission.latinName,
                                    targetCount = npc.mission.requiredAmount,
                                    currentCount = 0,
                                    isStarted = true,
                                    isCompleted = false
                                };

                                npc.missionStarted = true;
                                dialogueNr = 0;
                                npcChatbox.text = npc.mission.startDialogue[dialogueNr];
                            }
                            else if (npc.missionStarted && currentMission != null && currentMission.isCompleted && !npc.missionDelivered)
                            {
                                npc.missionDelivered = true;
                                npc.missionCompleted = true;

                                dialogueNr = 0;
                                npcChatbox.text = npc.mission.endDialogue[dialogueNr];

                                UpdateMissionUI();

                                itemType required = currentMission.requiredItem;
                                int amountToRemove = currentMission.targetCount;

                                int index = inventoryList.IndexOf(required);
                                if (index != -1)
                                {
                                    itemCount[index] -= amountToRemove;
                                    if (itemCount[index] <= 0)
                                    {
                                        itemCountText[index].text = "";
                                        itemCountText[index].gameObject.SetActive(false);
                                        inventoryList.RemoveAt(index);
                                        itemCount.RemoveAt(index);
                                    }
                                    else
                                    {
                                        itemCountText[index].text = itemCount[index].ToString();
                                    }

                                    UpdateMissionUI();
                                    NewItemSelect();

                                    currentlyOnMission++;
                                }
                            }
                            else
                            {
                                if (npc.smallTalkDialogue != null && npc.smallTalkDialogue.Length > 0)
                                {
                                    int randomIndex = Random.Range(0, npc.smallTalkDialogue.Length);
                                    npcChatbox.text = npc.smallTalkDialogue[randomIndex];
                                    npc.mission.completeSmallTalkAction(randomIndex);
                                }
                            }
                        }
                    }
                    else
                    {
                        pickup_gameobject.SetActive(false);
                    }
                }
            }
            else
            {
                pickup_gameobject.SetActive(false);
            }

            //Hotbar setup
            for (int i = 0; i < 9; i++)
            {
                if (i < inventoryList.Count)
                {
                    inventorySlotImage[i].sprite = itemSetActive[inventoryList[i]].GetComponentInChildren<Item>().itemScriptableObject.item_sprite;
                }
                else
                {
                    inventorySlotImage[i].sprite = emptySlotSprite;
                }
            }
            //Allows player to use given tools
            if (Input.GetMouseButtonDown(0))
            {
                if (!isSwinging && inventoryList.Count > selectedItem)
                {
                    var currentItem = inventoryList[selectedItem];
                    if (currentItem == itemType.Axe)
                        StartCoroutine(SwingAxe());
                    else if (currentItem == itemType.Spear)
                        StartCoroutine(StabSpear());
                    else if (currentItem == itemType.Sword)
                        StartCoroutine(SlashSword());
                }
            }
            //Allows player to change held item
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                selectedItem = 0;
                NewItemSelect();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                selectedItem = 1;
                NewItemSelect();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                selectedItem = 2;
                NewItemSelect();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                selectedItem = 3;
                NewItemSelect();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha5))
            {
                selectedItem = 4;
                NewItemSelect();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha6))
            {
                selectedItem = 5;
                NewItemSelect();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha7))
            {
                selectedItem = 6;
                NewItemSelect();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha8))
            {
                selectedItem = 7;
                NewItemSelect();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha9))
            {
                selectedItem = 8;
                NewItemSelect();
            }
        }
    }
    //Sets chosen tool in periphery, highlights chosen tool in hotbar
    private void NewItemSelect()
    {
        axe_item.SetActive(false);
        spear_item.SetActive(false);
        sword_item.SetActive(false);
        heldItem.gameObject.SetActive(false);
        heldItem.text = "";

        if (inventoryList.Count > selectedItem)
        { 
            GameObject selectedItemGameObject = itemSetActive[inventoryList[selectedItem]];
            selectedItemGameObject.SetActive(true);
            if(selectedItemGameObject.GetComponent<LatinName>())
            {
                heldItem.gameObject.SetActive(true);
                heldItem.text = selectedItemGameObject.GetComponent<LatinName>().latinName;
            }
        }

        for (int i = 0; i < 9; i++)
        {
            backgroundSlotImage[i].color = Color.white;
        }
        backgroundSlotImage[selectedItem].color = Color.black;
    }

    //For better immersion, adds basic axe swinging motion when in uses
    IEnumerator SwingAxe()
    {
        isSwinging = true;
        GameObject axe = axe_item;

        Quaternion startRotation = axe.transform.localRotation;
        Quaternion targetRotation = startRotation * Quaternion.Euler(-swingAngle, swingAngle, 0);

        float elapsed = 0f;
        while (elapsed < swingDuration)
        {
            axe.transform.localRotation = Quaternion.Slerp(startRotation, targetRotation, elapsed / swingDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        axe.transform.localRotation = targetRotation;

        elapsed = 0f;
        while (elapsed < swingDuration)
        {
            axe.transform.localRotation = Quaternion.Slerp(targetRotation, startRotation, elapsed / swingDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        axe.transform.localRotation = startRotation;

        isSwinging = false;
    }

    //For better immersion, adds basic spear stabbing motion when in uses
    IEnumerator StabSpear()
    {
        isSwinging = true;
        GameObject spear = spear_item;

        Vector3 startPos = spear.transform.localPosition;
        Vector3 targetPos = startPos + spear.transform.forward * stabDistance;

        Quaternion startRotation = spear.transform.localRotation;
        Quaternion targetRotation = startRotation * Quaternion.Euler(stabAngle, -stabAngle / 2 , 0);
        float elapsed = 0f;
        //Moves spear forward
        while (elapsed < stabDuration)
        {
            spear.transform.localPosition = Vector3.Lerp(startPos, targetPos, elapsed / stabDuration);
            spear.transform.localRotation = Quaternion.Slerp(startRotation, targetRotation, elapsed / swingDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        //Moves spear back to original position
        elapsed = 0f;
        while (elapsed < stabDuration)
        {
            spear.transform.localPosition = Vector3.Lerp(targetPos, startPos, elapsed / stabDuration);
            spear.transform.localRotation = Quaternion.Slerp(targetRotation, startRotation, elapsed / swingDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        spear.transform.localPosition = startPos;
        spear.transform.localRotation = startRotation;

        isSwinging = false;
    }

    //For better immersion, adds basic sword slashing motion when in uses
    IEnumerator SlashSword()
    {
        isSwinging = true;
        GameObject sword = sword_item;

        Quaternion startRotation = sword.transform.localRotation;
        Quaternion targetRotation = startRotation * Quaternion.Euler(0, slashAngle, 0);

        float elapsed = 0f;

        //Starts slash motion
        while (elapsed < slashDuration)
        {
            sword.transform.localRotation = Quaternion.Slerp(startRotation, targetRotation, elapsed / slashDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        sword.transform.localRotation = targetRotation;

        //Returns to original position and rotation
        elapsed = 0f;
        while (elapsed < slashDuration)
        {
            sword.transform.localRotation = Quaternion.Slerp(targetRotation, startRotation, elapsed / slashDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        sword.transform.localRotation = startRotation;
        isSwinging = false;
    }
    //Updates mission info on screen
    void UpdateMissionUI()
    {
        if (currentMission != null && currentMission.isStarted && !npc.missionDelivered)
        {
            missionUIText.text = $"{currentMission.latinItem}: {currentMission.currentCount}/{currentMission.targetCount}";
        }
        else
        {
            missionUIText.text = "";
        }
    }

    //Displays the output from the NLP model
    public void ReceiveNPCMessage(string message)
    {
        chatboxUI.SetActive(true);
        chatbox_Open = true;

        gameObject.GetComponent<FirstPersonController>().enabled = false;
        hotbarUI.SetActive(false);
        itemUI.SetActive(false);
        hotbarText.SetActive(false);

        // Set the dialogue text
        npcChatbox.text = message;
    }
}

public interface IPickable
{
    void PickItem();
}
