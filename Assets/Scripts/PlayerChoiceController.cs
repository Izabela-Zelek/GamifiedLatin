using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
//Controls the multi-choice questions and answers
public class PlayerChoiceController : MonoBehaviour
{
    public int correctId;
    public int incorrectId;
    public string correctButton;
    public int dialogueNr = -1;

    public void OnButtonClick(Button pressedButton)
    {
        if (pressedButton.GetComponentInChildren<TMP_Text>().text == correctButton)
        {
            dialogueNr = correctId;
        }
        else
        {
            dialogueNr = incorrectId;
        }
    }

}
