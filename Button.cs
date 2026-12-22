using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KSerialization;
using UnityEngine;


namespace OnlyTame
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public class ForbidEggButton : KMonoBehaviour
    {
        [Serialize]
        public bool ForbidWildEggs;
        
        private static readonly MethodInfo cancelWorkingOrderMethod = AccessTools.Method(typeof(ComplexFabricator), "CancelWorkingOrder");
        private static readonly MethodInfo onFetchCompleteMethod = AccessTools.Method(typeof(ComplexFabricator),"OnFetchComplete");
        private static readonly FieldInfo fetchListListField = AccessTools.Field(typeof(ComplexFabricator), "fetchListList");
        private static readonly FieldInfo fetchChoreTypeIdHashField = AccessTools.Field(typeof(ComplexFabricator), "fetchChoreTypeIdHash");
        
        private static readonly Action<object, object> OnRefreshUserMenuDelegate = 
            delegate(object component, object data)
            {
                ((ForbidEggButton)component).OnRefreshUserMenu();
            };
        
        private static readonly Action<object, object> OnCopySettingsDelegate = 
            delegate(object component, object data)
            {
                ((ForbidEggButton)component).OnCopySettings(data);
            };

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Subscribe((int)GameHashes.RefreshUserMenu, OnRefreshUserMenuDelegate, this);
            Subscribe((int)GameHashes.CopySettings, OnCopySettingsDelegate, this);
        }
        
        private void OnRefreshUserMenu()
        {
            string text = ForbidWildEggs 
                ? ONLYTAME.INGAME.BUTTON_ACCEPT 
                : ONLYTAME.INGAME.BUTTON_REJECT;

            var buttonInfo = new KIconButtonMenu.ButtonInfo(
                iconName: "action_switch_toggle",
                text: text,
                on_click: OnButtonClicked,
                tooltipText: ONLYTAME.INGAME.BUTTON_TOOLTIP
            );

            Game.Instance.userMenu.AddButton(gameObject, buttonInfo);
        }
        
        private void OnButtonClicked()
        {
            ForbidWildEggs = !ForbidWildEggs;
            ApplyFilterState();
            Game.Instance.userMenu.Refresh(gameObject);
        }
        
        private void OnCopySettings(object data)
        {
            if (data is GameObject sourceGo && sourceGo.TryGetComponent(out ForbidEggButton sourceButton))
            {
                ForbidWildEggs = sourceButton.ForbidWildEggs;
                ApplyFilterState();
            }
        }
        
        protected override void OnSpawn()
        {
            base.OnSpawn();
            ApplyFilterState();
        }
        
        public void ApplyFilterState()
        {
            if (TryGetComponent(out OnlyTameFilter oldFilter))
            {
                oldFilter.OnlyTameEnabled = ForbidWildEggs;
            }
            
            if (TryGetComponent(out ComplexFabricator fabricator))
            {
                RefreshEggFetches(fabricator);
                if (ForbidWildEggs)
                {
                    if (DropWildFromStorage(fabricator.buildStorage))
                    {
                        cancelWorkingOrderMethod.Invoke(fabricator, null);
                    }
                    
                    DropWildFromStorage(fabricator.inStorage);
                }
            }
            
            var captureSMI = gameObject.GetSMI<FixedCapturePoint.Instance>();
            if (captureSMI != null && ForbidWildEggs)
            {
                captureSMI.ResetCapturePoint();
            }
        }
        
        private bool DropWildFromStorage(Storage storage)
        {
            if (storage == null)
                return false;
            
            var itemsToDrop = new List<GameObject>();
            foreach (GameObject item in storage.items)
            {
                if (item != null && (item.HasTag(OnlyTameFilter.WildEgg) || item.HasTag(GameTags.Creatures.Wild)))
                    itemsToDrop.Add(item);
            }

            foreach (GameObject item in itemsToDrop)
            {
                storage.Drop(item);
            }
            return itemsToDrop.Count > 0;
        }
        
        private void RefreshEggFetches(ComplexFabricator fabricator)
        {
            if (!fabricator.HasAnyOrder)
                return;
            
            var fetchListList = (List<FetchList2>)fetchListListField.GetValue(fabricator);
            var fetchChoreTypeIdHash = (HashedString)fetchChoreTypeIdHashField.GetValue(fabricator);

            if (fetchListList == null)
                return;

            ChoreType byHash = Db.Get().ChoreTypes.GetByHash(fetchChoreTypeIdHash);
            var toRecreate = new List<FetchList2>();

            foreach (FetchList2 fetchList in fetchListList)
            {
                foreach (FetchOrder2 fetchOrder in fetchList.FetchOrders)
                {
                    foreach (Tag tag in fetchOrder.Tags)
                    {
                        GameObject prefab = Assets.GetPrefab(tag);
                        
                        if (prefab != null && (prefab.HasTag(GameTags.Creatures.Wild) || prefab.HasTag(GameTags.Egg) || prefab.GetDef<IncubationMonitor.Def>() != null))
                        {
                            fetchList.Cancel("WildEggTagChanged");
                            toRecreate.Add(fetchList);
                            break;
                        }
                    }
                }
            }
            
            foreach (FetchList2 oldList in toRecreate)
            {
                fetchListList.Remove(oldList);
                foreach (FetchOrder2 fetchOrder in oldList.FetchOrders)
                {
                    foreach (Tag tag in fetchOrder.Tags)
                    {
                        FetchList2 newList = new FetchList2(fabricator.inStorage, byHash);
                        newList.Add(tag, fabricator.ForbiddenTags, fetchOrder.TotalAmount);
                        newList.ShowStatusItem = false;
                        newList.Submit(() => onFetchCompleteMethod.Invoke(fabricator, null), false);
                        fetchListList.Add(newList);
                    }
                }
            }
        }
    }
}