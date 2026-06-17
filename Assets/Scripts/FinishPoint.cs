using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FinishPoint : MonoBehaviour
{
    [SerializeField] LayerMask characterLayer;
    [SerializeField] float characterDetectionRange;
    // Start is called before the first frame update
    void Start()
    {

    }

    void Update()
    {
        var hit = Physics2D.OverlapCircle(transform.position, characterDetectionRange, characterLayer);
        if (hit)
        {
            hit.gameObject.GetComponent<PlayerController>().CompleteLevel();
            Destroy(gameObject);
        }
        
    }
}
