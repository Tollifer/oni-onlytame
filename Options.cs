using System.Collections.Generic;
using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace OnlyTame
{
    [JsonObject(MemberSerialization.OptIn)]
    [ModInfo("https://github.com/Tollifer/oni-onlytame", "preview.png")]
    [ConfigFile(SharedConfigLocation: true)]
    [RestartRequired]
    internal sealed class Options : SingletonOptions< Options >, IOptions
    {
        [JsonProperty]
        [Option("ONLYTAME.INMENU.CHECKBOX_LOADER", "ONLYTAME.INMENU.CHECKBOX_LOADER_TOOLTIP")]
        public bool AddFilterToConveyorLoader { get; set; }
        
        [JsonProperty]
        [Option("ONLYTAME.INMENU.CHECKBOX_DISPENSER", "ONLYTAME.INMENU.CHECKBOX_DISPENSER_TOOLTIP")]
        public bool AddFilterToAutomaticDispenser { get; set; }

        public override string ToString()
        {
            return $"ShowLiquidOnAirflowTiles.Options[addfiltertoconveyorloader={AddFilterToConveyorLoader},"
                + $"addfiltertoautomaticdispenser={AddFilterToAutomaticDispenser}]";
        }
        
        public void OnOptionsChanged()
        {
            Instance = (Options) MemberwiseClone();
        }
        
        public IEnumerable<IOptionsEntry> CreateOptions()
        {
            return null;
        }
    }
}
