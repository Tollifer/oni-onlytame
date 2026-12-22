using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;

namespace OnlyTame
{
    public class Mod : UserMod2
    {
        public override void OnLoad( Harmony harmony )
        {
            base.OnLoad( harmony );
            PUtil.InitLibrary( false );
            new POptions().RegisterOptions( this, typeof( Options ));
        }
    }
    
    [HarmonyPatch(typeof(Localization), "Initialize")]
    public class LocalizationInitializePatch
    {
        public static void Postfix() => Translate(typeof(ONLYTAME));

        public static void Translate(Type root)
        {
            Localization.RegisterForTranslation(root);
#if ADD_TEMPLATE
            Localization.GenerateStringsTemplate(root, Path.Combine(Manager.GetDirectory(), "strings_templates"));
#endif
            LoadStrings();
            LocString.CreateLocStringKeys(root, null);
        }
        
        private static void LoadStrings()
        {
            string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "translations", Localization.GetLocale()?.Code + ".po");
            if (File.Exists(path))
                Localization.OverloadStrings(Localization.LoadStringsFile(path, false));
        }
    }
}
