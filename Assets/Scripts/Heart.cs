using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Heart : MonoBehaviour
{
    [SerializeField] LayerMask characterLayer;
    [SerializeField] float characterDetectionRange;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    float speed = 200f;
    void Update()
    {
        var hit = Physics2D.OverlapCircle(transform.position, characterDetectionRange, characterLayer);
        if (hit)
        {
            hit.gameObject.GetComponent<PlayerController>().GetHealth(1);
            Destroy(gameObject);
        }
        transform.Rotate(Vector3.up * speed * Time.deltaTime);
    }
}
