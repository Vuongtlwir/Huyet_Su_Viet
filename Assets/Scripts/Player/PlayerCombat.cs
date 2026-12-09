using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private MonoBehaviour weaponSource;

    private IWeapon weapon;

    public bool CanAttack => weapon != null && weapon.IsReady;

    private void Awake()
    {
        weapon = weaponSource as IWeapon;

        if (weapon == null)
            weapon = FindWeapon();
    }

    private IWeapon FindWeapon()
    {
        MonoBehaviour[] behaviours = GetComponents<MonoBehaviour>();

        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is IWeapon found)
                return found;
        }

        return null;
    }

    public void TryAttack()
    {
        if (CanAttack)
            weapon.StartAttack();
    }
}
