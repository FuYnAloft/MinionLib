using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MinionLib.Minion.Patches;

/// <summary>
/// 因為PersonalHivePower硬編碼只判斷Osty，需要擴充到MinionLib的隨從以防止被Minion攻擊時產生NullReferenceException。
/// 只處理 <see cref="MinionModel"/>，原版和其他模組的寵物保持原版行為（#46）。
/// </summary>
[HarmonyPatch(typeof(PersonalHivePower), nameof(PersonalHivePower.AfterDamageReceived))]
public static class PersonalHivePowerPatch
{
    [HarmonyPrefix]
    public static void Prefix(ref Creature? dealer)
    {
        if (dealer is { Monster: MinionModel, PetOwner.Creature: { } ownerCreature })
            dealer = ownerCreature;
    }
}
