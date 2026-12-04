using System.Collections;
using UnityEngine;

public class SpikeMarker : MonoBehaviour
{
    const float WarningDuration = 1f;
    const float SpikeVisibleDuration = 0.6f;
    const float DamageRange = 1.2f;
    const int Damage = 15;

    [Header("Player")]
    public Transform player;
    public Health playerHealth;

    [Header("Visual")]
    public GameObject warningVisual;
    public GameObject spikeVisual;

    Renderer[] renderers;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        if (warningVisual != null)
            warningVisual.SetActive(true);
        SetSpikeVisual(false);
    }

    IEnumerator Start()
    {
        ResolvePlayerHealth();
        yield return new WaitForSeconds(WarningDuration);

        if (warningVisual != null)
            warningVisual.SetActive(false);
        SetSpikeVisual(true);
        DamagePlayerIfClose();

        yield return new WaitForSeconds(SpikeVisibleDuration);
        Destroy(gameObject);
    }

    void ResolvePlayerHealth()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (playerHealth == null && player != null)
        {
            playerHealth = player.GetComponent<Health>();
            if (playerHealth == null)
                playerHealth = player.GetComponentInChildren<Health>(true);
            if (playerHealth == null)
                playerHealth = player.GetComponentInParent<Health>();
        }

        if (player == null || playerHealth == null)
            Debug.LogError("SpikeMarker não encontrou o Player ou seu componente Health.", this);
    }

    void DamagePlayerIfClose()
    {
        if (player == null || playerHealth == null)
            return;

        if ((player.position - transform.position).sqrMagnitude <= DamageRange * DamageRange)
            playerHealth.TakeDamage(Damage);
    }

    void SetSpikeVisual(bool visible)
    {
        if (spikeVisual != null)
        {
            spikeVisual.SetActive(visible);
            return;
        }

        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            Transform rendererTransform = renderers[i].transform;
            if (warningVisual != null &&
                (rendererTransform == warningVisual.transform ||
                 rendererTransform.IsChildOf(warningVisual.transform)))
                continue;

            renderers[i].enabled = visible;
        }
    }
}
