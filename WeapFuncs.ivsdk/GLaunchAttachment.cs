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
using WeapFuncs.ivsdk.Helpers;

namespace WeapFuncs.ivsdk
{
    internal class GLaunchAttachment
    {
        // IniShit
        private static bool hasAttachment;
        private static string glModel;
        private static Vector3 glModelOff;
        private static Vector3 glModelRot;
        private static float glRelOffTime;
        private static Vector3 glModelReloadOff;
        private static Vector3 glModelReloadRot;
        private static string projModel;
        private static string reloadAnim = "";
        private static Vector3 grndOffset;
        private static Vector3 grndRot;
        private static GameKey GrndFireCtrl;
        private static float grndForce;
        private static int fuseTime;
        private static int expType;
        private static int gAmmo;
        private static string fireSound;
        private static string muzFxName;
        private static Vector3 muzFxOff;
        private static string trailFxName;

        private static Vector3 fucker;

        // Lists,Arrays
        private static bool[] attachmentUnlocks;
        private static int[] grenadeAmmo;

        // BooleShit
        private static bool hasPressedButton;
        private static bool cantFire;
        private static bool isReloading;
        private static bool animPlaying;
        private static bool ammoDisplay;
        private static bool weapInHand;

        // Some Other Shit
        private static int currWeap;
        private static uint fTimer;
        private static int glAttachProp;
        private static int grenObj;
        private static Vector3 attachPos;
        private static Vector3 grndPos;
        private static int wIndex;
        private static int soundID = -1;
        private static uint alpha = 255;
        private static int muzFxID = -1;
        private static int trailFxID = -1;
        private static uint pModel;
        private static uint wModel;

        private static int wObj;
        public static void Init(SettingsFile settings)
        {
            attachmentUnlocks = new bool[Main.numOfWeapIDs];
            grenadeAmmo = new int[Main.numOfWeapIDs];

            GrndFireCtrl = (GameKey)settings.GetInteger("WEAPON UPGRADES", "FireGrenadeControl", 7);
        }
        public static void UnInit()
        {
            DELETE_OBJECT(ref glAttachProp);
        }
        public static void IngameStart()
        {
            for (int i = 0; i < Main.numOfWeapIDs; i++)
            {
                if (Main.savefileConfig.DoesSectionExists(i.ToString()))
                {
                    Main.savefileConfig.SetBoolean(IVGenericGameStorage.ValidSaveName, i.ToString() + "HasGrenadeLauncherUpgrade", Main.attachmentConfig.GetBoolean(IVGenericGameStorage.ValidSaveName, i.ToString() + "HasGrenadeLauncherUpgrade", false));
                    Main.savefileConfig.SetInteger(IVGenericGameStorage.ValidSaveName, i.ToString() + "GrenadeLauncherAmmo", Main.attachmentConfig.GetInteger(IVGenericGameStorage.ValidSaveName, i.ToString() + "GrenadeLauncherAmmo", 0));
                }
            }
            Main.savefileConfig.Save();
            Main.savefileConfig.Load();
        }
        private static void SaveAmmo(int weapon)
        {
            Main.savefileConfig.SetInteger(IVGenericGameStorage.ValidSaveName, weapon.ToString() + "GrenadeLauncherAmmo", gAmmo);
            Main.savefileConfig.Save();
        }
        private static void LoadWeaponConfig(int weapon)
        {
            if (Main.wfAttachConfig.DoesSectionExists(weapon.ToString()))
            {
                int weapIndex = Main.weaponData.FindIndex(w => w.ID == weapon);
                if (weapIndex < 0)
                    return;

                hasAttachment = Main.savefileConfig.GetBoolean(IVGenericGameStorage.ValidSaveName, weapon.ToString() + "HasGrenadeLauncherUpgrade", false);
                gAmmo = Main.savefileConfig.GetInteger(IVGenericGameStorage.ValidSaveName, weapon.ToString() + "GrenadeLauncherAmmo", 0);

                glModel = Main.weaponData[weapIndex].GLModel;
                projModel = Main.weaponData[weapIndex].GLProjModel;
                reloadAnim = Main.weaponData[weapIndex].GLReload;
                glModelOff = Main.weaponData[weapIndex].GLModelOff;
                glModelRot = Main.weaponData[weapIndex].GLModelRot;
                glRelOffTime = Main.weaponData[weapIndex].GLReloadTime;
                glModelReloadOff = Main.weaponData[weapIndex].GLModelRelOff;
                glModelReloadRot = Main.weaponData[weapIndex].GLModelRelRot;
                grndOffset = Main.weaponData[weapIndex].GLGrenadeOff;
                grndRot = Main.weaponData[weapIndex].GLGrenadeRot;
                fireSound = Main.weaponData[weapIndex].GLFireSound;
                muzFxName = Main.weaponData[weapIndex].GLMuzFx;
                muzFxOff = Main.weaponData[weapIndex].GLMuzOff;
                trailFxName = Main.weaponData[weapIndex].GLTrailFx;

                Main.savefileConfig.Load();
            }
        }
        private static void LoadGrenadeConfig(int weapon)
        {
            int weapIndex = Main.weaponData.FindIndex(w => w.ID == weapon);
            if (weapIndex < 0)
                return;

            fuseTime = Main.weaponData[weapIndex].GLFuseTime;
            expType = Main.weaponData[weapIndex].GLExplosionType;
            grndForce = Main.weaponData[weapIndex].GLProjForce;
        }
        public static void OnButtonPress()
        {
            if (!IS_PED_RAGDOLL(Main.PlayerHandle) && gAmmo > 0 && !IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "reload") && !IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "p_load")
                && !IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "reload_crouch") && (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "fire") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "fire_crouch")
                || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "fire_alt") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "fire_crouch_alt") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "fire_up")
                || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "fire_down") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "dbfire") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "dbfire_l")))
            {
                if (!cantFire && (NativeControls.IsGameKeyPressed(0, GrndFireCtrl)) && !hasPressedButton)
                {
                    GET_PED_BONE_POSITION(Main.PlayerHandle, 1232, grndOffset, out grndPos);
                    CREATE_OBJECT(GET_HASH_KEY(projModel), grndPos, out grenObj, true);
                    ATTACH_OBJECT_TO_PED(grenObj, Main.PlayerHandle, 1232, grndOffset.X, grndOffset.Y, grndOffset.Z, grndRot.X, grndRot.Y, grndRot.Z, 0);
                    GET_CURRENT_CHAR_WEAPON(Main.PlayerHandle, out currWeap);
                    _TASK_PLAY_ANIM_SECONDARY_UPPER_BODY(Main.PlayerHandle, "fire", reloadAnim, 8.0f, 0, 0, 0, 0, 0);
                    PLAY_SOUND_FROM_PED(soundID, fireSound, Main.PlayerHandle);
                    TRIGGER_PTFX_ON_PED_BONE(muzFxName, Main.PlayerHandle, muzFxOff.X, muzFxOff.Y, muzFxOff.Z, 0.0f, 0.0f, 0.0f, (int)eBone.BONE_RIGHT_HAND, 1);
                    trailFxID = START_PTFX_ON_OBJ(trailFxName, grenObj, 0, 0, 0, 0, 0, 0, 1.0f);
                    gAmmo--;
                    SaveAmmo(currWeap);

                    GET_GAME_TIMER(out fTimer);
                    LoadGrenadeConfig(currWeap);
                    CheckWitness(Main.PlayerPos, 30.0f, 1);

                    isReloading = true;
                    hasPressedButton = true;
                }
            }
            if (!(NativeControls.IsGameKeyPressed(0, GrndFireCtrl)) && hasPressedButton)
                hasPressedButton = false;
        }
        public static void Tick()
        {
            LoadWeaponConfig((int)Main.currWeap);
            if (hasAttachment && wIndex == Main.currWeap && !isReloading)
            {
                if (!HAVE_ANIMS_LOADED(reloadAnim))
                    REQUEST_ANIMS(reloadAnim);
                if (!HAS_MODEL_LOADED(GET_HASH_KEY(glModel)))
                    REQUEST_MODEL(GET_HASH_KEY(glModel));

                attachmentUnlocks[Main.currWeap] = true;
                grenadeAmmo[Main.currWeap] = gAmmo;

                GET_WEAPONTYPE_MODEL(Main.currWeap, out wModel);

                foreach (var obj in ObjectHelper.ObjHandles)
                {
                    int objHandle = obj.Value;
                    if (!IS_OBJECT_ATTACHED(objHandle))
                        continue;
                    if (!LOCATE_OBJECT_3D(objHandle, Main.PlayerPos.X, Main.PlayerPos.Y, Main.PlayerPos.Z, 2.0f, 2.0f, 2.0f, false))
                        continue;

                    GET_OBJECT_MODEL(objHandle, out pModel);
                    
                    if (pModel == wModel && !weapInHand)
                    {
                        wObj = objHandle;
                        weapInHand = true;
                    }
                }
                if (weapInHand)
                {
                    //Debugging
                    /*float ass = 2f;
                    if (IS_CONTROL_PRESSED(0, (int)GameKey.Sprint))
                        ass *= -1;

                        if (IS_CONTROL_JUST_PRESSED(0, (int)GameKey.RadarZoom))
                    {
                        fucker.X += ass;
                    }
                    if (IS_CONTROL_JUST_PRESSED(0, (int)GameKey.SoundHorn))
                    {
                        fucker.Y += ass;
                    }
                    if (IS_CONTROL_JUST_PRESSED(0, (int)GameKey.Action))
                    {
                        fucker.Z += ass;
                    }*/

                    if (!DOES_OBJECT_EXIST(glAttachProp))
                    {
                        GET_PED_BONE_POSITION(Main.PlayerHandle, 1232, glModelOff, out attachPos);
                        CREATE_OBJECT(GET_HASH_KEY(glModel), attachPos, out glAttachProp, true);
                    }
                    else if (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "reload") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "reload_crouch") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, Main.wAnim, "p_load"))
                    {
                        GET_CHAR_ANIM_CURRENT_TIME(Main.PlayerHandle, Main.wAnim, "p_load", out float animTime);
                        if (animTime > glRelOffTime && animTime < 0.98)
                        {
                            ATTACH_OBJECT_TO_PED(glAttachProp, Main.PlayerHandle, (uint)eBone.BONE_LEFT_HAND, glModelReloadOff.X, glModelReloadOff.Y, glModelReloadOff.Z, Helper.DegreeToRadian(glModelReloadRot.X), Helper.DegreeToRadian(glModelReloadRot.Y), Helper.DegreeToRadian(glModelReloadRot.Z), 0);
                        }
                        else if (animTime > 0.98 && animTime < 1)
                            ATTACH_OBJECT_TO_PED(glAttachProp, Main.PlayerHandle, (uint)eBone.BONE_RIGHT_HAND, glModelOff.X, glModelOff.Y, glModelOff.Z, Helper.DegreeToRadian(glModelRot.X), Helper.DegreeToRadian(glModelRot.Y), Helper.DegreeToRadian(glModelRot.Z), 0);
                    }
                    else
                        ATTACH_OBJECT_TO_PED(glAttachProp, Main.PlayerHandle, (uint)eBone.BONE_RIGHT_HAND, glModelOff.X, glModelOff.Y, glModelOff.Z, Helper.DegreeToRadian(glModelRot.X), Helper.DegreeToRadian(glModelRot.Y), Helper.DegreeToRadian(glModelRot.Z), 0);
                    
                    //ATTACH_OBJECT_TO_PED(glAttachProp, Main.PlayerHandle, (uint)eBone.BONE_LEFT_HAND, glModelReloadOff.X, glModelReloadOff.Y, glModelReloadOff.Z, Helper.DegreeToRadian(glModelReloadRot.X), Helper.DegreeToRadian(glModelReloadRot.Y), Helper.DegreeToRadian(glModelReloadRot.Z), 0);
                }
                wIndex = Main.currWeap;
                OnButtonPress();
            }

            else if (wIndex != Main.currWeap)
            {
                hasAttachment = false;
                wIndex = Main.currWeap;
            }

            if (DOES_OBJECT_EXIST(wObj))
            {
                GET_OBJECT_COORDINATES(wObj, out float objX, out float objY, out float objZ);

                GET_DISTANCE_BETWEEN_COORDS_3D(Main.PlayerPos.X, Main.PlayerPos.Y, Main.PlayerPos.Z, objX, objY, objZ, out float Dist);
                if (Dist > 1.0f)
                {
                    DELETE_OBJECT(ref glAttachProp);
                    weapInHand = false;
                }
            }

            else
            {
                DELETE_OBJECT(ref glAttachProp);
                weapInHand = false;
            }

            ProcessUI();
            
            if (isReloading && (IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, reloadAnim, "fire") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, reloadAnim, "reload")))
            {
                GET_CHAR_ANIM_CURRENT_TIME(Main.PlayerHandle, reloadAnim, "fire", out float fireTime);
                if (fireTime < 0.85)
                    SET_CHAR_ANIM_CURRENT_TIME(Main.PlayerHandle, reloadAnim, "fire", 0.85f);
                else if (fireTime > 0.91)
                {
                    _TASK_PLAY_ANIM_SECONDARY_UPPER_BODY(Main.PlayerHandle, "reload", reloadAnim, 4.0f, 0, 0, 0, 0, 0);
                    animPlaying = true;
                }
                IVWeaponInfo.GetWeaponInfo((uint)currWeap).WeaponFlags.Gun = false;
            }

            if (animPlaying && !IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, reloadAnim, "fire") && !IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, reloadAnim, "reload"))
            {
                IVWeaponInfo.GetWeaponInfo((uint)currWeap).WeaponFlags.Gun = true;
                animPlaying = false;
                isReloading = false;
            }

            ProcessGrenade();
            ProcessSaving();
        }
        private static void ProcessUI()
        {
            if (!hasAttachment)
                return;

            if (IS_HUD_PREFERENCE_SWITCHED_ON() && Main.gTimer > 0 && (Main.gTimer <= (fTimer + 5000) || NativeControls.IsGameKeyPressed(0, GameKey.RadarZoom)))
            {
                if (Main.gTimer > (fTimer + 4000) && !NativeControls.IsGameKeyPressed(0, GameKey.RadarZoom))
                    alpha -= ((uint)(Main.frameTime * 250f));
                else
                    alpha = 255;

                DRAW_RECT(0.915f, 0.356f, 0.07f, 0.04f, 0, 0, 0, (int)(((float)alpha / 255) * 128));

                SET_TEXT_SCALE(0.25f, 0.25f);
                SET_TEXT_PROPORTIONAL(true);
                SET_TEXT_DROPSHADOW(false, 0, 0, 0, 0);
                SET_TEXT_CENTRE(true);
                SET_TEXT_COLOUR(255, 255, 255, alpha);
                SET_TEXT_FONT(6);

                DISPLAY_TEXT(0.915f, 0.35f, "BLIP_14");

                USE_PREVIOUS_FONT_SETTINGS();
                SET_TEXT_EDGE(true, 10, 10, 10, 5);
                SET_TEXT_SCALE(0.225f, 0.45f);
                SET_TEXT_FONT(4);
                DISPLAY_TEXT_WITH_NUMBER(0.915f, 0.38f, "NUMBER", gAmmo);
            }
        }
        private static void ProcessGrenade()
        {
            if (DOES_OBJECT_EXIST(grenObj))
            {
                if (!cantFire)
                {
                    GET_GAME_CAM(out int cam);
                    GET_CAM_ROT(cam, out Vector3 cRot);
                    if (IS_OBJECT_ATTACHED(grenObj))
                    {
                        DETACH_OBJECT(grenObj, true);
                        SET_OBJECT_COORDINATES(grenObj, grndPos);
                        SET_OBJECT_DYNAMIC(grenObj, true);
                        SET_OBJECT_COLLISION(grenObj, true);
                        SET_OBJECT_RECORDS_COLLISIONS(grenObj, true);
                        SET_OBJECT_ROTATION(grenObj, cRot);
                    }
                    else
                    {
                        GET_OBJECT_SPEED(grenObj, out float objSpd);
                        APPLY_FORCE_TO_OBJECT(grenObj, 1, 0, grndForce, 3, 0, 0, 0, 1, 1, 1, 1);
                        if (objSpd > 0)
                        {
                            SET_OBJECT_ROTATION(grenObj, cRot.X, cRot.Y - 50, cRot.Z + 70);
                            cantFire = true;
                        }
                    }
                }

                if (HAS_OBJECT_COLLIDED_WITH_ANYTHING(grenObj) || (Main.gTimer >= (fTimer + fuseTime)))
                {
                    cantFire = false;
                    GET_OBJECT_COORDINATES(grenObj, out Vector3 gPos);
                    ADD_EXPLOSION(gPos.X, gPos.Y, gPos.Z, expType, 15, true, false, 1.0f);
                    CheckWitness(gPos, 30.0f, 2);
                    STOP_PTFX(trailFxID);
                    REMOVE_PTFX(trailFxID);
                    DELETE_OBJECT(ref grenObj);
                }
            }
        }
        private static void CheckWitness(Vector3 pos, float distance, uint wantedLvl)
        {
            foreach (var ped in PedHelper.PedHandles)
            {
                int pedHandle = ped.Value;

                if (!DOES_CHAR_EXIST(pedHandle))
                    continue;
                if (IS_CHAR_DEAD(pedHandle))
                    continue;

                GET_PED_TYPE(pedHandle, out uint pedType);

                if (pedType != (uint)ePedType.PED_TYPE_COP)
                    continue;

                GET_CHAR_COORDINATES(pedHandle, out Vector3 pedPos);
                GET_DISTANCE_BETWEEN_COORDS_3D(pos.X, pos.Y, pos.Z, pedPos.X, pedPos.Y, pedPos.Z, out float dist);
                if (dist > distance)
                    continue;

                ALTER_WANTED_LEVEL_NO_DROP((int)Main.PlayerIndex, wantedLvl);
                APPLY_WANTED_LEVEL_CHANGE_NOW((int)Main.PlayerIndex);
            }
        }
        private static void ProcessSaving()
        {
            if (DID_SAVE_COMPLETE_SUCCESSFULLY() && GET_IS_DISPLAYINGSAVEMESSAGE())
            {
                for (int i = 0; i < Main.numOfWeapIDs; i++)
                {
                    if (Main.savefileConfig.DoesSectionExists(i.ToString()))
                    {
                        GenHelp.WriteBooleanToINI(Main.savefileConfig, i.ToString() + "HasGrenadeLauncherUpgrade", attachmentUnlocks[i]);
                        GenHelp.WriteIntToINI(Main.savefileConfig, i.ToString() + "GrenadeLauncherAmmo", grenadeAmmo[i]);
                    }
                    if (Main.attachmentConfig.DoesSectionExists(i.ToString()))
                    {
                        GenHelp.WriteBooleanToINI(Main.attachmentConfig, i.ToString() + "HasGrenadeLauncherUpgrade", attachmentUnlocks[i]);
                        GenHelp.WriteIntToINI(Main.attachmentConfig, i.ToString() + "GrenadeLauncherAmmo", grenadeAmmo[i]);
                    }
                }
                Main.savefileConfig.Save();
                Main.attachmentConfig.Save();
            }
        }
    }
}