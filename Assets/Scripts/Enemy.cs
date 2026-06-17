using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public int MaxHealth;
    public int Health;
    [SerializeField] bool canPatrol;
    [SerializeField] List<PatrolMovement> patrolPositions;
    [SerializeField] LayerMask characterLayer;
    [SerializeField] float characterDetectionRange;
    [SerializeField] int damage;
    [SerializeField] EnemyHUDController HUD;
    List<Vector3> patrolPositionCopy;
    int patrolPosIndex = 0;

    float time;

    public void ConfigurePatrol(Vector3 firstPoint, Vector3 secondPoint, float duration)
    {
        EnsurePatrolPointCount(2);
        canPatrol = true;
        patrolPosIndex = 0;
        time = 0f;
        SetPatrolPoint(0, firstPoint, duration);
        SetPatrolPoint(1, secondPoint, duration);
        transform.position = firstPoint;
        RebuildPatrolPositionCopy();
    }

    private void Start()
    {
        MaxHealth = Health;
        HUD.Setup(this);
        RebuildPatrolPositionCopy();
    }

    public void GetHit(int damage)
    {
        if (Health <= 0)
        {
            return;
        }
        Health -= damage;
        HUD.Repaint(this);
        if (Health <= 0)
            Die();
        else
            GameAudio.PlayEnemyHit();
    }
    private void Die()
    {
        GameAudio.PlayEnemyDefeat();
        Destroy(gameObject);
    }
    private void Update()
    {
        time += Time.deltaTime;
        if (canPatrol)
        {
            MoveToPosition(patrolPositionCopy[patrolPosIndex], patrolPositions[patrolPosIndex].duration);
        }
        var hit = Physics2D.OverlapCircle(transform.position, characterDetectionRange, characterLayer);
        if (hit)
        {
            hit.gameObject.GetComponent<PlayerController>().GetHit(damage);
        }

    }
    void MoveToPosition(Vector3 pos, float duration)
    {
        var t = duration;
        var prevIndex = patrolPosIndex - 1;
        if (patrolPosIndex < 1)
        {
            prevIndex = patrolPositionCopy.Count - 1;
        }
        var newPos = Vector3.Lerp(patrolPositionCopy[prevIndex], pos, time / t);
        transform.position = newPos;
        CheckPatrolPositionReached();
    }
    void CheckPatrolPositionReached()
    {
        if (Vector3.Distance(patrolPositionCopy[patrolPosIndex], transform.position) <= 0.1f)
        {
            patrolPosIndex++;
            if (patrolPosIndex >= patrolPositionCopy.Count)
            {
                patrolPosIndex = 0;
            }
            time = 0;
        }
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.black;
        Gizmos.DrawWireSphere(transform.position, characterDetectionRange);
    }

    void EnsurePatrolPointCount(int count)
    {
        if (patrolPositions == null)
            patrolPositions = new List<PatrolMovement>();

        while (patrolPositions.Count < count)
        {
            GameObject patrolPoint = new GameObject($"RuntimePatrol{patrolPositions.Count}");
            patrolPoint.transform.SetParent(transform, false);
            patrolPositions.Add(new PatrolMovement
            {
                patrolPosition = patrolPoint.transform,
                duration = 1f
            });
        }
    }

    void SetPatrolPoint(int index, Vector3 worldPosition, float duration)
    {
        patrolPositions[index].duration = duration;
        patrolPositions[index].patrolPosition.position = worldPosition;
    }

    void RebuildPatrolPositionCopy()
    {
        patrolPositionCopy = new List<Vector3>();
        if (patrolPositions == null)
            return;

        foreach (PatrolMovement t in patrolPositions)
        {
            patrolPositionCopy.Add(new Vector3(t.patrolPosition.position.x, t.patrolPosition.position.y,
                t.patrolPosition.position.z));
        }
    }
}
[System.Serializable]
class PatrolMovement
{
    public Transform patrolPosition;
    public float duration;
}
