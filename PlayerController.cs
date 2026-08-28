using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float MaxHP = 100f;
    public float HP = 100f;
    public float Speed = 5.2f;
    public float Damage = 12f;
    public float FireInterval = 0.55f;
    private float fireClock;
    private Vector2 target;

    private void Start() { target = transform.position; }

    private void Update()
    {
        if (!GameManager.I.Running) return;
        ReadInput();
        transform.position = Vector2.MoveTowards(transform.position, target, Speed * Time.deltaTime);
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, -4.6f, 4.6f); p.y = Mathf.Clamp(p.y, -8f, 8f); transform.position = p;
        fireClock -= Time.deltaTime;
        if (fireClock <= 0f)
        {
            var enemy = GameManager.I.ClosestEnemy(transform.position);
            if (enemy != null) { fireClock = FireInterval; Shoot(enemy.transform.position); }
        }
    }

    private void ReadInput()
    {
        if (Input.touchCount > 0)
        {
            var t = Input.GetTouch(0);
            if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) target = Camera.main.ScreenToWorldPoint(t.position);
        }
        else if (Input.GetMouseButton(0)) target = Camera.main.ScreenToWorldPoint(Input.mousePosition);
    }

    private void Shoot(Vector2 at)
    {
        var go = GameManager.I.NewWorldObject("Bolt", transform.position, GameManager.I.ProjectileSprite, new Color(1f, .9f, .2f), .25f);
        go.AddComponent<Projectile>().Init((at - (Vector2)transform.position).normalized, Damage);
    }

    public void Hit(float damage)
    {
        HP -= damage;
        if (HP <= 0f) GameManager.I.End(false);
    }
}
