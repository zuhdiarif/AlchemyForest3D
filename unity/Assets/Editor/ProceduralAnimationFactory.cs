using System;
using System.Collections.Generic;
using System.IO;
using AlchemyForest.Procedural;
using UnityEditor;
using UnityEngine;

public static class ProceduralAnimationFactory
{
    public static Dictionary<string, AnimationClip> BakeCharacterClips(string characterName)
    {
        ProceduralAssetBaker.EnsureDirectories();
        string charAnimDir = ProceduralAssetBaker.AnimationsDir + "/" + characterName;
        if (!AssetDatabase.IsValidFolder(charAnimDir))
        {
            AssetDatabase.CreateFolder(ProceduralAssetBaker.AnimationsDir, characterName);
        }

        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
        switch (characterName)
        {
            case "Alchemist":
                BakeAlchemistClips(charAnimDir, clips);
                break;
            case "Enemy_SporeSlime":
                BakeSlimeClips(charAnimDir, clips);
                break;
            case "Enemy_MireBeetle":
                BakeBeetleClips(charAnimDir, clips);
                break;
            case "Enemy_ShadowWolf":
                BakeWolfClips(charAnimDir, clips);
                break;
            case "Enemy_StoneGolem":
                BakeGolemClips(charAnimDir, clips);
                break;
            case "NPC_Merchant":
                BakeMerchantClips(charAnimDir, clips);
                break;
            case "Morph_Frog":
                BakeFrogClips(charAnimDir, clips);
                break;
        }

        AssetDatabase.SaveAssets();
        return clips;
    }

    private static AnimationClip BeginClip(string charAnimDir, string clipName)
    {
        string path = charAnimDir + "/" + clipName + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            clip.name = clipName;
            clip.frameRate = 30.0f;
            AssetDatabase.CreateAsset(clip, path);
        }
        else
        {
            clip.ClearCurves();
            clip.name = clipName;
            clip.frameRate = 30.0f;
        }
        return clip;
    }

    private static void FinishClip(AnimationClip clip, bool loop, Dictionary<string, AnimationClip> dict)
    {
        clip.EnsureQuaternionContinuity();
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        dict[clip.name] = clip;
    }

    private static void SetRot(AnimationClip clip, string path, float[] times, params Vector3[] eulers)
    {
        int n = times.Length;
        Keyframe[] kx = new Keyframe[n];
        Keyframe[] ky = new Keyframe[n];
        Keyframe[] kz = new Keyframe[n];
        Keyframe[] kw = new Keyframe[n];

        for (int i = 0; i < n; i++)
        {
            Quaternion q = Quaternion.Euler(eulers[i]);
            if (i > 0)
            {
                Quaternion prev = new Quaternion(kx[i - 1].value, ky[i - 1].value, kz[i - 1].value, kw[i - 1].value);
                if (Quaternion.Dot(prev, q) < 0.0f)
                {
                    q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                }
            }
            kx[i] = new Keyframe(times[i], q.x);
            ky[i] = new Keyframe(times[i], q.y);
            kz[i] = new Keyframe(times[i], q.z);
            kw[i] = new Keyframe(times[i], q.w);
        }

        clip.SetCurve(path, typeof(Transform), "localRotation.x", new AnimationCurve(kx));
        clip.SetCurve(path, typeof(Transform), "localRotation.y", new AnimationCurve(ky));
        clip.SetCurve(path, typeof(Transform), "localRotation.z", new AnimationCurve(kz));
        clip.SetCurve(path, typeof(Transform), "localRotation.w", new AnimationCurve(kw));
    }

    private static void SetPos(AnimationClip clip, string path, float[] times, params Vector3[] positions)
    {
        int n = times.Length;
        Keyframe[] kx = new Keyframe[n];
        Keyframe[] ky = new Keyframe[n];
        Keyframe[] kz = new Keyframe[n];
        for (int i = 0; i < n; i++)
        {
            kx[i] = new Keyframe(times[i], positions[i].x);
            ky[i] = new Keyframe(times[i], positions[i].y);
            kz[i] = new Keyframe(times[i], positions[i].z);
        }
        clip.SetCurve(path, typeof(Transform), "localPosition.x", new AnimationCurve(kx));
        clip.SetCurve(path, typeof(Transform), "localPosition.y", new AnimationCurve(ky));
        clip.SetCurve(path, typeof(Transform), "localPosition.z", new AnimationCurve(kz));
    }

    private static void SetScale(AnimationClip clip, string path, float[] times, params Vector3[] scales)
    {
        int n = times.Length;
        Keyframe[] kx = new Keyframe[n];
        Keyframe[] ky = new Keyframe[n];
        Keyframe[] kz = new Keyframe[n];
        for (int i = 0; i < n; i++)
        {
            kx[i] = new Keyframe(times[i], scales[i].x);
            ky[i] = new Keyframe(times[i], scales[i].y);
            kz[i] = new Keyframe(times[i], scales[i].z);
        }
        clip.SetCurve(path, typeof(Transform), "localScale.x", new AnimationCurve(kx));
        clip.SetCurve(path, typeof(Transform), "localScale.y", new AnimationCurve(ky));
        clip.SetCurve(path, typeof(Transform), "localScale.z", new AnimationCurve(kz));
    }

    private static void BakeAlchemistClips(string dir, Dictionary<string, AnimationClip> dict)
    {
        const string hips = "Alch_Armature/Root/Hips";
        const string legL = hips + "/Leg.L";
        const string footL = legL + "/Foot.L";
        const string legR = hips + "/Leg.R";
        const string footR = legR + "/Foot.R";
        const string spine = hips + "/Spine";
        const string scarf = spine + "/ScarfTail";
        const string satchel = spine + "/Satchel";
        const string head = spine + "/Neck/Head";
        const string hatTip = head + "/HatBase/HatTip";
        const string upL = spine + "/UpperArm.L";
        const string loL = upL + "/LowerArm.L";
        const string handL = loL + "/Hand.L";
        const string upR = spine + "/UpperArm.R";
        const string loR = upR + "/LowerArm.R";
        float hy = ProceduralCharacterFactory.AlchemistHipsY;

        float[] tLoop3 = { 0.0f, 0.7f, 1.4f };
        AnimationClip idle = BeginClip(dir, "Idle");
        SetPos(idle, hips, tLoop3, new Vector3(0.0f, hy, 0.0f), new Vector3(0.0f, hy + 0.014f, 0.0f), new Vector3(0.0f, hy, 0.0f));
        SetRot(idle, spine, tLoop3, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(2.0f, 0.0f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(idle, head, tLoop3, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(-2.5f, 3.0f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(idle, hatTip, tLoop3, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(3.0f, 0.0f, 4.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(idle, scarf, tLoop3, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(6.0f, 0.0f, 3.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(idle, upL, tLoop3, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(-3.0f, 0.0f, -2.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(idle, upR, tLoop3, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(3.0f, 0.0f, 2.0f), new Vector3(0.0f, 0.0f, 0.0f));
        FinishClip(idle, true, dict);

        BakeAlchemistGait(dir, dict, "Walk", 0.68f, 30.0f, 20.0f, 6.0f, 0.028f, hips, legL, footL, legR, footR, spine, scarf, hatTip, head, upL, loL, upR, loR, hy);
        BakeAlchemistGait(dir, dict, "Run", 0.44f, 48.0f, 34.0f, 14.0f, 0.044f, hips, legL, footL, legR, footR, spine, scarf, hatTip, head, upL, loL, upR, loR, hy);

        float[] tFall = { 0.0f, 0.25f, 0.50f };
        AnimationClip fall = BeginClip(dir, "Fall");
        SetPos(fall, hips, tFall, new Vector3(0.0f, hy + 0.02f, 0.0f), new Vector3(0.0f, hy, 0.0f), new Vector3(0.0f, hy + 0.02f, 0.0f));
        SetRot(fall, spine, tFall, new Vector3(-6.0f, 0.0f, 0.0f), new Vector3(-8.0f, 0.0f, 0.0f), new Vector3(-6.0f, 0.0f, 0.0f));
        SetRot(fall, legL, tFall, new Vector3(-24.0f, 0.0f, 0.0f), new Vector3(-16.0f, 0.0f, 0.0f), new Vector3(-24.0f, 0.0f, 0.0f));
        SetRot(fall, legR, tFall, new Vector3(14.0f, 0.0f, 0.0f), new Vector3(22.0f, 0.0f, 0.0f), new Vector3(14.0f, 0.0f, 0.0f));
        SetRot(fall, upL, tFall, new Vector3(-30.0f, 0.0f, -65.0f), new Vector3(-20.0f, 0.0f, -72.0f), new Vector3(-30.0f, 0.0f, -65.0f));
        SetRot(fall, upR, tFall, new Vector3(-30.0f, 0.0f, 65.0f), new Vector3(-20.0f, 0.0f, 72.0f), new Vector3(-30.0f, 0.0f, 65.0f));
        SetRot(fall, hatTip, tFall, new Vector3(-18.0f, 0.0f, 0.0f), new Vector3(-24.0f, 0.0f, 4.0f), new Vector3(-18.0f, 0.0f, 0.0f));
        SetRot(fall, scarf, tFall, new Vector3(-38.0f, 0.0f, 0.0f), new Vector3(-48.0f, 0.0f, 0.0f), new Vector3(-38.0f, 0.0f, 0.0f));
        FinishClip(fall, true, dict);

        float[] tJump = { 0.0f, 0.12f, 0.34f, 0.50f };
        AnimationClip jump = BeginClip(dir, "Jump");
        SetPos(jump, hips, tJump, new Vector3(0.0f, hy - 0.06f, 0.0f), new Vector3(0.0f, hy + 0.06f, 0.0f), new Vector3(0.0f, hy + 0.04f, 0.0f), new Vector3(0.0f, hy, 0.0f));
        SetRot(jump, spine, tJump, new Vector3(10.0f, 0.0f, 0.0f), new Vector3(-8.0f, 0.0f, 0.0f), new Vector3(-4.0f, 0.0f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(jump, legL, tJump, new Vector3(-32.0f, 0.0f, 0.0f), new Vector3(-18.0f, 0.0f, 0.0f), new Vector3(-12.0f, 0.0f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(jump, legR, tJump, new Vector3(-28.0f, 0.0f, 0.0f), new Vector3(12.0f, 0.0f, 0.0f), new Vector3(8.0f, 0.0f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(jump, upL, tJump, new Vector3(16.0f, 0.0f, -15.0f), new Vector3(-40.0f, 0.0f, -45.0f), new Vector3(-24.0f, 0.0f, -30.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(jump, upR, tJump, new Vector3(16.0f, 0.0f, 15.0f), new Vector3(-40.0f, 0.0f, 45.0f), new Vector3(-24.0f, 0.0f, 30.0f), new Vector3(0.0f, 0.0f, 0.0f));
        FinishClip(jump, false, dict);

        float[] tDash = { 0.0f, 0.08f, 0.24f, 0.34f };
        AnimationClip dash = BeginClip(dir, "Dash");
        SetPos(dash, hips, tDash, new Vector3(0.0f, hy - 0.05f, 0.0f), new Vector3(0.0f, hy - 0.04f, 0.05f), new Vector3(0.0f, hy - 0.02f, 0.02f), new Vector3(0.0f, hy, 0.0f));
        SetRot(dash, spine, tDash, new Vector3(18.0f, 0.0f, 0.0f), new Vector3(32.0f, 0.0f, 0.0f), new Vector3(20.0f, 0.0f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(dash, upL, tDash, new Vector3(24.0f, 0.0f, 0.0f), new Vector3(52.0f, 0.0f, -14.0f), new Vector3(32.0f, 0.0f, -8.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(dash, upR, tDash, new Vector3(24.0f, 0.0f, 0.0f), new Vector3(52.0f, 0.0f, 14.0f), new Vector3(32.0f, 0.0f, 8.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(dash, scarf, tDash, new Vector3(12.0f, 0.0f, 0.0f), new Vector3(48.0f, 0.0f, 0.0f), new Vector3(28.0f, 0.0f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(dash, hatTip, tDash, new Vector3(10.0f, 0.0f, 0.0f), new Vector3(26.0f, 0.0f, 0.0f), new Vector3(14.0f, 0.0f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f));
        FinishClip(dash, false, dict);

        float[] tHurt = { 0.0f, 0.08f, 0.24f, 0.36f };
        AnimationClip hurt = BeginClip(dir, "Hurt");
        SetPos(hurt, hips, tHurt, new Vector3(0.0f, hy, 0.0f), new Vector3(0.0f, hy - 0.03f, -0.05f), new Vector3(0.0f, hy - 0.01f, -0.02f), new Vector3(0.0f, hy, 0.0f));
        SetRot(hurt, spine, tHurt, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(-22.0f, 0.0f, 8.0f), new Vector3(-10.0f, 0.0f, 4.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(hurt, head, tHurt, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(-16.0f, -10.0f, 0.0f), new Vector3(-6.0f, 0.0f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(hurt, upL, tHurt, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(-24.0f, 0.0f, -26.0f), new Vector3(-10.0f, 0.0f, -12.0f), new Vector3(0.0f, 0.0f, 0.0f));
        SetRot(hurt, upR, tHurt, new Vector3(0.0f, 0.0f, 0.0f), new Vector3(-24.0f, 0.0f, 26.0f), new Vector3(-10.0f, 0.0f, 12.0f), new Vector3(0.0f, 0.0f, 0.0f));
        FinishClip(hurt, false, dict);

        float[] tGather = { 0.0f, 0.18f, 0.42f, 0.65f };
        AnimationClip gather = BeginClip(dir, "Gather");
        SetPos(gather, hips, tGather, new Vector3(0.0f, hy, 0.0f), new Vector3(0.0f, hy - 0.12f, 0.0f), new Vector3(0.0f, hy - 0.10f, 0.0f), new Vector3(0.0f, hy, 0.0f));
        SetRot(gather, legL, tGather, Vector3.zero, new Vector3(-42.0f, 0.0f, 0.0f), new Vector3(-36.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(gather, legR, tGather, Vector3.zero, new Vector3(-42.0f, 0.0f, 0.0f), new Vector3(-36.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(gather, spine, tGather, Vector3.zero, new Vector3(36.0f, -10.0f, 0.0f), new Vector3(28.0f, 8.0f, 0.0f), Vector3.zero);
        SetRot(gather, upR, tGather, Vector3.zero, new Vector3(-55.0f, 0.0f, 12.0f), new Vector3(-40.0f, 0.0f, 6.0f), Vector3.zero);
        SetRot(gather, loR, tGather, Vector3.zero, new Vector3(-30.0f, 0.0f, 0.0f), new Vector3(-16.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(gather, false, dict);

        float[] tMine = { 0.0f, 0.14f, 0.28f, 0.48f };
        AnimationClip mine = BeginClip(dir, "MineStrike");
        SetRot(mine, spine, tMine, Vector3.zero, new Vector3(-14.0f, -18.0f, 0.0f), new Vector3(30.0f, 22.0f, 0.0f), Vector3.zero);
        SetRot(mine, upL, tMine, Vector3.zero, new Vector3(-125.0f, 0.0f, -16.0f), new Vector3(26.0f, 12.0f, -8.0f), Vector3.zero);
        SetRot(mine, loL, tMine, Vector3.zero, new Vector3(-38.0f, 0.0f, 0.0f), new Vector3(-12.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(mine, handL, tMine, Vector3.zero, new Vector3(-20.0f, 0.0f, 0.0f), new Vector3(34.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(mine, false, dict);

        float[] tBrew = { 0.0f, 0.45f, 0.90f, 1.35f, 1.80f };
        AnimationClip brew = BeginClip(dir, "Brew");
        SetRot(brew, spine, tBrew, new Vector3(12.0f, 0.0f, 0.0f), new Vector3(14.0f, -8.0f, 0.0f), new Vector3(12.0f, 0.0f, 0.0f), new Vector3(14.0f, 8.0f, 0.0f), new Vector3(12.0f, 0.0f, 0.0f));
        SetRot(brew, upL, tBrew, new Vector3(-52.0f, -12.0f, 0.0f), new Vector3(-56.0f, 14.0f, 0.0f), new Vector3(-44.0f, 18.0f, 0.0f), new Vector3(-48.0f, -10.0f, 0.0f), new Vector3(-52.0f, -12.0f, 0.0f));
        SetRot(brew, loL, tBrew, new Vector3(-38.0f, 0.0f, 0.0f), new Vector3(-32.0f, 0.0f, 0.0f), new Vector3(-42.0f, 0.0f, 0.0f), new Vector3(-34.0f, 0.0f, 0.0f), new Vector3(-38.0f, 0.0f, 0.0f));
        SetRot(brew, upR, tBrew, new Vector3(-36.0f, 0.0f, 14.0f), new Vector3(-30.0f, 0.0f, 10.0f), new Vector3(-36.0f, 0.0f, 14.0f), new Vector3(-40.0f, 0.0f, 18.0f), new Vector3(-36.0f, 0.0f, 14.0f));
        SetRot(brew, hatTip, tBrew, Vector3.zero, new Vector3(4.0f, 0.0f, 5.0f), Vector3.zero, new Vector3(4.0f, 0.0f, -5.0f), Vector3.zero);
        FinishClip(brew, true, dict);

        float[] tKo = { 0.0f, 0.25f, 0.60f };
        AnimationClip ko = BeginClip(dir, "Knockout");
        SetPos(ko, hips, tKo, new Vector3(0.0f, hy, 0.0f), new Vector3(0.0f, hy - 0.14f, -0.06f), new Vector3(0.0f, hy - 0.22f, -0.14f));
        SetRot(ko, hips, tKo, Vector3.zero, new Vector3(-45.0f, 0.0f, 8.0f), new Vector3(-84.0f, 0.0f, 12.0f));
        SetRot(ko, spine, tKo, Vector3.zero, new Vector3(-12.0f, 0.0f, 0.0f), new Vector3(-16.0f, 0.0f, 0.0f));
        SetRot(ko, upL, tKo, Vector3.zero, new Vector3(0.0f, 0.0f, -40.0f), new Vector3(12.0f, 0.0f, -68.0f));
        SetRot(ko, upR, tKo, Vector3.zero, new Vector3(0.0f, 0.0f, 40.0f), new Vector3(12.0f, 0.0f, 68.0f));
        FinishClip(ko, false, dict);

        float[] tAim = { 0.0f, 0.4f, 0.8f };
        AnimationClip aim = BeginClip(dir, "AimThrow");
        SetRot(aim, spine, tAim, new Vector3(4.0f, -22.0f, 0.0f), new Vector3(6.0f, -24.0f, 0.0f), new Vector3(4.0f, -22.0f, 0.0f));
        SetRot(aim, upR, tAim, new Vector3(-115.0f, -20.0f, 18.0f), new Vector3(-120.0f, -22.0f, 18.0f), new Vector3(-115.0f, -20.0f, 18.0f));
        SetRot(aim, loR, tAim, new Vector3(-52.0f, 0.0f, 0.0f), new Vector3(-56.0f, 0.0f, 0.0f), new Vector3(-52.0f, 0.0f, 0.0f));
        SetRot(aim, upL, tAim, new Vector3(-28.0f, 16.0f, -18.0f), new Vector3(-32.0f, 18.0f, -18.0f), new Vector3(-28.0f, 16.0f, -18.0f));
        SetRot(aim, head, tAim, new Vector3(-4.0f, 22.0f, 0.0f), new Vector3(-6.0f, 24.0f, 0.0f), new Vector3(-4.0f, 22.0f, 0.0f));
        FinishClip(aim, true, dict);

        float[] tThrow = { 0.0f, 0.12f, 0.28f, 0.42f };
        AnimationClip thr = BeginClip(dir, "Throw");
        SetRot(thr, spine, tThrow, new Vector3(4.0f, -24.0f, 0.0f), new Vector3(18.0f, 28.0f, 0.0f), new Vector3(14.0f, 22.0f, 0.0f), Vector3.zero);
        SetRot(thr, upR, tThrow, new Vector3(-120.0f, -22.0f, 18.0f), new Vector3(-34.0f, 16.0f, 8.0f), new Vector3(-18.0f, 12.0f, 4.0f), Vector3.zero);
        SetRot(thr, loR, tThrow, new Vector3(-56.0f, 0.0f, 0.0f), new Vector3(-6.0f, 0.0f, 0.0f), new Vector3(-4.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(thr, scarf, tThrow, Vector3.zero, new Vector3(26.0f, -14.0f, 0.0f), new Vector3(14.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(thr, false, dict);

        float[] tDrink = { 0.0f, 0.18f, 0.46f, 0.68f };
        AnimationClip drink = BeginClip(dir, "Drink");
        SetRot(drink, spine, tDrink, Vector3.zero, new Vector3(-8.0f, -6.0f, 0.0f), new Vector3(-12.0f, -6.0f, 0.0f), Vector3.zero);
        SetRot(drink, head, tDrink, Vector3.zero, new Vector3(-18.0f, 0.0f, 0.0f), new Vector3(-24.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(drink, upR, tDrink, Vector3.zero, new Vector3(-76.0f, 16.0f, 12.0f), new Vector3(-84.0f, 20.0f, 10.0f), Vector3.zero);
        SetRot(drink, loR, tDrink, Vector3.zero, new Vector3(-82.0f, 0.0f, 0.0f), new Vector3(-92.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(drink, false, dict);

        float[] tCoat = { 0.0f, 0.18f, 0.44f, 0.64f };
        AnimationClip coat = BeginClip(dir, "CoatBlade");
        SetRot(coat, spine, tCoat, Vector3.zero, new Vector3(8.0f, 10.0f, 0.0f), new Vector3(10.0f, -12.0f, 0.0f), Vector3.zero);
        SetRot(coat, upL, tCoat, Vector3.zero, new Vector3(-46.0f, -24.0f, -8.0f), new Vector3(-46.0f, -24.0f, -8.0f), Vector3.zero);
        SetRot(coat, loL, tCoat, Vector3.zero, new Vector3(-42.0f, 0.0f, 0.0f), new Vector3(-42.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(coat, upR, tCoat, Vector3.zero, new Vector3(-62.0f, 24.0f, 0.0f), new Vector3(-44.0f, 36.0f, -12.0f), Vector3.zero);
        SetRot(coat, loR, tCoat, Vector3.zero, new Vector3(-48.0f, 0.0f, 0.0f), new Vector3(-18.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(coat, false, dict);

        float[] tAtk = { 0.0f, 0.10f, 0.24f, 0.40f };
        AnimationClip atk1 = BeginClip(dir, "Attack1");
        SetRot(atk1, spine, tAtk, Vector3.zero, new Vector3(8.0f, -24.0f, 0.0f), new Vector3(14.0f, 34.0f, 0.0f), Vector3.zero);
        SetRot(atk1, upL, tAtk, Vector3.zero, new Vector3(-34.0f, 44.0f, -45.0f), new Vector3(-46.0f, -62.0f, -18.0f), Vector3.zero);
        SetRot(atk1, loL, tAtk, Vector3.zero, new Vector3(-36.0f, 0.0f, 0.0f), new Vector3(-12.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(atk1, handL, tAtk, Vector3.zero, new Vector3(10.0f, 0.0f, -18.0f), new Vector3(38.0f, -22.0f, 14.0f), Vector3.zero);
        SetRot(atk1, satchel, tAtk, Vector3.zero, new Vector3(0.0f, 0.0f, -12.0f), new Vector3(0.0f, 0.0f, 16.0f), Vector3.zero);
        FinishClip(atk1, false, dict);

        AnimationClip atk2 = BeginClip(dir, "Attack2");
        SetRot(atk2, spine, tAtk, Vector3.zero, new Vector3(12.0f, 32.0f, 0.0f), new Vector3(14.0f, -34.0f, 0.0f), Vector3.zero);
        SetRot(atk2, upL, tAtk, Vector3.zero, new Vector3(-42.0f, -58.0f, -18.0f), new Vector3(-38.0f, 52.0f, -52.0f), Vector3.zero);
        SetRot(atk2, loL, tAtk, Vector3.zero, new Vector3(-28.0f, 0.0f, 0.0f), new Vector3(-10.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(atk2, handL, tAtk, Vector3.zero, new Vector3(24.0f, -16.0f, 0.0f), new Vector3(34.0f, 18.0f, -18.0f), Vector3.zero);
        FinishClip(atk2, false, dict);

        float[] tAtk3 = { 0.0f, 0.14f, 0.30f, 0.48f };
        AnimationClip atk3 = BeginClip(dir, "Attack3");
        SetRot(atk3, spine, tAtk3, Vector3.zero, new Vector3(-16.0f, -14.0f, 0.0f), new Vector3(28.0f, 20.0f, 0.0f), Vector3.zero);
        SetRot(atk3, upL, tAtk3, Vector3.zero, new Vector3(-135.0f, 0.0f, -20.0f), new Vector3(28.0f, -26.0f, -12.0f), Vector3.zero);
        SetRot(atk3, loL, tAtk3, Vector3.zero, new Vector3(-34.0f, 0.0f, 0.0f), new Vector3(-8.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(atk3, handL, tAtk3, Vector3.zero, new Vector3(-24.0f, 0.0f, 0.0f), new Vector3(44.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(atk3, hatTip, tAtk3, Vector3.zero, new Vector3(-16.0f, 0.0f, 0.0f), new Vector3(22.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(atk3, false, dict);
    }

    private static void BakeAlchemistGait(
        string dir,
        Dictionary<string, AnimationClip> dict,
        string name,
        float dur,
        float legAmp,
        float armAmp,
        float leanPitch,
        float bobAmp,
        string hips,
        string legL,
        string footL,
        string legR,
        string footR,
        string spine,
        string scarf,
        string hatTip,
        string head,
        string upL,
        string loL,
        string upR,
        string loR,
        float hy
    )
    {
        float[] t = { 0.0f, dur * 0.25f, dur * 0.50f, dur * 0.75f, dur };
        AnimationClip clip = BeginClip(dir, name);
        SetPos(
            clip,
            hips,
            t,
            new Vector3(0.0f, hy - 0.004f, 0.0f),
            new Vector3(0.0f, hy - bobAmp * 0.68f, 0.0f),
            new Vector3(0.0f, hy - 0.004f, 0.0f),
            new Vector3(0.0f, hy - bobAmp * 0.68f, 0.0f),
            new Vector3(0.0f, hy - 0.004f, 0.0f)
        );
        SetRot(clip, legL, t, Vector3.zero, new Vector3(-legAmp, 0.0f, 0.0f), Vector3.zero, new Vector3(legAmp, 0.0f, 0.0f), Vector3.zero);
        SetRot(clip, footL, t, Vector3.zero, new Vector3(legAmp * 0.22f, 0.0f, 0.0f), Vector3.zero, new Vector3(legAmp * 0.32f, 0.0f, 0.0f), Vector3.zero);
        SetRot(clip, legR, t, Vector3.zero, new Vector3(legAmp, 0.0f, 0.0f), Vector3.zero, new Vector3(-legAmp, 0.0f, 0.0f), Vector3.zero);
        SetRot(clip, footR, t, Vector3.zero, new Vector3(legAmp * 0.32f, 0.0f, 0.0f), Vector3.zero, new Vector3(legAmp * 0.22f, 0.0f, 0.0f), Vector3.zero);
        SetRot(
            clip,
            spine,
            t,
            new Vector3(leanPitch, 0.0f, 0.0f),
            new Vector3(leanPitch + 2.0f, -5.0f, 0.0f),
            new Vector3(leanPitch, 0.0f, 0.0f),
            new Vector3(leanPitch + 2.0f, 5.0f, 0.0f),
            new Vector3(leanPitch, 0.0f, 0.0f)
        );
        SetRot(clip, upL, t, Vector3.zero, new Vector3(armAmp, 0.0f, 0.0f), Vector3.zero, new Vector3(-armAmp, 0.0f, 0.0f), Vector3.zero);
        SetRot(clip, loL, t, new Vector3(-16.0f, 0.0f, 0.0f), new Vector3(-12.0f, 0.0f, 0.0f), new Vector3(-16.0f, 0.0f, 0.0f), new Vector3(-24.0f, 0.0f, 0.0f), new Vector3(-16.0f, 0.0f, 0.0f));
        SetRot(clip, upR, t, Vector3.zero, new Vector3(-armAmp, 0.0f, 0.0f), Vector3.zero, new Vector3(armAmp, 0.0f, 0.0f), Vector3.zero);
        SetRot(clip, loR, t, new Vector3(-16.0f, 0.0f, 0.0f), new Vector3(-24.0f, 0.0f, 0.0f), new Vector3(-16.0f, 0.0f, 0.0f), new Vector3(-12.0f, 0.0f, 0.0f), new Vector3(-16.0f, 0.0f, 0.0f));
        SetRot(clip, head, t, new Vector3(-leanPitch * 0.5f, 0.0f, 0.0f), new Vector3(-leanPitch * 0.5f, 3.0f, 0.0f), new Vector3(-leanPitch * 0.5f, 0.0f, 0.0f), new Vector3(-leanPitch * 0.5f, -3.0f, 0.0f), new Vector3(-leanPitch * 0.5f, 0.0f, 0.0f));
        SetRot(clip, hatTip, t, new Vector3(leanPitch * 0.7f, 0.0f, 0.0f), new Vector3(leanPitch * 0.7f + 8.0f, 0.0f, 5.0f), new Vector3(leanPitch * 0.7f, 0.0f, 0.0f), new Vector3(leanPitch * 0.7f + 8.0f, 0.0f, -5.0f), new Vector3(leanPitch * 0.7f, 0.0f, 0.0f));
        SetRot(clip, scarf, t, new Vector3(leanPitch * 1.4f, 0.0f, 0.0f), new Vector3(leanPitch * 1.4f + 12.0f, 0.0f, 6.0f), new Vector3(leanPitch * 1.4f + 4.0f, 0.0f, 0.0f), new Vector3(leanPitch * 1.4f + 12.0f, 0.0f, -6.0f), new Vector3(leanPitch * 1.4f, 0.0f, 0.0f));
        FinishClip(clip, true, dict);
    }

    private static void BakeSlimeClips(string dir, Dictionary<string, AnimationClip> dict)
    {
        const string body = "Slime_Root/Body";
        const string cap = body + "/Cap";

        float[] tIdle = { 0.0f, 0.55f, 1.10f };
        AnimationClip idle = BeginClip(dir, "Idle");
        SetScale(idle, body, tIdle, Vector3.one, new Vector3(1.07f, 0.91f, 1.07f), Vector3.one);
        SetScale(idle, cap, tIdle, Vector3.one, new Vector3(1.05f, 1.04f, 1.05f), Vector3.one);
        FinishClip(idle, true, dict);

        float[] tHop = { 0.0f, 0.14f, 0.34f, 0.54f, 0.68f };
        AnimationClip hop = BeginClip(dir, "Hop");
        SetPos(hop, body, tHop, Vector3.zero, Vector3.zero, new Vector3(0.0f, 0.28f, 0.0f), Vector3.zero, Vector3.zero);
        SetScale(hop, body, tHop, Vector3.one, new Vector3(1.16f, 0.80f, 1.16f), new Vector3(0.88f, 1.18f, 0.88f), new Vector3(1.14f, 0.84f, 1.14f), Vector3.one);
        FinishClip(hop, true, dict);

        float[] tAtk = { 0.0f, 0.14f, 0.28f, 0.50f };
        AnimationClip atk = BeginClip(dir, "Attack");
        SetPos(atk, body, tAtk, Vector3.zero, new Vector3(0.0f, 0.0f, -0.10f), new Vector3(0.0f, 0.14f, 0.36f), Vector3.zero);
        SetScale(atk, body, tAtk, Vector3.one, new Vector3(1.20f, 0.76f, 1.20f), new Vector3(0.86f, 1.12f, 1.22f), Vector3.one);
        SetRot(atk, body, tAtk, Vector3.zero, new Vector3(-12.0f, 0.0f, 0.0f), new Vector3(20.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(atk, false, dict);

        float[] tHit = { 0.0f, 0.10f, 0.32f };
        AnimationClip hit = BeginClip(dir, "Hit");
        SetScale(hit, body, tHit, Vector3.one, new Vector3(1.24f, 0.72f, 0.84f), Vector3.one);
        SetRot(hit, body, tHit, Vector3.zero, new Vector3(-18.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(hit, false, dict);
    }

    private static void BakeBeetleClips(string dir, Dictionary<string, AnimationClip> dict)
    {
        const string thorax = "Beetle_Root/Thorax";
        const string abd = thorax + "/Abdomen";
        const string head = thorax + "/Head";
        const string manL = head + "/Mandible.L";
        const string manR = head + "/Mandible.R";
        const float restY = 0.30f;

        float[] tIdle = { 0.0f, 0.55f, 1.10f };
        AnimationClip idle = BeginClip(dir, "Idle");
        SetPos(idle, thorax, tIdle, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.015f, 0.0f), new Vector3(0.0f, restY, 0.0f));
        SetRot(idle, manL, tIdle, Vector3.zero, new Vector3(0.0f, 10.0f, 0.0f), Vector3.zero);
        SetRot(idle, manR, tIdle, Vector3.zero, new Vector3(0.0f, -10.0f, 0.0f), Vector3.zero);
        SetRot(idle, abd, tIdle, Vector3.zero, new Vector3(4.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(idle, true, dict);

        float[] tCrawl = { 0.0f, 0.14f, 0.28f, 0.42f, 0.56f };
        AnimationClip crawl = BeginClip(dir, "Crawl");
        SetPos(crawl, thorax, tCrawl, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.02f, 0.0f), new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.02f, 0.0f), new Vector3(0.0f, restY, 0.0f));
        SetRot(crawl, thorax, tCrawl, Vector3.zero, new Vector3(0.0f, 4.0f, -4.0f), Vector3.zero, new Vector3(0.0f, -4.0f, 4.0f), Vector3.zero);
        string[] tripodA = { thorax + "/Leg1.L", thorax + "/Leg2.R", thorax + "/Leg3.L" };
        string[] tripodB = { thorax + "/Leg1.R", thorax + "/Leg2.L", thorax + "/Leg3.R" };
        for (int i = 0; i < 3; i++)
        {
            SetRot(crawl, tripodA[i], tCrawl, Vector3.zero, new Vector3(0.0f, 20.0f, 12.0f), Vector3.zero, new Vector3(0.0f, -18.0f, 0.0f), Vector3.zero);
            SetRot(crawl, tripodB[i], tCrawl, Vector3.zero, new Vector3(0.0f, -18.0f, 0.0f), Vector3.zero, new Vector3(0.0f, 20.0f, 12.0f), Vector3.zero);
        }
        FinishClip(crawl, true, dict);

        float[] tAtk = { 0.0f, 0.14f, 0.30f, 0.52f };
        AnimationClip atk = BeginClip(dir, "Attack");
        SetPos(atk, thorax, tAtk, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.06f, -0.06f), new Vector3(0.0f, restY + 0.02f, 0.24f), new Vector3(0.0f, restY, 0.0f));
        SetRot(atk, thorax, tAtk, Vector3.zero, new Vector3(-22.0f, 0.0f, 0.0f), new Vector3(14.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(atk, manL, tAtk, Vector3.zero, new Vector3(0.0f, 28.0f, 0.0f), new Vector3(0.0f, -18.0f, 0.0f), Vector3.zero);
        SetRot(atk, manR, tAtk, Vector3.zero, new Vector3(0.0f, -28.0f, 0.0f), new Vector3(0.0f, 18.0f, 0.0f), Vector3.zero);
        FinishClip(atk, false, dict);

        float[] tHit = { 0.0f, 0.10f, 0.34f };
        AnimationClip hit = BeginClip(dir, "Hit");
        SetRot(hit, thorax, tHit, Vector3.zero, new Vector3(-20.0f, 0.0f, 10.0f), Vector3.zero);
        SetRot(hit, head, tHit, Vector3.zero, new Vector3(-18.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(hit, false, dict);
    }

    private static void BakeWolfClips(string dir, Dictionary<string, AnimationClip> dict)
    {
        const string body = "Wolf_Root/Body";
        const string neck = body + "/Neck";
        const string head = neck + "/Head";
        const string tail = body + "/Tail";
        const string fl = body + "/LegFL";
        const string fr = body + "/LegFR";
        const string bl = body + "/LegBL";
        const string br = body + "/LegBR";
        const float restY = 0.48f;

        float[] tIdle = { 0.0f, 0.6f, 1.2f };
        AnimationClip idle = BeginClip(dir, "Idle");
        SetPos(idle, body, tIdle, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.018f, 0.0f), new Vector3(0.0f, restY, 0.0f));
        SetRot(idle, neck, tIdle, Vector3.zero, new Vector3(5.0f, 4.0f, 0.0f), Vector3.zero);
        SetRot(idle, tail, tIdle, new Vector3(35.0f, 0.0f, 0.0f), new Vector3(40.0f, 12.0f, 0.0f), new Vector3(35.0f, 0.0f, 0.0f));
        FinishClip(idle, true, dict);

        float[] tRun = { 0.0f, 0.12f, 0.24f, 0.36f, 0.48f };
        AnimationClip run = BeginClip(dir, "Run");
        SetPos(run, body, tRun, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.06f, 0.0f), new Vector3(0.0f, restY - 0.02f, 0.0f), new Vector3(0.0f, restY + 0.05f, 0.0f), new Vector3(0.0f, restY, 0.0f));
        SetRot(run, body, tRun, Vector3.zero, new Vector3(-12.0f, 0.0f, 0.0f), Vector3.zero, new Vector3(12.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(run, fl, tRun, Vector3.zero, new Vector3(-44.0f, 0.0f, 0.0f), Vector3.zero, new Vector3(44.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(run, fr, tRun, Vector3.zero, new Vector3(-36.0f, 0.0f, 0.0f), Vector3.zero, new Vector3(40.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(run, bl, tRun, Vector3.zero, new Vector3(44.0f, 0.0f, 0.0f), Vector3.zero, new Vector3(-44.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(run, br, tRun, Vector3.zero, new Vector3(38.0f, 0.0f, 0.0f), Vector3.zero, new Vector3(-40.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(run, tail, tRun, new Vector3(35.0f, 0.0f, 0.0f), new Vector3(55.0f, 0.0f, 0.0f), new Vector3(35.0f, 0.0f, 0.0f), new Vector3(20.0f, 0.0f, 0.0f), new Vector3(35.0f, 0.0f, 0.0f));
        FinishClip(run, true, dict);

        float[] tAtk = { 0.0f, 0.12f, 0.26f, 0.50f };
        AnimationClip atk = BeginClip(dir, "Attack");
        SetPos(atk, body, tAtk, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY - 0.06f, -0.10f), new Vector3(0.0f, restY + 0.14f, 0.34f), new Vector3(0.0f, restY, 0.0f));
        SetRot(atk, body, tAtk, Vector3.zero, new Vector3(12.0f, 0.0f, 0.0f), new Vector3(-16.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(atk, head, tAtk, Vector3.zero, new Vector3(-12.0f, 0.0f, 0.0f), new Vector3(24.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(atk, false, dict);

        float[] tHit = { 0.0f, 0.10f, 0.34f };
        AnimationClip hit = BeginClip(dir, "Hit");
        SetRot(hit, body, tHit, Vector3.zero, new Vector3(-16.0f, 0.0f, 8.0f), Vector3.zero);
        SetRot(hit, head, tHit, Vector3.zero, new Vector3(-18.0f, -12.0f, 0.0f), Vector3.zero);
        FinishClip(hit, false, dict);
    }

    private static void BakeGolemClips(string dir, Dictionary<string, AnimationClip> dict)
    {
        const string torso = "Golem_Root/Torso";
        const string head = torso + "/Head";
        const string shL = torso + "/Shoulder.L";
        const string armL = shL + "/Arm.L";
        const string shR = torso + "/Shoulder.R";
        const string armR = shR + "/Arm.R";
        const string legL = torso + "/Leg.L";
        const string legR = torso + "/Leg.R";
        const float restY = 0.86f;

        float[] tIdle = { 0.0f, 0.8f, 1.6f };
        AnimationClip idle = BeginClip(dir, "Idle");
        SetPos(idle, torso, tIdle, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.025f, 0.0f), new Vector3(0.0f, restY, 0.0f));
        SetRot(idle, armL, tIdle, Vector3.zero, new Vector3(0.0f, 0.0f, -6.0f), Vector3.zero);
        SetRot(idle, armR, tIdle, Vector3.zero, new Vector3(0.0f, 0.0f, 6.0f), Vector3.zero);
        FinishClip(idle, true, dict);

        float[] tWalk = { 0.0f, 0.25f, 0.50f, 0.75f, 1.00f };
        AnimationClip walk = BeginClip(dir, "Walk");
        SetPos(walk, torso, tWalk, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.04f, 0.0f), new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.04f, 0.0f), new Vector3(0.0f, restY, 0.0f));
        SetRot(walk, torso, tWalk, Vector3.zero, new Vector3(6.0f, -5.0f, 4.0f), Vector3.zero, new Vector3(6.0f, 5.0f, -4.0f), Vector3.zero);
        SetRot(walk, legL, tWalk, Vector3.zero, new Vector3(-24.0f, 0.0f, 0.0f), Vector3.zero, new Vector3(24.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(walk, legR, tWalk, Vector3.zero, new Vector3(24.0f, 0.0f, 0.0f), Vector3.zero, new Vector3(-24.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(walk, shL, tWalk, Vector3.zero, new Vector3(22.0f, 0.0f, 0.0f), Vector3.zero, new Vector3(-22.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(walk, shR, tWalk, Vector3.zero, new Vector3(-22.0f, 0.0f, 0.0f), Vector3.zero, new Vector3(22.0f, 0.0f, 0.0f), Vector3.zero);
        FinishClip(walk, true, dict);

        float[] tSlam = { 0.0f, 0.22f, 0.42f, 0.72f };
        AnimationClip slam = BeginClip(dir, "Slam");
        SetPos(slam, torso, tSlam, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.12f, 0.0f), new Vector3(0.0f, restY - 0.16f, 0.12f), new Vector3(0.0f, restY, 0.0f));
        SetRot(slam, torso, tSlam, Vector3.zero, new Vector3(-20.0f, 0.0f, 0.0f), new Vector3(34.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(slam, shL, tSlam, Vector3.zero, new Vector3(-135.0f, 0.0f, -14.0f), new Vector3(-36.0f, 0.0f, -8.0f), Vector3.zero);
        SetRot(slam, shR, tSlam, Vector3.zero, new Vector3(-135.0f, 0.0f, 14.0f), new Vector3(-36.0f, 0.0f, 8.0f), Vector3.zero);
        FinishClip(slam, false, dict);

        float[] tHit = { 0.0f, 0.12f, 0.40f };
        AnimationClip hit = BeginClip(dir, "Hit");
        SetRot(hit, torso, tHit, Vector3.zero, new Vector3(-14.0f, 0.0f, 6.0f), Vector3.zero);
        SetRot(hit, head, tHit, Vector3.zero, new Vector3(-16.0f, 10.0f, 0.0f), Vector3.zero);
        FinishClip(hit, false, dict);
    }

    private static void BakeMerchantClips(string dir, Dictionary<string, AnimationClip> dict)
    {
        const string hips = "Merch_Root/Hips";
        const string torso = hips + "/Torso";
        const string head = torso + "/Head";
        const string armL = torso + "/Arm.L";
        const float restY = 0.36f;

        float[] tIdle = { 0.0f, 0.8f, 1.6f };
        AnimationClip idle = BeginClip(dir, "Idle");
        SetPos(idle, hips, tIdle, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY + 0.015f, 0.0f), new Vector3(0.0f, restY, 0.0f));
        SetRot(idle, head, tIdle, Vector3.zero, new Vector3(0.0f, 6.0f, 0.0f), Vector3.zero);
        FinishClip(idle, true, dict);

        float[] tGreet = { 0.0f, 0.25f, 0.55f, 0.85f };
        AnimationClip greet = BeginClip(dir, "Greet");
        SetRot(greet, torso, tGreet, Vector3.zero, new Vector3(10.0f, 0.0f, 0.0f), new Vector3(6.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(greet, head, tGreet, Vector3.zero, new Vector3(14.0f, 0.0f, 0.0f), new Vector3(-4.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(greet, armL, tGreet, new Vector3(0.0f, 0.0f, -16.0f), new Vector3(-78.0f, 18.0f, -26.0f), new Vector3(-68.0f, -12.0f, -22.0f), new Vector3(0.0f, 0.0f, -16.0f));
        FinishClip(greet, false, dict);
    }

    private static void BakeFrogClips(string dir, Dictionary<string, AnimationClip> dict)
    {
        const string body = "Frog_Root/Body";
        const string backL = body + "/LegBack.L";
        const string backR = body + "/LegBack.R";
        const float restY = 0.16f;

        float[] tIdle = { 0.0f, 0.55f, 1.10f };
        AnimationClip idle = BeginClip(dir, "Idle");
        SetScale(idle, body, tIdle, Vector3.one, new Vector3(1.06f, 0.94f, 1.06f), Vector3.one);
        FinishClip(idle, true, dict);

        float[] tHop = { 0.0f, 0.14f, 0.34f, 0.54f, 0.68f };
        AnimationClip hop = BeginClip(dir, "Hop");
        SetPos(hop, body, tHop, new Vector3(0.0f, restY, 0.0f), new Vector3(0.0f, restY - 0.04f, 0.0f), new Vector3(0.0f, restY + 0.32f, 0.0f), new Vector3(0.0f, restY - 0.03f, 0.0f), new Vector3(0.0f, restY, 0.0f));
        SetRot(hop, body, tHop, Vector3.zero, new Vector3(14.0f, 0.0f, 0.0f), new Vector3(-22.0f, 0.0f, 0.0f), new Vector3(16.0f, 0.0f, 0.0f), Vector3.zero);
        SetRot(hop, backL, tHop, Vector3.zero, new Vector3(24.0f, 0.0f, 0.0f), new Vector3(-52.0f, 0.0f, 0.0f), Vector3.zero, Vector3.zero);
        SetRot(hop, backR, tHop, Vector3.zero, new Vector3(24.0f, 0.0f, 0.0f), new Vector3(-52.0f, 0.0f, 0.0f), Vector3.zero, Vector3.zero);
        FinishClip(hop, true, dict);
    }
}
