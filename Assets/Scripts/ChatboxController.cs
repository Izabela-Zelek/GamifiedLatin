using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
//Controls which chatbox is active, normal dialogue or NLP
public class ChatboxController : MonoBehaviour
{
    public GameObject buttonOne;
    public GameObject buttonTwo;
    public GameObject playerChatbox;

    public void OnOptionOne()
    {
        buttonOne.SetActive(false);
        buttonTwo.SetActive(true);
        playerChatbox.SetActive(false);
    }

    public void OnOptionTwo()
    {
        buttonOne.SetActive(true);
        buttonTwo.SetActive(false);
        playerChatbox.SetActive(true);
    }
}
