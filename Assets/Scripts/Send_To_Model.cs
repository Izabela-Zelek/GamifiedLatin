using UnityEngine;
using UnityEngine.Networking;
using System.Collections.Generic;
using System.Collections;
using System.Text;
using System;
using TMPro;
//Handles taking input from player and sending through Flask to python model
public class Send_To_Model : MonoBehaviour
{
    public TMP_InputField inputField;

    [SerializeField] PlayerControls playerControls;


    //Called when player presses enter to send message
    public void OnAnalyzeButtonClick()
    {
        StartCoroutine(SendTextToPython(inputField.text));
        //inputField.text = "";

        Color textColour = inputField.transform.GetChild(0).GetChild(1).GetComponent<TMP_Text>().color;
        inputField.transform.GetChild(0).Find("Text").GetComponent<TMP_Text>().color = new Color(textColour.r, textColour.g, textColour.b, 0.5f);
    }

    //Connects to flask server for input analysis with Bert model
    IEnumerator SendTextToPython(string text)
    {
        string url = "http://localhost:5000/predict";
        string jsonPayload = JsonUtility.ToJson(new { text = text });

        byte[] bodyRaw = Encoding.UTF8.GetBytes("{\"text\":\"" + text + "\"}");

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
        {
            Debug.LogError(request.error);
            Debug.Log("Error connecting to model");
        }
        else
        {
            //Displays response in console
            string jsonResponse = request.downloadHandler.text;

            List<string> correctList = new List<string>();
            List<string> tagList = new List<string>();
            List<string> tokenList = new List<string>();

            SplitJson(jsonResponse, correctList, tagList, tokenList);

            Debug.Log(string.Join(", ", correctList));
            Debug.Log(string.Join(", ", tagList));
            Debug.Log(string.Join(", ", tokenList));

            //Debug.Log("Response: " + jsonResponse);
            string answer = ProcessInput(correctList, tagList, tokenList);

            playerControls.ReceiveNPCMessage(answer);
        }
    }

    void SplitJson(string json, List<string> correct, List<string> tag, List<string> token)
    {
        json = json.Trim('[', ']');

        string[] parts = json.Split(new string[] { "},{" }, System.StringSplitOptions.None);

        foreach (string part in parts)
        {
            string s = part.Replace("{", "").Replace("}", "").Replace("\"", "");
            string[] pairs = s.Split(',');

            string c = "", t = "", tok = "";
            foreach (string pair in pairs)
            {
                string[] splitPair = pair.Split(':');

                switch (splitPair[0])
                {
                    case "correct": 
                        c = splitPair[1]; 
                        break;
                    case "tag": 
                        t = splitPair[1]; 
                        break;
                    case "token": 
                        tok = splitPair[1]; 
                        break;
                }
            }

            if (!string.IsNullOrEmpty(c)) correct.Add(c);
            if (!string.IsNullOrEmpty(t)) tag.Add(t);
            if (!string.IsNullOrEmpty(tok)) token.Add(tok);
        }
    }

    string ProcessInput(List<string> correct, List<string> tags, List<string> tokens)
    {
        string explanation = "";
        

        for (int i = 0; i < tags.Count; i++)
        {
            explanation = LatinExplanation(tags[i], tokens[i]);
            if (explanation != "")
            {
                correct[i] = $"<i>{correct[i]}</i>";
                break;
            }
        }
        string sentence = string.Join(" ", correct);

        return sentence + ". " + "\n" + explanation;
    }

    string LatinExplanation(string tag, string word)
    {
        if (tag == "KEEP") return "";

        // Italicize the word
        string italicWord = $"<i>{word}</i>";

        // Only use the part after the last underscore
        int lastUnderscore = tag.LastIndexOf('_');
        string key = lastUnderscore >= 0 ? tag.Substring(lastUnderscore + 1) : tag;

        switch (key)
        {
            case "f-m":
                return $"{italicWord} est FEMININA, non MASCULINA";
            case "f-n":
                return $"{italicWord} est FEMININA, non NEUTRA";
            case "m-f":
                return $"{italicWord} est MASCULINA, non FEMININA";
            case "m-n":
                return $"{italicWord} est MASCULINA, non NEUTRA";
            case "n-f":
                return $"{italicWord} est NEUTRA, non FEMININA";
            case "n-m":
                return $"{italicWord} est NEUTRA, non MASCULINA";
            case "p-s":
                return $"{italicWord} est PLURALIS, non SINGULARIS";
            case "s-p":
                return $"{italicWord} est SINGULARIS, non PLURALIS";
            case "1-3":
                return $"{italicWord} est PRIMA PERSONA, non TERTIA";
            case "2-3":
                return $"{italicWord} est SECUNDA PERSONA, non TERTIA";
            case "a-n":
                return $"{italicWord} est ACCUSATIVA, non NOMINATIVA";
            case "n-a":
                return $"{italicWord} est NOMINATIVA, non ACCUSATIVA";
            default:
                return $"{italicWord} has an unrecognized error";
        }
    }
}
