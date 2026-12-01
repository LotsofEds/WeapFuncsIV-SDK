using System;
using System.Windows.Forms;
using System.Collections.Generic;
using System.IO;
using IVSDKDotNet;
using IVSDKDotNet.Attributes;
using static IVSDKDotNet.Native.Natives;
using CCL;
using IVSDKDotNet.Enums;
using System.Threading;
using System.Runtime;
using System.Numerics;
using CCL.GTAIV;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Linq;

namespace WeapFuncs.ivsdk
{
    internal class Silence
    {
        //private static int dummyObj;
        private static int soundID = -1;
        public static void UnInit()
        {
            //DELETE_OBJECT(ref dummyObj);
        }
        public static void Tick()
        {
            bool firing = false;
            GET_CHAR_ANIM_CURRENT_TIME(Main.PlayerHandle, "gun@handgun", "fire", out float animTime);
            if (animTime > 0.8399999737739563 && animTime < 0.87999999523162842)
            {
                IVGame.ShowSubtitleMessage("ASS", 20);
                firing = true;
            }
            
            foreach (var ped in PedHelper.PedHandles)
            {
                int pedHandle = ped.Value;
                if (pedHandle == Main.PlayerHandle)
                    continue;

                if (!DOES_CHAR_EXIST(pedHandle) || IS_CHAR_DEAD(pedHandle))
                    continue;

                SET_PED_HEEDS_THE_EVERYONE_IGNORE_PLAYER_FLAG(pedHandle, true);

                if (firing)
                {
                    SET_EVERYONE_IGNORE_PLAYER((int)Main.PlayerIndex, true);
                    SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(pedHandle, true);
                }
                else
                {
                    SET_EVERYONE_IGNORE_PLAYER((int)Main.PlayerIndex, false);
                    SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(pedHandle, false);
                }
            }
        }
    }
}
