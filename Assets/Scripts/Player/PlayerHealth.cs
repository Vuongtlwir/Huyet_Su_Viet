using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float maxHp = 100f;

    public float MaxHp => maxHp;
    public float CurrentHp { get; private set; }
    public float NormalizedHp =>
        maxHp > 0f ? CurrentHp / maxHp : 0f;

    private void Awake()
    {
        CurrentHp = maxHp;
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || CurrentHp <= 0f)
            return;

        CurrentHp -= amount;

        if (CurrentHp < 0f)
            CurrentHp = 0f;
    }
}
