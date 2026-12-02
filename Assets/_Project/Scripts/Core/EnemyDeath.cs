using UnityEngine;

public class EnemyDeath : MonoBehaviour
{
    Health health;

    void Awake()
    {
        health = GetComponent<Health>();
        if (health == null)
        {
            Debug.LogError("EnemyDeath precisa estar no mesmo objeto que Health.", this);
            enabled = false;
        }
    }

    void OnEnable()
    {
        if (health == null)
            return;

        if (health.OnDeath == null)
        {
            Debug.LogError("Health precisa ter o evento OnDeath inicializado.", health);
            enabled = false;
            return;
        }

        health.OnDeath.RemoveListener(DesativarInimigo);
        health.OnDeath.AddListener(DesativarInimigo);
    }

    void OnDisable()
    {
        if (health != null && health.OnDeath != null)
            health.OnDeath.RemoveListener(DesativarInimigo);
    }

    void DesativarInimigo()
    {
        gameObject.SetActive(false);
    }
}
