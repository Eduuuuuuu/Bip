using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [Header("Vida")]
    public int maxHealth = 100;
    [Min(0f)] public float damageMultiplier = 1f;
    public bool invulnerable;

    public int Current { get; private set; }

    public UnityEvent<int, int> OnChanged = new UnityEvent<int, int>();
    public UnityEvent OnDeath = new UnityEvent();

    bool isDead;

    void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        Current = maxHealth;
        isDead = false;
        OnChanged?.Invoke(Current, maxHealth);
    }

    void OnEnable()
    {
        OnChanged?.Invoke(Current, maxHealth);
    }

    void OnValidate()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        damageMultiplier = Mathf.Max(0f, damageMultiplier);
        if (Application.isPlaying)
        {
            Current = Mathf.Clamp(Current, 0, maxHealth);
            OnChanged?.Invoke(Current, maxHealth);
        }
    }

    public void TakeDamage(int damage)
    {
        if (invulnerable || isDead || damage <= 0)
            return;

        float scaledDamage = damage * damageMultiplier;
        if (float.IsNaN(scaledDamage) || scaledDamage <= 0f)
            return;

        int adjustedDamage = scaledDamage >= Current
            ? Current
            : Mathf.RoundToInt(scaledDamage);
        if (adjustedDamage <= 0)
            return;

        Current = Mathf.Max(0, Current - adjustedDamage);
        OnChanged?.Invoke(Current, maxHealth);

        if (Current == 0)
        {
            isDead = true;
            OnDeath?.Invoke();
        }
    }

    public void Kill()
    {
        if (isDead)
            return;

        Current = 0;
        isDead = true;
        OnChanged?.Invoke(Current, maxHealth);
        OnDeath?.Invoke();
    }

    public void Heal(int amount)
    {
        if (amount <= 0)
            return;

        int previous = Current;
        int missingHealth = maxHealth - Current;
        Current = missingHealth <= 0
            ? maxHealth
            : Current + Mathf.Min(amount, missingHealth);
        if (Current > 0)
            isDead = false;
        if (Current != previous)
            OnChanged?.Invoke(Current, maxHealth);
    }
}
