using System;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

// BOOM HEADSHOT - plays a sound bite on a headshot kill.
// Chance and volume are configurable through the "Gears" mod settings manager when it is
// installed; without Gears the hard defaults below apply (10% chance, full volume).
namespace BoomHeadshot
{
    public class BoomHeadshotMod : IModApi
    {
        public const string ModName = "BOOMHEADSHOT";
        public const string LogPrefix = "[BOOM HEADSHOT] ";

        public static string ModPath = "";

        public void InitMod(Mod _modInstance)
        {
            ModPath = _modInstance.Path;
            new Harmony("hannapanda.boomheadshot").PatchAll(Assembly.GetExecutingAssembly());
            Log.Out(LogPrefix + "loaded from " + ModPath);
        }
    }

    // ---------------------------------------------------------------------------------
    // Settings. Gears is read lazily and purely through reflection, so the DLL neither
    // references nor needs GearsAPI.dll - if Gears is missing we silently keep the
    // defaults.
    // ---------------------------------------------------------------------------------
    public static class Settings
    {
        public const bool DefaultEnabled = true;
        public const float DefaultChancePercent = 10f;
        public const float DefaultVolumePercent = 100f;

        // Must match ModSettings.xml
        const string GearsTab = "BoomHeadshot";
        const string GearsCategory = "Sound";

        static bool triedInit;
        static bool gearsMissing;
        static PropertyInfo currentValueProp;
        static object enabledSetting, chanceSetting, volumeSetting;

        public static bool Enabled { get { return ReadBool(enabledSetting, DefaultEnabled); } }
        public static float ChancePercent { get { return ReadFloat(chanceSetting, DefaultChancePercent); } }
        public static float Volume { get { return Mathf.Clamp01(ReadFloat(volumeSetting, DefaultVolumePercent) / 100f); } }

        static string Read(object setting)
        {
            EnsureGears();
            if (setting == null || currentValueProp == null) return null;
            try { return currentValueProp.GetValue(setting, null) as string; }
            catch (Exception e) { Log.Warning(BoomHeadshotMod.LogPrefix + "could not read Gears setting: " + e.Message); return null; }
        }

        static bool ReadBool(object setting, bool fallback)
        {
            string s = Read(setting);
            bool v;
            if (!string.IsNullOrEmpty(s) && bool.TryParse(s, out v)) return v;
            return fallback;
        }

        static float ReadFloat(object setting, float fallback)
        {
            string s = Read(setting);
            float v;
            if (!string.IsNullOrEmpty(s) &&
                float.TryParse(s, System.Globalization.NumberStyles.Float,
                               System.Globalization.CultureInfo.InvariantCulture, out v)) return v;
            return fallback;
        }

        static void EnsureGears()
        {
            if (triedInit || gearsMissing) return;
            try
            {
                Assembly gearsApi = null;
                foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (a.GetName().Name == "GearsAPI") { gearsApi = a; break; }
                }
                if (gearsApi == null)
                {
                    gearsMissing = true;
                    Log.Out(BoomHeadshotMod.LogPrefix + "Gears not installed - using defaults (chance " +
                            DefaultChancePercent + "%, volume " + DefaultVolumePercent + "%).");
                    return;
                }

                Type tManager = gearsApi.GetType("GearsAPI.Settings.GearsSettingsManager");
                Type tGearsMod = gearsApi.GetType("GearsAPI.Settings.IGearsMod");
                Type tGlobal = gearsApi.GetType("GearsAPI.Settings.Global.IModGlobalSettings");
                Type tTab = gearsApi.GetType("GearsAPI.Settings.Global.IGlobalModSettingsTab");
                Type tCategory = gearsApi.GetType("GearsAPI.Settings.Global.IGlobalModSettingsCategory");
                Type tValue = gearsApi.GetType("GearsAPI.Settings.Global.IGlobalValueSetting");
                if (tManager == null || tGearsMod == null || tGlobal == null ||
                    tTab == null || tCategory == null || tValue == null)
                {
                    gearsMissing = true;
                    Log.Warning(BoomHeadshotMod.LogPrefix + "GearsAPI found but its types did not resolve - using defaults.");
                    return;
                }

                object gearsMod = tManager
                    .GetMethod("GetGearsMod", BindingFlags.Public | BindingFlags.Static)
                    .Invoke(null, new object[] { BoomHeadshotMod.ModName });
                if (gearsMod == null) return; // Gears may not have registered us yet - retry later

                object global = tGearsMod.GetProperty("GlobalSettings").GetValue(gearsMod, null);
                if (global == null) return;

                object tab = tGlobal.GetMethod("GetTab", new Type[] { typeof(string) })
                                    .Invoke(global, new object[] { GearsTab });
                if (tab == null) return;

                object category = tTab.GetMethod("GetCategory", new Type[] { typeof(string) })
                                      .Invoke(tab, new object[] { GearsCategory });
                if (category == null) return;

                // IGlobalModSettingsCategory has both GetSetting(string) and GetSetting<T>(string).
                MethodInfo getSetting = null;
                foreach (MethodInfo m in tCategory.GetMethods())
                {
                    if (m.Name != "GetSetting" || m.IsGenericMethodDefinition) continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 1 && ps[0].ParameterType == typeof(string)) { getSetting = m; break; }
                }
                if (getSetting == null) return;

                enabledSetting = getSetting.Invoke(category, new object[] { "Enabled" });
                chanceSetting = getSetting.Invoke(category, new object[] { "Chance" });
                volumeSetting = getSetting.Invoke(category, new object[] { "Volume" });
                currentValueProp = tValue.GetProperty("CurrentValue");

                triedInit = true;
                Log.Out(BoomHeadshotMod.LogPrefix + "Gears settings connected (chance " +
                        ChancePercent + "%, volume " + (Volume * 100f) + "%).");
            }
            catch (Exception e)
            {
                gearsMissing = true;
                Log.Warning(BoomHeadshotMod.LogPrefix + "Gears bridge failed, using defaults: " + e);
            }
        }
    }

    // ---------------------------------------------------------------------------------
    // Sound playback. The clip is a plain PCM .wav that is parsed by hand and turned into
    // an AudioClip, so no Unity asset bundle is needed. AudioListener.volume is driven by
    // the game's master volume, so the clip follows the audio options automatically.
    // ---------------------------------------------------------------------------------
    public static class Boom
    {
        const string ClipFile = "Resources/BOOM_HEADSHOT.wav";
        const float MinInterval = 0.15f;

        static AudioSource source;
        static AudioClip clip;
        static bool loadFailed;
        static float lastPlayed = -99f;

        public static void Play(float volume)
        {
            if (loadFailed) return;
            if (Time.time - lastPlayed < MinInterval) return;

            if (clip == null)
            {
                string path = Path.Combine(BoomHeadshotMod.ModPath, ClipFile.Replace('/', Path.DirectorySeparatorChar));
                try
                {
                    clip = LoadWav(path, "BOOM_HEADSHOT");
                }
                catch (Exception e)
                {
                    loadFailed = true;
                    Log.Error(BoomHeadshotMod.LogPrefix + "could not load " + path + ": " + e.Message);
                    return;
                }
            }

            if (source == null)
            {
                GameObject go = new GameObject("BoomHeadshotAudio");
                UnityEngine.Object.DontDestroyOnLoad(go);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f; // 2D, always heard
                source.priority = 0;
            }

            lastPlayed = Time.time;
            source.PlayOneShot(clip, volume);
        }

        static AudioClip LoadWav(string path, string name)
        {
            byte[] d = File.ReadAllBytes(path);
            if (d.Length < 44 ||
                Encoding.ASCII.GetString(d, 0, 4) != "RIFF" ||
                Encoding.ASCII.GetString(d, 8, 4) != "WAVE")
                throw new Exception("not a RIFF/WAVE file");

            int channels = 0, sampleRate = 0, bits = 0, format = 0;
            int dataAt = -1, dataLen = 0;

            int pos = 12;
            while (pos + 8 <= d.Length)
            {
                string id = Encoding.ASCII.GetString(d, pos, 4);
                int size = BitConverter.ToInt32(d, pos + 4);
                int body = pos + 8;
                if (size < 0 || body + size > d.Length) size = d.Length - body;

                if (id == "fmt " && size >= 16)
                {
                    format = BitConverter.ToInt16(d, body);
                    channels = BitConverter.ToInt16(d, body + 2);
                    sampleRate = BitConverter.ToInt32(d, body + 4);
                    bits = BitConverter.ToInt16(d, body + 14);
                }
                else if (id == "data")
                {
                    dataAt = body;
                    dataLen = size;
                }
                pos = body + size + (size & 1);
            }

            if (dataAt < 0 || channels <= 0 || sampleRate <= 0)
                throw new Exception("missing fmt/data chunk");
            if (format != 1 && !(format == 3 && bits == 32))
                throw new Exception("unsupported wav format " + format + " (only PCM / 32-bit float)");

            int bytesPerSample = bits / 8;
            if (bytesPerSample <= 0) throw new Exception("unsupported bit depth " + bits);
            int total = dataLen / bytesPerSample;
            float[] samples = new float[total];

            for (int i = 0; i < total; i++)
            {
                int o = dataAt + i * bytesPerSample;
                switch (bits)
                {
                    case 8: samples[i] = (d[o] - 128) / 128f; break;
                    case 16: samples[i] = BitConverter.ToInt16(d, o) / 32768f; break;
                    case 24: samples[i] = ((d[o] | (d[o + 1] << 8) | ((sbyte)d[o + 2] << 16))) / 8388608f; break;
                    case 32:
                        samples[i] = format == 3
                            ? BitConverter.ToSingle(d, o)
                            : BitConverter.ToInt32(d, o) / 2147483648f;
                        break;
                    default: throw new Exception("unsupported bit depth " + bits);
                }
            }

            AudioClip c = AudioClip.Create(name, total / channels, channels, sampleRate, false);
            c.SetData(samples, 0);
            Log.Out(BoomHeadshotMod.LogPrefix + "clip loaded (" + channels + "ch " + sampleRate + "Hz " +
                    bits + "bit, " + (total / channels / (float)sampleRate).ToString("0.00") + "s)");
            return c;
        }
    }

    // ---------------------------------------------------------------------------------
    // The hook. EntityAlive.damageEntityLocal fills DamageResponse.HitBodyPart from the
    // damage source and calls Kill() once the blow is fatal, so Kill carries both the
    // killing body part and the attacker.
    // ---------------------------------------------------------------------------------
    [HarmonyPatch(typeof(EntityAlive), "Kill", new Type[] { typeof(DamageResponse) })]
    public class Patch_EntityAlive_Kill
    {
        static void Prefix(EntityAlive __instance, DamageResponse _dmResponse)
        {
            try
            {
                if (__instance == null || __instance.IsDead()) return;      // Kill can be re-entered
                if ((_dmResponse.HitBodyPart & EnumBodyPartHit.Head) == 0) return;
                if (_dmResponse.Source == null) return;

                World world = __instance.world;
                if (world == null) return;

                int playerId = world.GetPrimaryPlayerId();
                if (playerId == -1) return;
                if (__instance.entityId == playerId) return;                 // don't cheer for our own death
                if (_dmResponse.Source.getEntityId() != playerId) return;    // only our own kills

                if (!Settings.Enabled) return;
                float chance = Settings.ChancePercent;
                if (chance <= 0f) return;
                if (chance < 100f && UnityEngine.Random.value * 100f >= chance) return;

                Boom.Play(Settings.Volume);
            }
            catch (Exception e)
            {
                Log.Warning(BoomHeadshotMod.LogPrefix + "headshot hook failed: " + e);
            }
        }
    }
}
