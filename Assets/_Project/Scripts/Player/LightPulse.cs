using UnityEngine;

public class LightPulse : MonoBehaviour
{
    const int Damage = 15;
    const float Lifetime = 3f;

    bool spent;

    void Awake()
    {
        Destroy(gameObject, Lifetime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (spent || other.isTrigger || IsPlayer(other))
            return;

        spent = true;
        IStunnable stunnable = other.GetComponentInParent<IStunnable>();
        if (stunnable != null)
            stunnable.TryStun();

        Health health = other.GetComponentInParent<Health>();
        if (health != null)
            health.TakeDamage(Damage);

        Destroy(gameObject);
    }

    static bool IsPlayer(Collider other)
    {
        Transform current = other.transform;
        while (current != null)
        {
            if (current.CompareTag("Player"))
                return true;
            current = current.parent;
        }

        return false;
    }
}
