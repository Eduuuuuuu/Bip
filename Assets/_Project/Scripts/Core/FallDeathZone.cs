using UnityEngine;

public class FallDeathZone : MonoBehaviour
{
    const string PlayerTag = "Player";
    bool warnedMissingHealth;

    void OnTriggerEnter(Collider other)
    {
        Transform player = other.transform;
        while (player != null && !player.CompareTag(PlayerTag))
            player = player.parent;
        if (player == null)
            return;

        Health health = other.GetComponentInParent<Health>();
        if (health == null)
            health = player.GetComponentInChildren<Health>(true);

        if (health == null)
        {
            if (!warnedMissingHealth)
            {
                Debug.LogError("A zona de queda encontrou o Player, mas não encontrou Health.", this);
                warnedMissingHealth = true;
            }
            return;
        }

        health.Kill();
    }
}
