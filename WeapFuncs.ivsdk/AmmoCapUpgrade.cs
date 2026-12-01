using CCL.GTAIV;
using IVSDKDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using static IVSDKDotNet.Native.Natives;

namespace WeapFuncs.ivsdk
{
    internal class AmmoCapUpgrade
    {
        public static void IngameStart()
        {
            for (int i = 0; i < Main.numOfWeapIDs; i++)
            {
                if (Main.wfAttachConfig.DoesSectionExists(i.ToString()))
                {
                    Main.savefileConfig.SetBoolean(IVGenericGameStorage.ValidSaveName, i.ToString() + "HasClipAmmoUpgrade", Main.attachmentConfig.GetBoolean(IVGenericGameStorage.ValidSaveName, i.ToString() + "HasClipAmmoUpgrade", false));
                    Main.savefileConfig.SetBoolean(IVGenericGameStorage.ValidSaveName, i.ToString() + "HasMaxAmmoUpgrade", Main.attachmentConfig.GetBoolean(IVGenericGameStorage.ValidSaveName, i.ToString() + "HasMaxAmmoUpgrade", false));
                }
            }
            Main.savefileConfig.Save();
            Main.savefileConfig.Load();
        }
        private static void LoadWeaponConfig(int weapon)
        {
            int weapIndex = Main.weaponData.FindIndex(w => w.ID == weapon);
            if (weapIndex < 0)
                return;
            
            if (Main.wfAttachConfig.DoesSectionExists(weapon.ToString()))
            {
                Main.savefileConfig.Load();

                bool hasClipAmmoUpgrade = Main.savefileConfig.GetBoolean(IVGenericGameStorage.ValidSaveName, weapon.ToString() + "HasClipAmmoUpgrade", false);
                if (hasClipAmmoUpgrade)
                    IVWeaponInfo.GetWeaponInfo((uint)weapon).ClipSize = (ushort)Main.weaponData[weapIndex].ClipAmmoUpgrade;

                bool hasMaxAmmoUpgrade = Main.savefileConfig.GetBoolean(IVGenericGameStorage.ValidSaveName, weapon.ToString() + "HasMaxAmmoUpgrade", false);
                if (hasMaxAmmoUpgrade)
                    IVWeaponInfo.GetWeaponInfo((uint)weapon).MaxAmmo = (uint)Main.weaponData[weapIndex].MaxAmmoUpgrade;
            }
        }
        public static void Tick()
        {
            LoadWeaponConfig((int)Main.currWeap);
        }
    }
}
