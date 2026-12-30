using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 武器配装清单：按推荐名称找到可装备的武器预制体，并替换玩家当前手持武器。
/// </summary>
[CreateAssetMenu(fileName = "WeaponLoadout", menuName = "武器系统/武器配装清单")]
public sealed class WeaponLoadout : ScriptableObject
{
    private const string ResourcePath = "WeaponLoadout"; // Resources 目录下的配装清单资源名

    /// <summary>可装备的武器预制体清单，预制体名称与数据库 weapon_name 一致</summary>
    [SerializeField] private List<Weapon_AutomaticGun> weaponPrefabs = new List<Weapon_AutomaticGun>();

    /// <summary>
    /// 自动装备推荐武器：场景中已有同名武器则直接切换，否则从配装清单实例化
    /// 由 PauseMenuController 在选出最高分武器后调用
    /// </summary>
    /// <param name="weaponName">推荐器算出的武器</param>
    /// <returns>是否装备成功；失败时保留原武器</returns>
    public static bool Equip(string weaponName)
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        Weapon_AutomaticGun current = player.weapon;
        if (current.name == weaponName) return true; // 手持武器已是推荐武器

        Weapon_AutomaticGun target = null;

        //遍历场景上存在的所有武器脚本，包含挂在失活 GameObject 上的，返回数组不排序
        foreach (Weapon_AutomaticGun gun in FindObjectsByType<Weapon_AutomaticGun>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (gun.name == weaponName)//若场景上已经存在目标枪械，直接复用
            {
                target = gun; 
                break;
            }
        }
        if (target == null)//若场景上不存在目标枪械，从Resources的配置清单里生成
        {
            WeaponLoadout loadout = Resources.Load<WeaponLoadout>(ResourcePath);//加载配置清单
            Weapon_AutomaticGun prefab = loadout != null ? loadout.FindPrefab(weaponName) : null;
            if (prefab == null) return false;

            target = Instantiate(prefab, current.transform.parent, false);//挂在原枪械父节点下
            target.name = weaponName; // 去掉实例化的 Clone 后缀，便于后续按名称识别
            if (target.bulletPool == null) target.bulletPool = current.bulletPool;//预制体未绑定池时，先沿用当前武器的场景对象池
            if (target.casingPool == null) target.casingPool = current.casingPool;
        }

        current.gameObject.SetActive(false); // 停用旧枪
        player.weapon = target;//装备目标武器
        target.gameObject.SetActive(true); //激活目标武器
        Debug.Log($"[武器装备] 已自动装备推荐武器：{weaponName}");
        return true;
    }

    /// <summary>按武器名称查找配装清单中的预制体，找不到返回空。</summary>
    private Weapon_AutomaticGun FindPrefab(string weaponName)
    {
        foreach (Weapon_AutomaticGun prefab in weaponPrefabs)
        {
            if (prefab.name == weaponName) return prefab;
        }
        return null;
    }
}
