using UnityEngine;

public class Projectile : MonoBehaviour
{
    private Vector2 direction;
    private float damage;
    private float life = 2.5f;
    public void Init(Vector2 dir, float hitDamage) { direction = dir; damage = hitDamage; transform.up = dir; }

    private void Update()
    {
        transform.position += (Vector3)(direction * 12f * Time.deltaTime);
        life -= Time.deltaTime;
        var e = GameManager.I.ClosestEnemy(transform.position);
        if (e != null && Vector2.Distance(transform.position, e.transform.position) < .48f)
        {
            e.Hit(damage); Destroy(gameObject); return;
        }
        if (life <= 0) Destroy(gameObject);
    }
}
