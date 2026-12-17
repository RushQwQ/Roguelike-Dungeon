using TMPro;
using UnityEngine;

public class AmmoCounterUI : MonoBehaviour
{
    public PlayerFire playerFire;
    public TMP_Text ammoText;
    public TMP_FontAsset chineseFont;

    private void Awake()
    {
        if (ammoText != null && chineseFont != null)
            ammoText.font = chineseFont;
    }

    private int lastAmmo = int.MinValue;
    private int lastMagazineSize = int.MinValue;
    private bool lastReloading;

    private void Update()
    {
        if (playerFire == null || ammoText == null)
            return;

        int ammo = playerFire.CurrentAmmo;
        int magazineSize = playerFire.MagazineSize;
        bool reloading = playerFire.IsReloading;

        if (ammo == lastAmmo && magazineSize == lastMagazineSize && reloading == lastReloading)
            return;

        ammoText.text = reloading
            ? string.Format("{0}/{1}  \u6362\u5f39\u4e2d", ammo, magazineSize)
            : string.Format("{0}/{1}", ammo, magazineSize);

        lastAmmo = ammo;
        lastMagazineSize = magazineSize;
        lastReloading = reloading;
    }
}
