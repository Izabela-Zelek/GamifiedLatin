using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Allows player to interact with trees
public class TreeBehaviour : MonoBehaviour
{
    private int health = 4; //Amount of hits needed to cut down tree
    private PlayerControls playerInv;
    private bool accept_hit = true;

    public GameObject logPrefab;


    void Start()
    {
        playerInv = GameObject.Find("FirstPersonController").GetComponent<PlayerControls>();
    }

    void Update()
    {
        //Deletes tree when no health left, spawns logs
        if(health == 0)
        {
            string name = gameObject.name.Contains("_") ? gameObject.name.Substring(0, gameObject.name.LastIndexOf("_")) : gameObject.name;

            Transform disableGameObject = transform;

            if (transform.parent != null && transform.parent.name.Contains(name))
            {
                disableGameObject = transform.parent;
            }

            disableGameObject.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++)
            {
                Vector3 spawnPosition = transform.position + Random.insideUnitSphere * 1.5f;
                spawnPosition.y = transform.position.y;
                Instantiate(logPrefab, spawnPosition, Quaternion.identity);
            }
        }
    }

    //Handles collisions with player's axe
    private void OnCollisionEnter(Collision collision)
    {
        if(collision.collider.name.ToLower().Contains("axe") && playerInv.isSwinging && accept_hit)
        {
            Debug.Log("hit");
            health--;
            accept_hit = false;
        }
    }

    //sets bool to true to allow another hit - ensures tree doesn't immediately disappear at one touch
    private void OnCollisionExit(Collision collision)
    {
        if(collision.collider.name.ToLower().Contains("axe"))
        {
            accept_hit = true;
        }
    }
}
