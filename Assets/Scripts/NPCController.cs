using UnityEngine;
using UnityEngine.UI;
using TMPro;
//Controls the dialogue and mission system in the game
[System.Serializable]
public class NPCMission
{
    public int missionNr;
    [TextArea] public string[] startDialogue;
    [TextArea] public string[] startActionRequired;
    [TextArea] public string[] endDialogue;
    public itemType requiredItem;
    public string latinName;
    public int requiredAmount;
    public RenderTexture[] textures;
    public RawImage background;
    public GameObject buttonParent;
    public bool waitingForChoice = false;
    public GameObject bird;
    [TextArea] public string[] smallTalkActionRequired;

    public void completeAction(int dialogueNr)
    {
        if(startActionRequired[dialogueNr].Contains("Camera"))
        {
            waitingForChoice = false;
            buttonParent.SetActive(false);
            if (startActionRequired[dialogueNr] == "Camera-Normal")
            {
                Color currentColor = background.color;
                //(0 = transparent, 1 = opaque)
                currentColor.a = 0.0f;
                background.color = currentColor;
            }
            else
            {
                foreach (RenderTexture renTex in textures)
                {
                    if (renTex.name == startActionRequired[dialogueNr])
                    {
                        background.texture = renTex;

                        Color currentColor = background.color;
                        //(0 = transparent, 1 = opaque)
                        currentColor.a = 1.0f;
                        background.color = currentColor;

                    }
                }
            }
        }
        else if (startActionRequired[dialogueNr].Contains("PlayerChoice"))
        {
            waitingForChoice = true;
            buttonParent.SetActive(true);
            string[] strings = startActionRequired[dialogueNr].Split('-');
            Button[] buttons = buttonParent.GetComponentsInChildren<Button>();
            for(int i = 0; i < buttons.Length; i++)
            {
                buttons[i].GetComponentInChildren<TMP_Text>().text = strings[i + 1];
            }
            int number;
            if (int.TryParse(strings[4], out number))
            {
                buttonParent.GetComponent<PlayerChoiceController>().incorrectId = number;
            }
            if (int.TryParse(strings[5], out number))
            {
                buttonParent.GetComponent<PlayerChoiceController>().correctId = number;
            }
            buttonParent.GetComponent<PlayerChoiceController>().correctButton = strings[6];

        }
        else if (startActionRequired[dialogueNr].Contains("PlaySong"))
        {
            if (startActionRequired[dialogueNr] == "PlaySong-Bird")
            {
                bird.GetComponent<BirdController>().SetVolume(1);
            }
        }
        else
        {
            buttonParent.SetActive(false);
            waitingForChoice = false;
            bird.GetComponent<BirdController>().SetVolume(0);
        }

    }

    public void completeSmallTalkAction(int dialogueNr)
    {
        if (smallTalkActionRequired[dialogueNr].Contains("Camera"))
        {
            waitingForChoice = false;
            buttonParent.SetActive(false);
            foreach (RenderTexture renTex in textures)
            {
                if (renTex.name == smallTalkActionRequired[dialogueNr])
                {
                    background.texture = renTex;

                    Color currentColor = background.color;
                    //(0 = transparent, 1 = opaque)
                    currentColor.a = 1.0f;
                    background.color = currentColor;

                }
            }

        }
        else
        {
            buttonParent.SetActive(false);
            waitingForChoice = false;
            bird.GetComponent<BirdController>().SetVolume(0);
        }
    }

        public void ResetValues()
    {
        Color currentColor = background.color;
        //(0 = transparent, 1 = opaque)
        currentColor.a = 0.0f;
        background.color = currentColor;

        buttonParent.SetActive(false);
    }

    public int CheckDialogue()
    {
        return buttonParent.GetComponent<PlayerChoiceController>().dialogueNr;
    }

    public void ChangeDialogue()
    {
        buttonParent.GetComponent<PlayerChoiceController>().dialogueNr = -1;
    }
}

public class NPCController : MonoBehaviour
{
    public NPCMission mission;
    [HideInInspector] public bool missionStarted = false;
    [HideInInspector] public bool missionCompleted = false;
    [HideInInspector] public bool missionDelivered = false;
    public string[] smallTalkDialogue;
}