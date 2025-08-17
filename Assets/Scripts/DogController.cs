using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Controls the movement of dog by making it run in a straight line, then move back
public class DogController : MonoBehaviour
{
    public float speed;
    public float distance;

    private Vector3 startPos;
    private Vector3 targetPos;
    private bool goingForward = true;

    void Start()
    {
        startPos = transform.position;
        targetPos = startPos + transform.forward * distance;
    }

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);

        Vector3 dir = (targetPos - transform.position).normalized;
        if (dir != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(dir);

        if (Vector3.Distance(transform.position, targetPos) < 0.05f)
        {
            goingForward = !goingForward;
            targetPos = goingForward ? startPos + transform.forward * distance : startPos;
        }
    }
}
