using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EnemyShooterHUDController : MonoBehaviour
{
    [SerializeField] Slider hpBar;
    public void Setup(EnemyShooter enemy)
    {
        hpBar.maxValue = enemy.MaxHealth;
        hpBar.minValue = 0;
        hpBar.value = enemy.Health;
    }
    public void Repaint(EnemyShooter enemy)
    {
        hpBar.value = enemy.Health;
    }


}