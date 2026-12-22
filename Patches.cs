using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace OnlyTame
{   
    [HarmonyPatch(typeof(ComplexFabricator), nameof(ComplexFabricator.ForbiddenTags), MethodType.Getter)]
    public class ComplexFabricatorPatch
    {
        public static void Postfix(ComplexFabricator __instance, ref Tag[] __result)
        {
            if (__instance.TryGetComponent(out ForbidEggButton button) && button.ForbidWildEggs)
            {
                __result = OnlyTameFilter.GetForbiddenTags(__result);
            }
        }
    }

    // Need to optionally pass the wild egg as forbidden tag when creating fetches.
    [HarmonyPatch(typeof(CreatureDeliveryPoint), "RebalanceFetches")]
    public class CreatureDeliveryPointPatch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            bool found = false;
            for (int i = 0; i < codes.Count; ++i)
            {
                // Debug.Log("T:" + i + ":" + codes[i].opcode + "::" + (codes[i].operand != null ? codes[i].operand.ToString() : codes[i].operand));
                // The function has code:
                // FetchOrder2 fetchOrder = new FetchOrder2(creatureFetch, tags, FetchChore.MatchCriteria.MatchID,
                //     GameTags.Creatures.Deliverable, RebalanceFetches_Hook( this ), component, ... );
                // Change to:
                // FetchOrder2 fetchOrder = new FetchOrder2(creatureFetch, tags, FetchChore.MatchCriteria.MatchID,
                //     GameTags.Creatures.Deliverable, null, component, ... );
                if (codes[i].IsLdloc()
                    && i + 5 < codes.Count
                    && codes[i + 1].IsLdloc()
                    && codes[i + 2].opcode == OpCodes.Ldc_I4_0
                    && codes[i + 3].opcode == OpCodes.Ldsfld
                    && codes[i + 3].operand.ToString().Contains("Tag Deliverable")
                    && codes[i + 4].opcode == OpCodes.Ldnull // the null to replace
                    && codes[i + 5].IsLdloc())
                {
                    codes[i + 4] = new CodeInstruction(OpCodes.Ldarg_0); // replace null with load of 'this'
                    codes.Insert(i + 5, new CodeInstruction(OpCodes.Call,
                        typeof(CreatureDeliveryPointPatch).GetMethod(nameof(RebalanceFetches_Hook))));
                    found = true;
                    break;
                }
            }

            if (!found)
                Debug.LogWarning("OnlyTame: Failed to patch CreatureDeliveryPoint.RebalanceFetches()");
            return codes;
        }

        public static Tag[] RebalanceFetches_Hook(CreatureDeliveryPoint delivery)
        {
            OnlyTameFilter onlyTameFilter = delivery.GetComponent<OnlyTameFilter>();
            if (onlyTameFilter == null)
                return null;
            return onlyTameFilter.ForbiddenTags(null);
        }
    }

    // Need to optionally pass the wild egg as forbidden tag when creating fetches.
    // (This is base class of EggIncubator.)
    [HarmonyPatch(typeof(SingleEntityReceptacle), "CreateFetchChore")]
    public class SingleEntityReceptaclePatch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            bool found = false;
            for (int i = 0; i < codes.Count; ++i)
            {
                // Debug.Log("T:" + i + ":" + codes[i].opcode + "::" + (codes[i].operand != null ? codes[i].operand.ToString() : codes[i].operand));
                // The function has code:
                // fetchChore = new FetchChore(choreType, ..., null, null, run_until_complete: true, OnFetchComplete, ...
                // Change to:
                // fetchChore = new FetchChore(choreType, ..., CreateFetchChore_Hook( this ), null, run_until_complete: true, OnFetchComplete, ...
                if (codes[i].opcode == OpCodes.Ldnull // the null to replace
                    && i + 4 < codes.Count
                    && codes[i + 1].opcode == OpCodes.Ldnull
                    && codes[i + 2].opcode == OpCodes.Ldc_I4_1
                    && codes[i + 3].opcode == OpCodes.Ldarg_0
                    && codes[i + 4].opcode == OpCodes.Ldftn
                    && codes[i + 4].operand.ToString() == "Void OnFetchComplete(Chore)")
                {
                    // The original code has a label at the first instruction (because of the conditional operator
                    // before it), so instead of replacing it, pop it to ignore it.
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Pop)); // drop the useless null
                    codes.Insert(i + 2, new CodeInstruction(OpCodes.Ldarg_0)); // load 'this'
                    codes.Insert(i + 3, new CodeInstruction(OpCodes.Call,
                        typeof(SingleEntityReceptaclePatch).GetMethod(nameof(CreateFetchChore_Hook))));
                    found = true;
                    break;
                }
            }

            if (!found)
                Debug.LogWarning("OnlyTame: Failed to patch SingleEntityReceptacle.SingleEntityReceptacle()");
            return codes;
        }

        public static Tag[] CreateFetchChore_Hook(SingleEntityReceptacle receptable)
        {
            OnlyTameFilter onlyTameFilter = receptable.GetComponent<OnlyTameFilter>();
            if (onlyTameFilter == null)
                return null;
            return onlyTameFilter.ForbiddenTags(null);
        }
    }

    // Eggs normally do not have any tag for wild the way critters do. Filtering on the actual
    // wildness value seems difficult, so instead tag all eggs as wild when creating them
    // and remove it for non-wild ones.
    [HarmonyPatch(typeof(EggConfig))]
    public class EggConfigPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            // The CreateEgg() function apparently gets more and more overloads,
            // so simply patch them all (which is harmless, as it's adding a tag, but missing
            // a new overload would fail to mark an egg as wild).
            foreach (MethodInfo info in AccessTools.GetDeclaredMethods(typeof(EggConfig)))
                if (info.Name == "CreateEgg")
                    yield return info;
        }

        public static void Postfix(GameObject __result)
        {
            __result.AddTag(OnlyTameFilter.WildEgg);
        }
    }

    // Called when an egg is laid, remove the wild tag if not wild.
    [HarmonyPatch(typeof(FertilityMonitor.Instance), nameof(FertilityMonitor.Instance.ShowEgg))]
    public class FertilityMonitorInstancePatch
    {
        private static FieldInfo eggField = AccessTools.Field(typeof(FertilityMonitor.Instance), "egg");

        public static void Prefix(FertilityMonitor.Instance __instance)
        {
            GameObject egg = (GameObject)eggField.GetValue(__instance);
            if (egg == null)
                return;
            egg.AddTag(OnlyTameFilter.WildEggChecked);
            if (Db.Get().Amounts.Wildness.Lookup(__instance.gameObject)?.value == 0)
                egg.RemoveTag(OnlyTameFilter.WildEgg);
        }
    }

    // This is for loading a game saved without the mod, as CreateEgg() is too late
    // for already existing eggs. To avoid repeatedly checking eggs, tag already
    // checked eggs with WildEggChecked tag. Possibly all this tag setting code
    // is needlessly complex, but it's the end result of me trying to figure out
    // a way that works.
    [HarmonyPatch(typeof(IncubationMonitor.Instance), MethodType.Constructor, [ typeof(IStateMachineTarget), typeof(IncubationMonitor.Def) ])]
    public class IncubationMonitorInstancePatch
    {
        public static List<GameObject> eggsToCheck;

        public static void Postfix(IncubationMonitor.Instance __instance)
        {
            GameObject egg = __instance.gameObject;
            if (egg == null || !egg.HasTag(GameTags.Egg))
                return;
            if (egg.HasTag(OnlyTameFilter.WildEggChecked))
                return;
            egg.AddTag(OnlyTameFilter.WildEggChecked);
            // Db.Get().Amounts.Wildness always claims the egg is wild at this point,
            // so save it for a check later when a valid value is available.
            eggsToCheck ??= [];
            eggsToCheck.Add(egg);
        }
    }

    // This checks existing not-yet-checked eggs for whether they should get the wild tag.
    // It's called late enough for Db.Get().Amounts.Wildness to provide a valid value.
    [HarmonyPatch(typeof(IncubationMonitor), "IsReadyToHatch")]
    public class IncubationMonitorPatch
    {
        public static void Postfix()
        {
            if (IncubationMonitorInstancePatch.eggsToCheck == null)
                return;
            foreach (GameObject egg in IncubationMonitorInstancePatch.eggsToCheck)
            {
                if (egg == null)
                    continue;
                if (Db.Get().Amounts.Wildness.Lookup(egg)?.value > 0)
                    egg.AddTag(OnlyTameFilter.WildEgg);
                else
                    egg.RemoveTag(OnlyTameFilter.WildEgg);
            }

            IncubationMonitorInstancePatch.eggsToCheck = null;
        }
    }
    
    [HarmonyPatch]
    public class FabricatorBuildingConfigsPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] configTypes =
            [
                typeof(EggCrackerConfig),
                typeof(ApothecaryConfig)
            ];

            foreach (Type type in configTypes)
            {
                yield return AccessTools.Method(type, nameof(IBuildingConfig.DoPostConfigureComplete));
            }
        }
        
        public static void Postfix(GameObject go)
        {
            go.AddOrGet<ForbidEggButton>();
        }
    }

    [HarmonyPatch]
    public class StorageLikeBuildingConfigsPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] configTypes =
            [
                typeof(EggIncubatorConfig),
                typeof(CreatureDeliveryPointConfig),
                typeof(CritterDropOffConfig),
                typeof(SpecialCargoBayClusterConfig)
            ];

            foreach (Type type in configTypes)
            {
                yield return AccessTools.Method(type, nameof(IBuildingConfig.DoPostConfigureComplete));
            }
        }

        public static void Postfix(GameObject go)
        {
            go.AddOrGet<OnlyTameFilter>();
            go.AddOrGet<ForbidEggButton>();
        }
    }

    [HarmonyPatch(typeof(CritterPickUpConfig), nameof(CritterPickUpConfig.DoPostConfigureComplete))]
    public class CritterPickUpConfigPatch
    {
        public static void Postfix(GameObject go)
        {
            go.AddOrGet<ForbidEggButton>();

            FixedCapturePoint.Def def = go.GetDef<FixedCapturePoint.Def>();
            if (def?.isAmountStoredOverCapacity != null)
            {
                var originalCheck = def.isAmountStoredOverCapacity;
                def.isAmountStoredOverCapacity = (smi, capturable) =>
                {
                    if (capturable.HasTag(GameTags.Creatures.Wild) && smi.gameObject.TryGetComponent(out ForbidEggButton button) && button.ForbidWildEggs)
                        return false;
                    
                    return originalCheck(smi, capturable);
                };
            }
        }
    }
    
    [HarmonyPatch(typeof(SolidConduitInboxConfig), nameof(SolidConduitInboxConfig.DoPostConfigureComplete))]
    public class SolidConduitInboxConfigPatch
    {
        public static bool Prepare() => Options.Instance.AddFilterToConveyorLoader;

        public static void Postfix(GameObject go)
        {
            go.AddOrGet<OnlyTameFilter>();
            go.AddOrGet<ForbidEggButton>();
        }
    }

    [HarmonyPatch(typeof(ObjectDispenserConfig), nameof(ObjectDispenserConfig.DoPostConfigureComplete))]
    public class ObjectDispenserConfigPatch
    {
        public static bool Prepare() => Options.Instance.AddFilterToAutomaticDispenser;
        
        public static void Postfix(GameObject go)
        {
            go.AddOrGet<OnlyTameFilter>();
            go.AddOrGet<ForbidEggButton>();
        }
    }
}