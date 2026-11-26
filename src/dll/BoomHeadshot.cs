using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

// BOOM HEADSHOT - plays a sound bite on a headshot kill.
// Voice (Male/Female/Custom), chance and volume are configurable through the "Gears" mod
// settings manager when it is installed; without Gears the hard defaults below apply
// (male voice, 10% chance, full volume).
namespace BoomHeadshot
{
    public enum VoiceKind { Male, Female, Custom }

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
            Boom.AnnounceCustomLocation();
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
        public const VoiceKind DefaultVoice = VoiceKind.Male;
        public const float DefaultChancePercent = 10f;
        public const float DefaultVolumePercent = 100f;

        // Must match ModSettings.xml
        const string GearsTab = "BoomHeadshot";
        const string GearsCategory = "Sound";

        static bool triedInit;
        static bool gearsMissing;
        static PropertyInfo currentValueProp;
        // Gears 8 made the value interface generic (IGlobalValueSetting<T>), so there is no
        // CurrentValue to look up any more. Every Gears 8 value setting has a public typed
        // SettingValue on its concrete class instead.
        static readonly Dictionary<object, PropertyInfo> settingValueProps = new Dictionary<object, PropertyInfo>();
        static object enabledSetting, voiceSetting, chanceSetting, volumeSetting;
        static string lastUnknownVoice;

        public static bool Enabled { get { return ReadBool(enabledSetting, DefaultEnabled); } }
        public static float ChancePercent { get { return ReadFloat(chanceSetting, DefaultChancePercent); } }
        public static float Volume { get { return Mathf.Clamp01(ReadFloat(volumeSetting, DefaultVolumePercent) / 100f); } }
        public static VoiceKind Voice { get { return ReadVoice(voiceSetting, DefaultVoice); } }

        static string Read(object setting)
        {
            EnsureGears();
            if (setting == null) return null;
            try
            {
                if (currentValueProp != null) return currentValueProp.GetValue(setting, null) as string;

                PropertyInfo p;
                if (!settingValueProps.TryGetValue(setting, out p))
                {
                    p = setting.GetType().GetProperty("SettingValue", BindingFlags.Public | BindingFlags.Instance);
                    settingValueProps[setting] = p;
                }
                if (p == null) return null;
                object v = p.GetValue(setting, null);
                return v == null ? null : Convert.ToString(v, CultureInfo.InvariantCulture);
            }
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

        // The selector hands us its raw allowedValues string. Anything we do not know means
        // a hand-edited settings file, so fall back instead of throwing - but say so once.
        static VoiceKind ReadVoice(object setting, VoiceKind fallback)
        {
            string s = Read(setting);
            if (string.IsNullOrEmpty(s)) return fallback;
            s = s.Trim();
            if (s.Equals("Male", StringComparison.OrdinalIgnoreCase)) return VoiceKind.Male;
            if (s.Equals("Female", StringComparison.OrdinalIgnoreCase)) return VoiceKind.Female;
            if (s.Equals("Custom", StringComparison.OrdinalIgnoreCase)) return VoiceKind.Custom;

            if (lastUnknownVoice != s)
            {
                lastUnknownVoice = s;
                Log.Warning(BoomHeadshotMod.LogPrefix + "unknown voice '" + s +
                            "' (expected Male, Female or Custom) - using " + fallback + ".");
            }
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
                    Log.Out(BoomHeadshotMod.LogPrefix + "Gears not installed - using defaults (voice " +
                            DefaultVoice + ", chance " + DefaultChancePercent + "%, volume " +
                            DefaultVolumePercent + "%).");
                    return;
                }

                Type tManager = gearsApi.GetType("GearsAPI.Settings.GearsSettingsManager");
                Type tGearsMod = gearsApi.GetType("GearsAPI.Settings.IGearsMod");
                Type tGlobal = gearsApi.GetType("GearsAPI.Settings.Global.IModGlobalSettings");
                Type tTab = gearsApi.GetType("GearsAPI.Settings.Global.IGlobalModSettingsTab");
                Type tCategory = gearsApi.GetType("GearsAPI.Settings.Global.IGlobalModSettingsCategory");
                // Gears 7 and older only; null on Gears 8, where Read() uses SettingValue.
                Type tValue = gearsApi.GetType("GearsAPI.Settings.Global.IGlobalValueSetting");
                if (tManager == null || tGearsMod == null || tGlobal == null ||
                    tTab == null || tCategory == null)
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
                voiceSetting = getSetting.Invoke(category, new object[] { "Voice" });
                chanceSetting = getSetting.Invoke(category, new object[] { "Chance" });
                volumeSetting = getSetting.Invoke(category, new object[] { "Volume" });
                currentValueProp = tValue != null ? tValue.GetProperty("CurrentValue") : null;

                triedInit = true;
                Log.Out(BoomHeadshotMod.LogPrefix + "Gears settings connected (voice " + Voice +
                        ", chance " + ChancePercent + "%, volume " + (Volume * 100f) + "%).");
            }
            catch (Exception e)
            {
                gearsMissing = true;
                Log.Warning(BoomHeadshotMod.LogPrefix + "Gears bridge failed, using defaults: " + e);
            }
        }
    }

    // ---------------------------------------------------------------------------------
    // Sound playback. Clips are plain PCM .wav files parsed by hand and turned into
    // AudioClips, so no Unity asset bundle is needed. AudioListener.volume is driven by
    // the game's master volume, so clips follow the audio options automatically.
    //
    // The two shipped voices live in the mod's Resources folder. Custom voices are files the
    // player drops into the game's user data folder (see CustomDir) - Gears has no free-text
    // setting, so a fixed location is the only way to point at a file. Every .wav in that
    // folder is in the pool and one is drawn at random per headshot.
    // ---------------------------------------------------------------------------------
    public static class Boom
    {
        const string MaleFile = "Resources/BOOM_HEADSHOT.wav";
        const string FemaleFile = "Resources/BOOM_HEADSHOT_FEMALE.wav";
        const string CustomFileName = "custom.wav";
        const string CustomFolder = "BOOMHEADSHOT";
        const float MinInterval = 0.15f;

        // Sanity bounds for a player supplied file. A sound bite is a few hundred KB; the
        // cap only exists so that pointing this at a movie soundtrack fails loudly instead
        // of allocating a gigabyte of floats.
        const long MinBytes = 45;
        const long MaxBytes = 25L * 1024 * 1024;

        static AudioSource source;
        static float lastPlayed = -99f;

        static readonly Dictionary<VoiceKind, AudioClip> builtIn = new Dictionary<VoiceKind, AudioClip>();
        static readonly HashSet<VoiceKind> builtInFailed = new HashSet<VoiceKind>();

        // One cache entry per custom file, keyed on path+size+timestamp: swapping a file
        // while the game runs invalidates its entry, so a fix is picked up without a restart
        // and a still-broken file is reported again.
        class CustomFile
        {
            public string Key;
            public AudioClip Clip;
            public string Error;
        }
        static readonly Dictionary<string, CustomFile> customCache = new Dictionary<string, CustomFile>();
        static string notifiedError;
        static string lastIgnoredNote;

        public static string CustomDir
        {
            get
            {
                string root = null;
                try { root = GameIO.GetUserGameDataDir(); }
                catch (Exception) { /* paths not initialized - fall back below */ }
                if (string.IsNullOrEmpty(root)) root = BoomHeadshotMod.ModPath;
                return Path.Combine(root, CustomFolder);
            }
        }

        public static string CustomPath { get { return Path.Combine(CustomDir, CustomFileName); } }

        /// Creates the drop folder and writes the expected path to the log, so a player who
        /// picks "Custom" can find out where the file goes without reading the mod page.
        public static void AnnounceCustomLocation()
        {
            try
            {
                string dir = CustomDir;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Log.Out(BoomHeadshotMod.LogPrefix + "custom sounds (voice = Custom) go here: " + dir +
                        " - any number of .wav files, one is picked at random per headshot; " +
                        "a single file is usually called " + CustomFileName + ".");
            }
            catch (Exception e)
            {
                Log.Warning(BoomHeadshotMod.LogPrefix + "could not prepare the custom sound folder: " + e.Message);
            }
        }

        public static void Play(VoiceKind voice, float volume, EntityPlayerLocal player)
        {
            if (Time.time - lastPlayed < MinInterval) return;

            AudioClip clip = voice == VoiceKind.Custom ? GetCustomClip(player) : GetBuiltInClip(voice);
            if (clip == null) return;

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

        static AudioClip GetBuiltInClip(VoiceKind voice)
        {
            AudioClip cached;
            if (builtIn.TryGetValue(voice, out cached)) return cached;
            if (builtInFailed.Contains(voice)) return null;

            string rel = voice == VoiceKind.Female ? FemaleFile : MaleFile;
            string path = Path.Combine(BoomHeadshotMod.ModPath, rel.Replace('/', Path.DirectorySeparatorChar));
            try
            {
                AudioClip c = LoadWav(path, "BOOM_HEADSHOT_" + voice);
                builtIn[voice] = c;
                return c;
            }
            catch (Exception e)
            {
                builtInFailed.Add(voice);
                Log.Error(BoomHeadshotMod.LogPrefix + "could not load the " + voice + " clip: " + e.Message);
                return null;
            }
        }

        // Picks a custom clip. Every .wav in the folder is a candidate and the pick is
        // re-rolled on every headshot. A file that turns out to be broken is reported and
        // dropped from this roll, so one bad file among several does not kill the rest; only
        // when nothing usable is left do we fall back to the male clip.
        static AudioClip GetCustomClip(EntityPlayerLocal player)
        {
            List<string> candidates;
            string error;
            try
            {
                candidates = ListCustomFiles(out error);
            }
            catch (Exception e)
            {
                candidates = null;
                error = "the custom sound folder could not be read (" + e.Message + ")";
            }

            while (candidates != null && candidates.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, candidates.Count);
                CustomFile entry = LoadCustom(candidates[i]);
                if (entry.Clip != null)
                {
                    notifiedError = null;   // fixed - so the same problem notifies again if it returns
                    return entry.Clip;
                }

                error = entry.Error;
                candidates.RemoveAt(i);
            }

            Notify(player, error);
            return GetBuiltInClip(VoiceKind.Male);
        }

        // Loads one custom file through the cache. A cache entry holds either the clip or the
        // reason the file could not be used, and is rebuilt when the file changes on disk.
        static CustomFile LoadCustom(string path)
        {
            string key;
            try
            {
                FileInfo fi = new FileInfo(path);
                key = fi.Length + "|" + fi.LastWriteTimeUtc.Ticks;
            }
            catch (Exception e)
            {
                key = "stat-failed|" + e.Message;
            }

            CustomFile entry;
            if (customCache.TryGetValue(path, out entry) && entry.Key == key) return entry;

            entry = new CustomFile { Key = key };
            try
            {
                entry.Clip = LoadWav(path, "BOOM_HEADSHOT_Custom");
            }
            catch (Exception e)
            {
                entry.Error = e.Message;
                Log.Error(BoomHeadshotMod.LogPrefix + "custom sound unusable: " + e.Message);
            }
            customCache[path] = entry;
            return entry;
        }

        // Every .wav in the drop folder, or an error naming what was found instead.
        static List<string> ListCustomFiles(out string error)
        {
            error = null;
            string dir = CustomDir;

            if (!Directory.Exists(dir))
            {
                error = "no sound file set - create the folder " + dir + " and put a WAV file named " +
                        CustomFileName + " into it";
                return null;
            }

            List<string> wavs = new List<string>(Directory.GetFiles(dir, "*.wav", SearchOption.TopDirectoryOnly));
            if (wavs.Count > 0)
            {
                NoteIgnoredFiles(dir, wavs);
                return wavs;
            }

            string[] others = Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly);
            if (others.Length > 0)
                error = "no WAV file in " + dir + " (found " + Path.GetFileName(others[0]) +
                        ") - the sound must be a WAV. Convert it with: ffmpeg -i \"input\" " +
                        "-acodec pcm_s16le -ar 44100 -ac 1 \"" + CustomPath + "\"";
            else
                error = "no sound file set - put a WAV file named " + CustomFileName + " into " + dir;
            return null;
        }

        // A non-WAV file sitting next to valid ones is skipped without a word otherwise, which
        // from the outside looks exactly like "my sound does not play". The "that is not a WAV"
        // message below only fires when there is no playable file at all, so name the skipped
        // ones here too. Logged once per distinct set, not once per headshot.
        static void NoteIgnoredFiles(string dir, List<string> pool)
        {
            string[] all = Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly);
            if (all.Length == pool.Count) { lastIgnoredNote = null; return; }

            // Compare against the pool itself rather than re-testing the extension: Win32
            // matches a three-letter pattern like *.wav against .wave as well, so the two
            // would otherwise disagree about which files are actually played.
            HashSet<string> inPool = new HashSet<string>(pool, StringComparer.OrdinalIgnoreCase);
            List<string> ignored = new List<string>();
            foreach (string f in all)
                if (!inPool.Contains(f)) ignored.Add(Path.GetFileName(f));
            if (ignored.Count == 0) { lastIgnoredNote = null; return; }

            string note = string.Join(", ", ignored.ToArray());
            if (note == lastIgnoredNote) return;
            lastIgnoredNote = note;
            Log.Out(BoomHeadshotMod.LogPrefix + "ignoring " + ignored.Count + " non-WAV file(s) in " +
                    dir + ": " + note + " - only .wav is played. Convert with: ffmpeg -i \"input\" " +
                    "-acodec pcm_s16le -ar 44100 -ac 1 \"output.wav\"");
        }

        // One in-game notice per distinct problem, so a broken file is noticed without
        // reading the log, and a fixed-then-broken-again file notifies again.
        static void Notify(EntityPlayerLocal player, string reason)
        {
            if (player == null || string.IsNullOrEmpty(reason) || notifiedError == reason) return;
            notifiedError = reason;
            Log.Error(BoomHeadshotMod.LogPrefix + "no usable custom sound: " + reason +
                      " - falling back to the male voice.");
            try
            {
                GameManager.ShowTooltip(player, "msgBoomHeadshotCustomFailed", reason, null, null, false, false, 0f);
            }
            catch (Exception e)
            {
                Log.Warning(BoomHeadshotMod.LogPrefix + "could not show the custom sound notice: " + e.Message);
            }
        }

        // ------------------------------------------------------------------------------
        // WAV parsing. Every failure path produces a message that names what was actually
        // found, because the file comes from the player and "it does not work" is not an
        // answer anyone can act on.
        // ------------------------------------------------------------------------------
        static AudioClip LoadWav(string path, string name)
        {
            if (!File.Exists(path)) throw new Exception("file not found: " + path);

            long size;
            try { size = new FileInfo(path).Length; }
            catch (Exception e) { throw new Exception("the file could not be opened (" + e.Message + "): " + path); }

            if (size < MinBytes)
                throw new Exception("the file is empty or truncated (" + size + " bytes): " + path);
            if (size > MaxBytes)
                throw new Exception("the file is too large (" + (size / (1024 * 1024)) + " MB, limit " +
                                    (MaxBytes / (1024 * 1024)) + " MB): " + path);

            byte[] d;
            try { d = File.ReadAllBytes(path); }
            catch (Exception e) { throw new Exception("the file could not be read (" + e.Message + "): " + path); }

            if (Ascii(d, 0, 4) != "RIFF")
                throw new Exception("this is not a WAV file, it looks like " + SniffFormat(d) + ": " + path +
                                    ". Convert it with: ffmpeg -i \"input\" -acodec pcm_s16le -ar 44100 -ac 1 \"" +
                                    path + "\"");
            if (Ascii(d, 8, 4) != "WAVE")
                throw new Exception("this is a RIFF file but not WAVE (type '" + Ascii(d, 8, 4) + "'): " + path);

            int channels = 0, sampleRate = 0, bits = 0, format = 0;
            int dataAt = -1, dataLen = 0;
            bool sawFmt = false;

            // Walk the chunks instead of assuming a 44 byte header: encoders happily insert
            // LIST/INFO chunks between 'fmt ' and 'data'. Chunks are word aligned.
            int pos = 12;
            while (pos + 8 <= d.Length)
            {
                string id = Ascii(d, pos, 4);
                int chunkSize = BitConverter.ToInt32(d, pos + 4);
                int body = pos + 8;
                if (chunkSize < 0 || body + (long)chunkSize > d.Length) chunkSize = d.Length - body;

                if (id == "fmt " && chunkSize >= 16)
                {
                    sawFmt = true;
                    format = BitConverter.ToUInt16(d, body);
                    channels = BitConverter.ToInt16(d, body + 2);
                    sampleRate = BitConverter.ToInt32(d, body + 4);
                    bits = BitConverter.ToInt16(d, body + 14);

                    // WAVE_FORMAT_EXTENSIBLE: the real format code is the first field of the
                    // SubFormat GUID. Encoders write this for >2 channels or >16 bit.
                    if (format == 0xFFFE && chunkSize >= 40)
                        format = BitConverter.ToUInt16(d, body + 24);
                }
                else if (id == "data")
                {
                    dataAt = body;
                    dataLen = chunkSize;
                }
                pos = body + chunkSize + (chunkSize & 1);
            }

            if (!sawFmt) throw new Exception("the WAV file has no 'fmt ' chunk, it is damaged: " + path);
            if (dataAt < 0) throw new Exception("the WAV file has no 'data' chunk, it is damaged: " + path);
            if (format != 1 && !(format == 3 && bits == 32))
                throw new Exception("unsupported WAV encoding: " + FormatName(format) +
                                    ". Only uncompressed PCM (8/16/24/32 bit) and 32 bit float work. Re-encode with: " +
                                    "ffmpeg -i \"" + path + "\" -acodec pcm_s16le -ar 44100 -ac 1 \"output.wav\"");
            if (bits != 8 && bits != 16 && bits != 24 && bits != 32)
                throw new Exception("unsupported bit depth " + bits + " (expected 8, 16, 24 or 32): " + path);
            if (channels < 1 || channels > 8)
                throw new Exception("implausible channel count " + channels + ": " + path);
            if (sampleRate < 4000 || sampleRate > 192000)
                throw new Exception("implausible sample rate " + sampleRate + " Hz: " + path);

            int bytesPerSample = bits / 8;
            int total = dataLen / bytesPerSample;
            total -= total % channels;
            if (total < channels)
                throw new Exception("the WAV file contains no audio data: " + path);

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
                }
            }

            AudioClip c = AudioClip.Create(name, total / channels, channels, sampleRate, false);
            if (c == null) throw new Exception("Unity refused to create an AudioClip for " + path);
            c.SetData(samples, 0);
            Log.Out(BoomHeadshotMod.LogPrefix + name + " loaded (" + channels + "ch " + sampleRate + "Hz " +
                    bits + "bit, " + (total / channels / (float)sampleRate).ToString("0.00") + "s) from " + path);
            return c;
        }

        static string Ascii(byte[] d, int offset, int len)
        {
            if (offset < 0 || offset + len > d.Length) return "";
            return Encoding.ASCII.GetString(d, offset, len);
        }

        // Names what the player actually handed us, so the fix is obvious from the message.
        static string SniffFormat(byte[] d)
        {
            if (d.Length >= 3 && d[0] == (byte)'I' && d[1] == (byte)'D' && d[2] == (byte)'3') return "an MP3 file";
            if (d.Length >= 2 && d[0] == 0xFF && (d[1] & 0xE0) == 0xE0) return "an MP3 file";
            if (Ascii(d, 0, 4) == "OggS") return "an Ogg/Vorbis file";
            if (Ascii(d, 0, 4) == "fLaC") return "a FLAC file";
            if (Ascii(d, 0, 4) == "FORM") return "an AIFF file";
            if (Ascii(d, 4, 4) == "ftyp") return "an MP4/M4A file";
            if (d.Length >= 4 && d[0] == 0x1A && d[1] == 0x45 && d[2] == 0xDF && d[3] == 0xA3) return "a Matroska/WebM file";
            if (Ascii(d, 0, 2) == "PK") return "a ZIP archive";
            return "some other file format";
        }

        static string FormatName(int format)
        {
            switch (format)
            {
                case 2: return "Microsoft ADPCM (code 2)";
                case 6: return "A-law (code 6)";
                case 7: return "mu-law (code 7)";
                case 17: return "IMA/DVI ADPCM (code 17)";
                case 49: return "GSM 6.10 (code 49)";
                case 80: return "MPEG-1 audio (code 80)";
                case 85: return "MP3 inside a WAV container (code 85)";
                case 0xFFFE: return "WAVE_FORMAT_EXTENSIBLE with an unsupported subformat";
                default: return "format code " + format;
            }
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

                Boom.Play(Settings.Voice, Settings.Volume, world.GetPrimaryPlayer());
            }
            catch (Exception e)
            {
                Log.Warning(BoomHeadshotMod.LogPrefix + "headshot hook failed: " + e);
            }
        }
    }
}
