using UnityEngine;

public class BossGateController : MonoBehaviour
{
    static readonly string[] SentinelNames =
    {
        "Sentinela_A",
        "Sentinela_B",
        "Sentinela_C",
        "Sentinela_D"
    };

    [Header("Sentinelas")]
    public Health[] sentinels = new Health[4];

    void Start()
    {
        if (sentinels == null || sentinels.Length != SentinelNames.Length)
            sentinels = new Health[SentinelNames.Length];

        for (int i = 0; i < sentinels.Length; i++)
        {
            if (sentinels[i] == null)
            {
                GameObject sentinel = GameObject.Find(SentinelNames[i]);
                if (sentinel != null)
                    sentinels[i] = sentinel.GetComponent<Health>();
            }

            if (sentinels[i] == null)
            {
                Debug.LogError("O portão não encontrou Health em " + SentinelNames[i] + ".", this);
                enabled = false;
                return;
            }
        }
    }

    void Update()
    {
        for (int i = 0; i < sentinels.Length; i++)
        {
            if (sentinels[i] != null && sentinels[i].Current > 0)
                return;
        }

        Debug.Log("As Sentinelas A, B, C e D foram derrotadas. Portão removido.", this);
        Destroy(gameObject);
    }
}
