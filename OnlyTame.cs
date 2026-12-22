using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KSerialization;

namespace OnlyTame
{
    public class OnlyTameFilter : KMonoBehaviour
    {
        public static readonly Tag WildEgg = TagManager.Create("OnlyTame:WildEgg");
        public static readonly Tag WildEggChecked = TagManager.Create("OnlyTame:WildEggChecked");

        private static MethodInfo deliveryOnFilterChanged = AccessTools.Method( typeof( CreatureDeliveryPoint ), "OnFilterChanged" );
        private static FieldInfo filteredStorageSolidConduitInbox = AccessTools.Field( typeof( SolidConduitInbox ), "filteredStorage" );
        private static FieldInfo filteredStorageObjectDispenser = AccessTools.Field( typeof( ObjectDispenser ), "filteredStorage" );

        [Serialize]
        private bool onlyTameEnabled;

        public bool OnlyTameEnabled
        {
            get => onlyTameEnabled;
            set
            {
                if( onlyTameEnabled == value )
                    return;
                onlyTameEnabled = value;
                applyOnlyTame();
            }
        }

        private void applyOnlyTame()
        {
            // Need to force the building to possibly discard now-invalid fetches,
            // cancelling all fetches is the best I can reasonably come up.
            CreatureDeliveryPoint delivery = GetComponent< CreatureDeliveryPoint >();
            if( delivery != null )
                deliveryOnFilterChanged.Invoke( delivery, [null]);
            SingleEntityReceptacle singleEntityReceptacle = null;
            EggIncubator incubator = GetComponent< EggIncubator >();
            if( incubator != null )
                singleEntityReceptacle = incubator;
            SpecialCargoBayClusterReceptacle cargoBayReceptacle = GetComponent< SpecialCargoBayClusterReceptacle >();
            if( cargoBayReceptacle != null )
                singleEntityReceptacle = cargoBayReceptacle;
            if( singleEntityReceptacle != null )
            {
                if( singleEntityReceptacle.GetActiveRequest != null )
                {
                    Tag requestedEntityTag = singleEntityReceptacle.requestedEntityTag;
                    Tag requestedEntityAdditionalFilterTag = singleEntityReceptacle.requestedEntityAdditionalFilterTag;
                    singleEntityReceptacle.CancelActiveRequest();
                    singleEntityReceptacle.CreateOrder( requestedEntityTag, requestedEntityAdditionalFilterTag );
                }
            }
            FilteredStorage filteredStorage = null;
            SolidConduitInbox solidConduitInbox = GetComponent< SolidConduitInbox >();
            if( solidConduitInbox != null )
                filteredStorage = (FilteredStorage)filteredStorageSolidConduitInbox.GetValue( solidConduitInbox );
            ObjectDispenser objectDispenser = GetComponent< ObjectDispenser >();
            if( objectDispenser != null )
                filteredStorage = (FilteredStorage)filteredStorageObjectDispenser.GetValue( objectDispenser );
            if( filteredStorage != null )
            {
                if( onlyTameEnabled )
                    filteredStorage.AddForbiddenTag( WildEgg );
                else
                    filteredStorage.RemoveForbiddenTag( WildEgg );
            }
        }
        
        protected override void OnSpawn()
        {
            base.OnSpawn();
            applyOnlyTame();
        }

        private static readonly Tag[] wildForbiddenTags = [GameTags.Creatures.Wild, WildEgg];
        private static readonly Tag[] wildMutatedSeedForbiddenTags = [GameTags.Creatures.Wild, WildEgg, GameTags.MutatedSeed];

        public Tag[] ForbiddenTags(Tag[] fabricatorForbiddenTags)
        {
            if( !onlyTameEnabled )
                return fabricatorForbiddenTags;

            return GetForbiddenTags(fabricatorForbiddenTags);
        }
        public static Tag[] GetForbiddenTags(Tag[] fabricatorForbiddenTags)
        {
            if( fabricatorForbiddenTags == null || fabricatorForbiddenTags.Length == 0)
                return wildForbiddenTags;
            // Currently ComplexFabricator possibly forbids only mutated seeds, so optimize for that case.
            if( fabricatorForbiddenTags.Length == 1 && fabricatorForbiddenTags[ 0 ] == GameTags.MutatedSeed )
                return wildMutatedSeedForbiddenTags;

            var result = new List<Tag>(fabricatorForbiddenTags);
            if (!result.Contains(GameTags.Creatures.Wild))
                result.Add(GameTags.Creatures.Wild);
            if (!result.Contains(WildEgg))
                result.Add(WildEgg);
            
            return [.. result];
        }
    }
}
