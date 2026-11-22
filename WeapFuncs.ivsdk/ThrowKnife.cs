using CCL.GTAIV;
using IVSDKDotNet;
using IVSDKDotNet.Enums;
using IVSDKDotNet.Native;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using WeapFuncs.ivsdk.Helpers;
using static IVSDKDotNet.Native.Natives;

// Credits to InfamousSabre for the OG Throwing Knives SHDN script.
namespace WeapFuncs.ivsdk
{
    public enum EKnifeState
    {
        InHand,
        Throwing,
        Thrown,
        Sticking,
        Stuck,
        Abandoned,
    }
    internal class ThrowKnife
    {
        // IniShit
        private static uint bodyDamage;
        private static uint limbDamage;
        private static uint headDamage;
        private static float spinSpd;
        private static bool detachDeath;
        private static bool usePickups;
        private static bool showGlow;

        // OtherShit
        private static uint propModel;

        public static List<CTKnife> knifeList = new List<CTKnife>();
        public static float throwingPower = 1f;
        public static float upperArmLength = 0.2884f;
        public static float foreArmLength = 0.2661f;
        public static float thighLength = 0.4157f;
        public static float calfLength = 0.4032f;
        public static float headWidth = 0.2f;
        public static float armWidth = 0.17f;
        public static float legWidth = 0.17f;
        public static float torsoWidth = 0.32f;
        public static void Init(SettingsFile settings)
        {
            bodyDamage = settings.GetUInteger("THROWING KNIVES", "BodyDamage", 10);
            limbDamage = settings.GetUInteger("THROWING KNIVES", "LimbDamage", 2);
            headDamage = settings.GetUInteger("THROWING KNIVES", "HeadDamage", 150);
            spinSpd = settings.GetFloat("THROWING KNIVES", "KnifeSpinSpeed", 20);

            detachDeath = settings.GetBoolean("THROWING KNIVES", "DislodgeOnDeath", true);
            usePickups = settings.GetBoolean("THROWING KNIVES", "ObjectPickup", false);
            showGlow = settings.GetBoolean("THROWING KNIVES", "ShowGlow", true);
        }
        public static void Tick()
        {
            //IVGame.ShowSubtitleMessage(Main.aAmmo.ToString() + IVWeaponInfo.GetWeaponInfo((uint)Main.currWeap).MaxAmmo.ToString());
            
            if (IVWeaponInfo.GetWeaponInfo((uint)Main.currWeap).WeaponSlot == 1 && Main.aAmmo > IVWeaponInfo.GetWeaponInfo((uint)Main.currWeap).MaxAmmo)
                SET_CHAR_AMMO(Main.PlayerHandle, Main.currWeap, (int)IVWeaponInfo.GetWeaponInfo((uint)Main.currWeap).MaxAmmo);
            ShowAmmo();
            ProcessTKnives();
            if (Main.currWeap == 3 && WeaponHelper.IsPressingAimButton() && IS_CONTROL_JUST_PRESSED(0, (int)GameKey.Action)
                && !isPlayerPickingUp() && !isPlayerThrowing())
                SwapToTKnife();
            else
            {
                if (IS_CONTROL_JUST_PRESSED(0, (int)GameKey.Action) && propModel == GET_HASH_KEY_2("w_knife"))
                    SwapToRKnife();
            }
        }
        public static void ShowAmmo()
        {
            if (Main.currWeap != 3)
                return;
            SET_TEXT_FONT(4);

            SET_TEXT_PROPORTIONAL(true);
            SET_TEXT_DRAW_BEFORE_FADE(true);
            SET_TEXT_EDGE(true, 10, 10, 10, 5);
            SET_TEXT_CENTRE(true);

            SET_TEXT_COLOUR(255, 255, 255, 255);
            SET_TEXT_SCALE(0.225f, 0.45f);

            DISPLAY_TEXT_WITH_NUMBER(0.934f, 0.3f, "NUMBER", Main.aAmmo);
        }
        public static void SwapToTKnife()
        {
            CLEAR_CHAR_TASKS(Main.PlayerHandle);
            CREATE_OBJECT(GET_HASH_KEY("w_knife"), Main.PlayerPos.X, Main.PlayerPos.Y, Main.PlayerPos.Z + 300, out int knifeObj, true);
            SET_OBJECT_AS_STEALABLE(knifeObj, true);
            if (Main.aAmmo > 1)
                ADD_AMMO_TO_CHAR(Main.PlayerHandle, 3, -1);
            else
                REMOVE_WEAPON_FROM_CHAR(Main.PlayerHandle, 3);

            GIVE_PED_PICKUP_OBJECT(Main.PlayerHandle, knifeObj, true);

            lock (knifeList)
                knifeList.Add(new CTKnife(knifeObj));
        }
        public static void SwapToRKnife()
        {
            if (HAS_CHAR_GOT_WEAPON(Main.PlayerHandle, 46))
                REMOVE_WEAPON_FROM_CHAR(Main.PlayerHandle, 46);
            if (!HAS_CHAR_GOT_WEAPON(Main.PlayerHandle, 3))
            {
                if (Main.currWeap == 0)
                    GIVE_WEAPON_TO_CHAR(Main.PlayerHandle, 3, 1, true);
                else
                    GIVE_DELAYED_WEAPON_TO_CHAR(Main.PlayerHandle, 3, 1, false);
            }
            else
                ADD_AMMO_TO_CHAR(Main.PlayerHandle, 3, 1);
        }
        public static void ProcessTKnives()
        {
            propModel = 0;
            if (DOES_OBJECT_EXIST(GET_OBJECT_PED_IS_HOLDING(Main.PlayerHandle)))
                GET_OBJECT_MODEL(GET_OBJECT_PED_IS_HOLDING(Main.PlayerHandle), out propModel);

            for (int i = 0; i < knifeList.Count; i++)
            {
                if (!DOES_OBJECT_EXIST(knifeList[i].Obj))
                    knifeList.RemoveAt(i);
                else
                {
                    int kObj = knifeList[i].Obj;

                    GET_KEY_FOR_CHAR_IN_ROOM(Main.PlayerHandle, out uint rKey);

                    if (knifeList[i].State == EKnifeState.InHand && !WeaponHelper.IsPressingAimButton() && !isPlayerThrowing() && !isPlayerPickingUp())
                    {
                        DELETE_OBJECT(ref kObj);
                        SwapToRKnife();
                        return;
                    }
                    if (GET_OBJECT_PED_IS_HOLDING(Main.PlayerHandle) == kObj && isPlayerThrowing() && propModel == GET_HASH_KEY_2("w_knife"))
                        knifeList[i].State = EKnifeState.Throwing;

                    else if (knifeList[i].State == EKnifeState.Throwing)
                    {
                        knifeList[i].State = EKnifeState.Thrown;
                        GET_CHAR_HEADING(Main.PlayerHandle, out float pHdng);
                        SET_OBJECT_HEADING(kObj, pHdng + 90);

                        SET_OBJECT_INITIAL_ROTATION_VELOCITY(kObj, 0.0f, spinSpd, 0.0f);
                    }
                    else if (propModel != GET_HASH_KEY_2("w_knife") && knifeList[i].State == EKnifeState.InHand)
                    {
                        DELETE_OBJECT(ref kObj);
                        return;
                    }

                    if (isPlayerPickingUp() && GET_OBJECT_PED_IS_HOLDING(Main.PlayerHandle) == kObj)
                    {
                        knifeList[i].State = EKnifeState.InHand;
                        knifeList[i].Victim = 0;
                    }

                    else
                    {
                        if (!LOCATE_CHAR_ANY_MEANS_OBJECT_3D(Main.PlayerHandle, kObj, 100, 100, 100, false))
                            DELETE_OBJECT(ref kObj);
                        else
                        {
                            if (detachDeath)
                                UnattachKnifeForPickup(i, kObj);
                            else
                            {
                                if (LOCATE_CHAR_ANY_MEANS_OBJECT_3D(Main.PlayerHandle, kObj, 1, 1, 2, false) && knifeList[i].State != EKnifeState.Thrown)
                                    UnattachKnifeForPickup(i, kObj);
                            }
                        }
                    }

                    if (DOES_OBJECT_EXIST(kObj))
                    {
                        if (knifeList[i].State == EKnifeState.Abandoned)
                        {
                            int wIndex = Main.weaponData.FindIndex(w => w.ID == 3);
                            if (showGlow)
                            {
                                Color colorGlow = Color.FromName("OrangeRed");
                                if (wIndex >= 0 && Main.pickupGlowEnable)
                                    colorGlow = Color.FromName(Main.weaponData[wIndex].Color);

                                GET_OBJECT_COORDINATES(kObj, out Vector3 objPos);
                                LightHelper.AddPointLight(objPos, colorGlow, 30.0f, 1.5f, true, UIntPtr.Zero);
                            }
                            if (!usePickups && LOCATE_CHAR_ANY_MEANS_OBJECT_3D(Main.PlayerHandle, kObj, 0.75f, 0.75f, 1.5f, false)
                                && (!HAS_CHAR_GOT_WEAPON(Main.PlayerHandle, 46) || IS_CONTROL_JUST_PRESSED(0, (int)GameKey.Action)))
                            {
                                DELETE_OBJECT(ref kObj);
                                if (wIndex >= 0)
                                {
                                    string weapPickSound = Main.weaponData[wIndex].PickupSound;
                                    PLAY_SOUND(-1, weapPickSound);
                                }
                                SwapToRKnife();
                            }
                        }
                        else if (knifeList[i].State == EKnifeState.Sticking)
                            ProcessAttachKnifeToPed(i, kObj);

                        else if (knifeList[i].State == EKnifeState.Thrown && !DOES_CHAR_EXIST(knifeList[i].Victim))
                            ProcessGetPedToAttach(i, kObj);
                    }
                }
            }
        }
        public static void ProcessGetPedToAttach(int i, int obj)
        {
            GET_OBJECT_SPEED(obj, out float objSpd);
            if (objSpd > 1)
            {
                foreach (var ped in PedHelper.PedHandles)
                {
                    int pedHandle = ped.Value;
                    if (!DOES_CHAR_EXIST(pedHandle)) continue;
                    if (!HAS_OBJECT_BEEN_DAMAGED_BY_CHAR(obj, pedHandle)) continue;
                    if (IS_CHAR_IN_ANY_CAR(pedHandle)) continue;

                    knifeList[i].Victim = pedHandle;
                    GET_OBJECT_VELOCITY(obj, out float vX, out float vY, out float vZ);
                    SET_OBJECT_COLLISION(obj, false);

                    uint bone = (uint)GetClosestBone(obj, pedHandle);

                    GET_OBJECT_COORDINATES(obj, out Vector3 kPos);
                    GET_PED_BONE_POSITION(pedHandle, (uint)bone, Vector3.Zero, out Vector3 bonePos);
                    FIRE_SINGLE_BULLET(kPos.X, kPos.Y, kPos.Z, bonePos.X, bonePos.Y, bonePos.Z, 20);

                    CANCEL_CURRENTLY_PLAYING_AMBIENT_SPEECH(pedHandle);
                    PANIC_SCREAM(pedHandle);
                    knifeList[i].Velo = new Vector3(vX, vY, vZ);
                    knifeList[i].Bone = bone;
                    ATTACH_OBJECT_TO_PED(obj, pedHandle, (uint)bone, Vector3.Zero, Vector3.Zero, 0);

                    knifeList[i].State = EKnifeState.Sticking;
                }
            }
            else
                knifeList[i].State = EKnifeState.Abandoned;
        }
        public static void ProcessAttachKnifeToPed(int i, int obj)
        {
            Vector3 origOff = GetAttachOffset(obj, knifeList[i].Velo, knifeList[i].Victim);
            Vector3 attachRot = GetAttachRotation(origOff);
            Vector3 attachOff = Vector3.Add(origOff, GetBoneOffset(knifeList[i].Victim, (eBone)knifeList[i].Bone, obj));

            Vector3 rotDeg = new Vector3(Helper.RadianToDegree(attachRot.X), Helper.RadianToDegree(attachRot.Y), Helper.RadianToDegree(attachRot.Z));

            ATTACH_OBJECT_TO_PED(obj, knifeList[i].Victim, knifeList[i].Bone, attachOff, attachRot, 0);

            uint pedDmg = 0;

            for (int b = 0; b < PedBones().Count(); b++)
            {
                if (knifeList[i].Bone == (uint)PedBones()[b])
                {
                    if (b < 2)
                        pedDmg = headDamage;
                    else if (b > 8)
                        pedDmg = limbDamage;
                    else
                        pedDmg = bodyDamage;
                    break;
                }
            }

            GET_CHAR_HEALTH(knifeList[i].Victim, out uint health);
            SET_CHAR_HEALTH(knifeList[i].Victim, health - pedDmg);
            CLEAR_OBJECT_LAST_DAMAGE_ENTITY(obj);

            knifeList[i].State = EKnifeState.Stuck;
        }
        public static void UnattachKnifeForPickup(int i, int obj)
        {
            if (DOES_CHAR_EXIST(knifeList[i].Victim) && IS_CHAR_INJURED(knifeList[i].Victim))
            {
                if (IS_OBJECT_ATTACHED(obj))
                {
                    DETACH_OBJECT(obj, true);
                    SET_OBJECT_COLLISION(obj, true);
                    SET_OBJECT_DYNAMIC(obj, true);
                }

                APPLY_FORCE_TO_OBJECT(obj, 3, new Vector3(0, 0, 0.01f * Main.frameTime), Vector3.Zero, 0, 0, 1, 1);

                knifeList[i].State = EKnifeState.Abandoned;
            }
        }
        public static eBone[] PedBones()
        {
            eBone[] anims = new eBone[] { eBone.BONE_HEAD, eBone.BONE_NECK, eBone.BONE_SPINE, eBone.BONE_SPINE1, eBone.BONE_SPINE2, eBone.BONE_SPINE3, eBone.BONE_PELVIS, eBone.BONE_LEFT_CLAVICLE,
                eBone.BONE_RIGHT_CLAVICLE, eBone.BONE_LEFT_CALF, eBone.BONE_LEFT_FOREARM, eBone.BONE_LEFT_THIGH, eBone.BONE_LEFT_UPPERARM, eBone.BONE_RIGHT_CALF, eBone.BONE_RIGHT_FOREARM,
                eBone.BONE_RIGHT_THIGH, eBone.BONE_RIGHT_UPPERARM};

            return anims;
        }
        public static eBone GetClosestBone(int obj, int ped)
        {
            eBone closestBone = eBone.BONE_ROOT;
            float num1 = 100f;
            GET_OBJECT_COORDINATES(obj, out Vector3 objPos);
            Vector3 bonePos;
            float num2;

            foreach (eBone pedBone in PedBones())
            {
                GET_PED_BONE_POSITION(ped, (uint)pedBone, Vector3.Zero, out bonePos);
                num2 = Math.Abs((objPos - bonePos).Length());
                if (num2 < num1)
                {
                    closestBone = pedBone;
                    num1 = num2;
                }
            }
            return closestBone;
        }
        public static Vector3 GetBoneOffset(int ped, eBone bone, int obj)
        {
            uint bone1 = (uint)bone;
            if (bone1 <= 1203)
            {
                switch (bone1 - 417)
                {
                    case 0:
                        break;
                    case 1:
                        return new Vector3(GetLengthPosition(ped, bone, (eBone)419, obj, thighLength), 0.0f, 0.0f);
                    case 2:
                        return new Vector3(GetLengthPosition(ped, bone, (eBone)420, obj, calfLength), 0.0f, 0.0f);
                    case 3:
                    case 4:
                    case 5:
                        goto defaultOff;
                    case 6:
                        return new Vector3(GetLengthPosition(ped, bone, (eBone)424, obj, thighLength), 0.0f, 0.0f);
                    case 7:
                        return new Vector3(GetLengthPosition(ped, bone, (eBone)425, obj, calfLength), 0.0f, 0.0f);
                    default:
                        switch (bone1 - 1202)
                        {
                            case 0:
                            case 1:
                                break;
                            default:
                                goto defaultOff;
                        }
                        break;
                }
            }
            else
            {
                switch (bone1 - 1217)
                {
                    case 0:
                        return new Vector3(GetLengthPosition(ped, bone, (eBone)1218, obj, upperArmLength), 0.0f, 0.0f);
                    case 1:
                        return new Vector3(GetLengthPosition(ped, bone, (eBone)1219, obj, foreArmLength), 0.0f, 0.0f);
                    default:
                        switch (bone1 - 1224)
                        {
                            case 0:
                                return new Vector3(GetLengthPosition(ped, bone, (eBone)1225, obj, upperArmLength), 0.0f, 0.0f);
                            case 1:
                                return new Vector3(GetLengthPosition(ped, bone, (eBone)1232, obj, foreArmLength), 0.0f, 0.0f);
                            default:
                                switch (bone1 - 13984)
                                {
                                    case 0:
                                    case 1:
                                        break;
                                    default:
                                        goto defaultOff;
                                }
                                break;
                        }
                        break;
                }
            }
            return new Vector3(0.0f, 0.1f, 0.0f);
        defaultOff:
            return Vector3.Zero;
        }
        public static Quaternion LookRotation(Vector3 forward, Vector3 up)
        {
            forward = Vector3.Normalize(forward);

            Vector3 right = Vector3.Normalize(Vector3.Cross(up, forward));
            Vector3 correctedUp = Vector3.Cross(forward, right);

            Matrix4x4 matrix = new Matrix4x4(right.X, right.Y, right.Z, 0f,
                correctedUp.X, correctedUp.Y, correctedUp.Z, 0f,
                forward.X, forward.Y, forward.Z, 0f,
                0f, 0f, 0f, 1f);

            return Quaternion.CreateFromRotationMatrix(matrix);
        }
        public static Vector3 GetAttachRotation(Vector3 ori)
        {
            Quaternion newQuat = LookRotation(Vector3.Multiply(ori, -1f), Vector3.UnitZ);

            Vector3 rotation = GenHelp.QuaternionToRotation(newQuat.X, newQuat.Y, newQuat.Z, newQuat.W);
            return new Vector3(Helper.DegreeToRadian(rotation.X),
                Helper.DegreeToRadian(rotation.Y),
                Helper.DegreeToRadian(rotation.Z));
        }
        public static Vector3 GetAttachOffset(int obj, Vector3 velo, int ped)
        {
            eBone closestBone = GetClosestBone(obj, ped);
            Quaternion identity = Quaternion.Identity;
            Vector3 zero = Vector3.Zero;
            GET_OBJECT_COORDINATES(obj, out Vector3 position);
            GET_PED_BONE_POSITION(ped, (uint)closestBone, Vector3.Zero, out Vector3 bonePosition);

            GET_OBJECT_QUATERNION(obj, out float qX, out float qY, out float qZ, out float qW);
            Quaternion rotationQuaternion = new Quaternion(qX, qY, qZ, qW);
            DETACH_OBJECT(obj, true);
            Vector3 attachOffset = Vector3.Transform(Vector3.Multiply(Vector3.Normalize(velo), -GetBoneWidth(closestBone)),
                Quaternion.Normalize(Quaternion.Inverse(rotationQuaternion)));

            return attachOffset;
        }
        public static float GetBoneWidth(eBone bone)
        {
            int bone1 = (int)bone;
            if (bone1 <= 1205)
            {
                switch (bone1 - 417)
                {
                    case 0:
                        break;
                    case 1:
                    case 2:
                    case 6:
                    case 7:
                        return legWidth;
                    case 3:
                    case 4:
                    case 5:
                        goto defaultWidth;
                    default:
                        switch (bone1 - 1202)
                        {
                            case 0:
                            case 1:
                                break;
                            case 2:
                            case 3:
                                return headWidth;
                            default:
                                goto defaultWidth;
                        }
                        break;
                }
            }
            else
            {
                switch (bone1 - 1216)
                {
                    case 0:
                    case 1:
                    case 2:
                    case 7:
                    case 8:
                    case 9:
                        return armWidth;
                    case 3:
                    case 4:
                    case 5:
                    case 6:
                        goto defaultWidth;
                    default:
                        switch (bone1 - 13984)
                        {
                            case 0:
                            case 1:
                                break;
                            default:
                                goto defaultWidth;
                        }
                        break;
                }
            }
            return torsoWidth;
        defaultWidth:
            return 0.2f;
        }
        public static float GetLengthPosition(int ped, eBone bone1, eBone bone2, int obj, float maxPos)
        {
            int num1 = 10;
            float num2 = 1f;
            float num3 = 0.0f;
            GET_PED_BONE_POSITION(ped, (uint)bone1, Vector3.Zero, out Vector3 bonePosition1);
            GET_PED_BONE_POSITION(ped, (uint)bone2, Vector3.Zero, out Vector3 bonePosition2);

            for (int index = 0; index < num1; ++index)
            {
                Vector3 position;
                GET_OBJECT_COORDINATES(obj, out position);
                double num4 = (double)Vector3.Distance(position, Vector3.Lerp(bonePosition1, bonePosition2, num3));
                double num5 = (double)Vector3.Distance(position, Vector3.Lerp(bonePosition1, bonePosition2, num2));
                if (num4 < num5)
                    num2 = (float)(((double)num3 + (double)num2) * 0.5);
                double num6 = (double)Vector3.Distance(position, Vector3.Lerp(bonePosition1, bonePosition2, num3));
                double num7 = (double)Vector3.Distance(position, Vector3.Lerp(bonePosition1, bonePosition2, num2));
                if (num6 > num7)
                    num3 = (float)(((double)num3 + (double)num2) * 0.5);
            }
            return maxPos * (float)(((double)num3 + (double)num2) * 0.5);
        }
        public static bool isPlayerPickingUp() => IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "pickup_object", "pickup_high")
            || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "pickup_object", "pickup_med")
            || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "pickup_object", "pickup_low");
        public static bool isPlayerThrowing() => IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "throw_grenade", "grenade_throw_short")
            || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "cover_l_high_corner", "throw_molotov") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "cover_l_low_centre", "throw_molotov")
            || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "cover_l_low_corner", "throw_molotov") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "cover_r_high_corner", "throw_molotov")
            || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "cover_r_low_centre", "throw_molotov") || IS_CHAR_PLAYING_ANIM(Main.PlayerHandle, "cover_r_low_corner", "throw_molotov");
    }
    public class CTKnife
    {
        public int Victim;
        public int Obj;
        public Vector3 Velo;
        public uint Bone;
        public EKnifeState State;
        public CTKnife(int obj)
        {
            Obj = obj;
            State = EKnifeState.InHand;
        }
    }
}
