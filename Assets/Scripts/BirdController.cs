using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Controls the actions of birds. prop bird sits and songs, non prop bird flies in a circle
public class BirdController : MonoBehaviour
{
    public bool isProp;

    private Transform centerPoint;
    public float radius;
    public float speed;
    private float angle = 0f;


    private void Start()
    {
        centerPoint = gameObject.transform;
    }

    private void Update()
    {
        if (!isProp)
        {
            angle += speed * Time.deltaTime;

            float x = centerPoint.position.x + Mathf.Cos(angle) * radius;
            float z = centerPoint.position.z + Mathf.Sin(angle) * radius;

            Vector3 newPos = new Vector3(x, transform.position.y, z);
            transform.position = newPos;

            Vector3 direction = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            if (direction != Vector3.zero)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction);

                transform.rotation = lookRotation * Quaternion.Euler(0f, 90f, 0f);
            }
        }
    }
    public void PlaySong()
    {
        GetComponent<AudioSource>().Play();
    }

    public void SetVolume(int volume)
    {
        GetComponent<AudioSource>().volume = volume;
    }
}
