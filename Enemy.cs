using UnityEngine;

public class Enemy : MonoBehaviour
{
    private float hp, speed, damage;
    public void Init(float health, float moveSpeed, float touchDamage) { hp = health; speed = moveSpeed; damage = touchDamage; }

    private void Update()
    {
        var p = GameManager.I.Player;
        if (p == null || !GameManager.I.Running) return;
        transform.position = Vector2.MoveTowards(transform.position, p.transform.position, speed * Time.deltaTime);
        if (Vector2.Distance(transform.position, p.transform.position) < .7f)
        {
            p.Hit(damage);
            Destroy(gameObject);
        }
    }

    public void Hit(float value)
    {
        hp -= value;
        transform.localScale *= .9f;
        if (hp <= 0)
        {
            GameManager.I.EnemyDefeated(this);
            Destroy(gameObject);
        }
    }
}
