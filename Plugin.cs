// SnsClawInstant: Sword & Shield - the Clutch Claw Uppercut (3:65 WP_01::CLAW_UPPER_START) starts the moment the
// clutch-claw input is pressed during a dodge, instead of the game's fixed start at about 0.43 s into the dodge.
// The FSM file is not touched. Only the main player's action is changed, with the game's own "start action"
// function (the pointer SharpPluginLoader found), called with a proper int ActionInfo.
// SharpPluginLoader 2.0's ActionController.DoAction(int, int) is NOT used: it passes the ids as floats, which
// crashed the game in testing.
//
// It also plays the uppercut wind-up (3:65) and the clutch-claw tenderize stabs (3:42) faster, by locking the
// animation speed of the player's animation layer while those actions play.
//
// Optional log file (off by default, WriteLog): nativePC\plugins\CSharp\SnsClawInstant\logs\. It holds the
// main player's actions while Sword & Shield is out and the result of each uppercut. It never holds raw key,
// mouse or pad input.
//
// Clutch-claw input: the controller buttons in ClawButtons (L2 by default) and the keyboard keys / mouse buttons
// in ClawKeys / ClawMouseButtons. Only those configured inputs are polled for the feature. While ClawKeys and
// ClawMouseButtons are both empty and AutoLearn is on, a small fixed list of candidate keys / mouse buttons
// (LearnCandidates below) is polled during dodges, in memory only; when the game itself starts an uppercut from a
// dodge, the candidates pressed during that dodge are noted, and once the same single candidate is seen in
// LearnNeeded uppercuts in a row, it is written to the config as the clutch-claw input.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Actions;
using SharpPluginLoader.Core.Components;
using SharpPluginLoader.Core.Configuration;
using SharpPluginLoader.Core.Entities;
using SharpPluginLoader.Core.IO;

namespace SnsClawInstant
{
    public class Config : IConfig
    {
        public string Name { get; set; } = "SnsClawInstant";
        // SharpPluginLoader's config-format field (not the mod version).
        public string Version { get; set; } = "1";
        // false = never starts the uppercut early (the speed changes still work).
        public bool Enabled { get; set; } = true;
        // Controller buttons that mean "clutch claw" (SharpPluginLoader's Button names, PS4 style: L2, R1, ...).
        public List<string> ClawButtons { get; set; } = new() { "L2" };
        // Keyboard keys that mean "clutch claw" (SharpPluginLoader's Key names: LeftShift, LeftControl, Q, ...).
        public List<string> ClawKeys { get; set; } = new();
        // Mouse buttons that mean "clutch claw": Left, Right, Middle, XButton1 (back), XButton2 (forward).
        public List<string> ClawMouseButtons { get; set; } = new();
        // Learn the keyboard key / mouse button (from a fixed candidate list) from the game's own uppercuts while
        // ClawKeys and ClawMouseButtons are both empty.
        public bool AutoLearn { get; set; } = true;
        // How many game-started uppercuts in a row must show the same single candidate before it is used.
        public int LearnNeeded { get; set; } = 2;
        // Actions during which a claw press starts the uppercut, "set:id" or "set:first-last".
        // 3:18 DODGE, 3:19 DODGE_STRAIGHT (the dodge that cancels an attack), 3:20 DODGE_L, 3:21 DODGE_R, 3:22 DODGE_B.
        // 3:94 DODGE_TO_MOVE is left out on purpose, so the slinger can still be used right after a dodge.
        public List<string> AllowFrom { get; set; } = new() { "3:18-22" };
        // Seconds from the start of the dodge before the uppercut may start (the game's own start is about 0.43 s).
        public float MinDelay { get; set; } = 0.10f;
        // A press earlier than MinDelay is kept, and the uppercut starts as soon as MinDelay is reached.
        public bool KeepEarlyPress { get; set; } = true;
        // The uppercut start action.
        public string UpperAction { get; set; } = "3:65";
        // Master switch for this plugin's own log file. false = no log file and no logs folder are created.
        public bool WriteLog { get; set; } = false;
        // With WriteLog on: write every action of the main player (while Sword & Shield is out) to the log.
        // With it off, only dodges, the uppercut and its follow-ups are written.
        public bool LogAllActions { get; set; } = false;
        // Wind-up speed: animation speed multiplier while one of WindupActions is the current action (1 = off).
        // Works on its own, whether Enabled is on or off, and for uppercuts started by the game too.
        public float WindupSpeed { get; set; } = 2.0f;
        // Actions sped up by WindupSpeed. 3:65 = CLAW_UPPER_START (the wind-up). 3:66 CLAW_UPPER_ATTACK can be added.
        public List<string> WindupActions { get; set; } = new() { "3:65" };
        // Safety: the speed goes back to normal after this many frames even if no other action started.
        public int WindupMaxFrames { get; set; } = 120;
        // Tenderize speed (the stabs while hanging on the monster with the clutch claw):
        // animation speed multiplier while one of TenderizeActions is the current action (1 = off).
        public float TenderizeSpeed { get; set; } = 1.5f;
        // Actions sped up by TenderizeSpeed. 3:42 = CLAW_EM_STICK_ATTACK (about 3.6 s at x1).
        public List<string> TenderizeActions { get; set; } = new() { "3:42" };
        // Safety: the speed goes back to normal after this many seconds even if no other action started.
        public float TenderizeMaxSeconds { get; set; } = 6.0f;
        // Internal marker of the defaults revision the config file was written with.
        public int DefaultsVersion { get; set; }
        public const int CurrentDefaults = 3;
    }

    public class Plugin : IPlugin
    {
        public const string ModVersion = "1.0.1";
        public string Name => "SnsClawInstant";
        public string Author => "LoneWolfYamamoto";

        private Config _config;
        private readonly HashSet<(int, int)> _allow = new();
        private (int, int) _upper = (3, 65);
        private readonly List<Button> _buttons = new();
        private readonly List<int> _clawVks = new();      // Windows virtual-key codes (keyboard and mouse)

        // Never start the uppercut from these: slinger aim, aim walk, and the uppercut itself.
        private static readonly HashSet<(int, int)> Never = new() { (3, 44), (3, 49), (3, 65), (3, 66), (3, 67), (3, 68), (3, 69) };
        // Dodges (and the dodge's end, 3:94): learning candidates are polled while in these and for a short time after.
        private static readonly HashSet<(int, int)> RollLike = new() { (3, 18), (3, 19), (3, 20), (3, 21), (3, 22), (3, 94) };
        private const double TailSeconds = 0.8;           // keep polling learning candidates this long after the dodge
        private const double IgnoreAtRollStart = 0.05;     // presses this close to the dodge start are taken as the dodge press

        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("user32.dll")] private static extern uint MapVirtualKeyW(uint uCode, uint uMapType);

        private static readonly Dictionary<string, int> MouseCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Left"] = 0x01, ["Right"] = 0x02, ["Middle"] = 0x04, ["XButton1"] = 0x05, ["XButton2"] = 0x06,
        };

        // The only inputs AutoLearn ever looks at: mouse buttons and a few keyboard keys that are plausible
        // clutch-claw bindings. Movement keys (W/A/S/D) and the usual dodge key (Space) are left out on purpose.
        private static readonly string[] LearnMouseCandidates = { "Left", "Right", "Middle", "XButton1", "XButton2" };
        private static readonly string[] LearnKeyCandidates =
            { "C", "E", "F", "G", "Q", "R", "T", "V", "X", "Z", "Tab", "CapsLock", "LeftShift", "LeftControl", "LeftAlt" };

        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private double Now => _clock.Elapsed.TotalSeconds;

        // ---------- log file (only with WriteLog) ----------
        private StreamWriter _w;
        private string _logPath;
        private readonly object _logLock = new();
        private int _errorsLogged;

        private void OpenLog()
        {
            try
            {
                var exe = Process.GetCurrentProcess().MainModule?.FileName;
                var root = exe != null ? Path.GetDirectoryName(exe) : Environment.CurrentDirectory;
                var dir = Path.Combine(root, "nativePC", "plugins", "CSharp", "SnsClawInstant", "logs");
                Directory.CreateDirectory(dir);
                _logPath = Path.Combine(dir, $"SnsClawInstant_{DateTime.Now:yyyy-MM-dd_HHmmss}.log");
                var fs = new FileStream(_logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                _w = new StreamWriter(fs, new UTF8Encoding(false)) { AutoFlush = true };
            }
            catch (Exception e)
            {
                _w = null;
                Log.Warn($"[SnsClawInstant] could not open its own log file: {e.Message}");
            }
        }

        private void Write(string s)
        {
            if (_w == null) return;
            lock (_logLock)
            {
                try { _w?.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {s}"); } catch { }
            }
        }

        private readonly HashSet<string> _errorsWarned = new();

        // Errors caught in SharpPluginLoader callbacks. The first error of each callback also goes to
        // SharpPluginLoader's own log, so a failure is visible even with WriteLog off.
        private void WriteError(string where, Exception e)
        {
            try
            {
                if (_errorsWarned.Add(where))
                    Log.Warn($"[SnsClawInstant] error in {where}: {e.GetType().Name}: {e.Message} (further errors here are only written to the plugin's own log, if WriteLog is on)");
            }
            catch { }
            if (_errorsLogged >= 20) return;   // do not flood the log if something fails every frame
            _errorsLogged++;
            Write($"error in {where}: {e.GetType().Name}: {e.Message}");
        }

        // ---------- input ----------
        private static bool GameInFront()
        {
            var w = GetForegroundWindow();
            if (w == IntPtr.Zero) return false;
            GetWindowThreadProcessId(w, out var pid);
            return pid == (uint)Environment.ProcessId;
        }

        // SharpPluginLoader's Key values are keyboard scan codes (0x80 = extended key).
        // Number-pad keys: Windows maps their scan codes to the arrow / Home / ... keys, so they are given here.
        private static readonly Dictionary<Key, int> NumPadVks = new()
        {
            [Key.NumPad0] = 0x60, [Key.NumPad1] = 0x61, [Key.NumPad2] = 0x62, [Key.NumPad3] = 0x63, [Key.NumPad4] = 0x64,
            [Key.NumPad5] = 0x65, [Key.NumPad6] = 0x66, [Key.NumPad7] = 0x67, [Key.NumPad8] = 0x68, [Key.NumPad9] = 0x69,
            [Key.NumPadPeriod] = 0x6E, [Key.Pause] = 0x13,
        };

        private static int KeyToVk(Key k)
        {
            if (NumPadVks.TryGetValue(k, out var nv)) return nv;
            int sc = (int)k;
            uint code = (sc & 0x80) != 0 ? (uint)(0xE000 | (sc & 0x7F)) : (uint)sc;
            return (int)MapVirtualKeyW(code, 3); // MAPVK_VSC_TO_VK_EX
        }

        private readonly bool[] _vkDown = new bool[256];

        // Returns true on the frame a configured claw input goes down. Only the configured inputs are read.
        private bool PollClaw(bool front)
        {
            bool claw = false;
            foreach (var vk in _clawVks)
            {
                bool d = front && (GetAsyncKeyState(vk) & 0x8000) != 0;
                if (d && !_vkDown[vk]) claw = true;
                _vkDown[vk] = d;
            }
            try { foreach (var b in _buttons) if (Input.IsPressed(b)) claw = true; } catch { }
            return claw;
        }

        // AutoLearn only: the fixed candidate list, as (config-style name, virtual-key code).
        private readonly List<(string name, int vk)> _candidates = new();
        private bool[] _candDown = Array.Empty<bool>();
        private bool _candLast;

        private void BuildCandidates()
        {
            _candidates.Clear();
            foreach (var m in LearnMouseCandidates)
                if (MouseCodes.TryGetValue(m, out var c)) _candidates.Add(("Mouse:" + m, c));
            foreach (var s in LearnKeyCandidates)
            {
                if (!Enum.TryParse<Key>(s, true, out var k)) continue;
                int vk = KeyToVk(k);
                if (vk > 0 && vk < 256) _candidates.Add(("Key:" + s, vk));
            }
            _candDown = new bool[_candidates.Count];
            _candLast = false;
        }

        // Polls only the candidate list. Presses (down edges) during the current dodge are kept in memory for
        // Learn(); nothing is written to any file.
        private void PollCandidates(bool front, double now)
        {
            bool resync = !_candLast; // states from before polling started are old: take them without edges
            for (int i = 0; i < _candidates.Count; i++)
            {
                bool d = front && (GetAsyncKeyState(_candidates[i].vk) & 0x8000) != 0;
                if (d != _candDown[i])
                {
                    _candDown[i] = d;
                    if (d && !resync && _rollStart >= 0 && now - _rollStart > IgnoreAtRollStart)
                        _rollPresses.Add((now - _rollStart, _candidates[i].name));
                }
            }
            _candLast = true;
        }

        // ---------- config ----------
        private static HashSet<(int, int)> ParseActions(IEnumerable<string> list, string what)
        {
            var set = new HashSet<(int, int)>();
            foreach (var s in list ?? Enumerable.Empty<string>())
            {
                var p = (s ?? "").Split(':');
                if (p.Length != 2 || !int.TryParse(p[0], out var st)) { Log.Warn($"[SnsClawInstant] ignored a bad entry in {what}: {s}"); continue; }
                var r = p[1].Split('-');
                if (r.Length == 1 && int.TryParse(r[0], out var one)) set.Add((st, one));
                else if (r.Length == 2 && int.TryParse(r[0], out var a) && int.TryParse(r[1], out var b))
                    for (int i = a; i <= b; i++) set.Add((st, i));
                else Log.Warn($"[SnsClawInstant] ignored a bad entry in {what}: {s}");
            }
            return set;
        }

        private void BuildInputs()
        {
            _buttons.Clear();
            foreach (var s in _config.ClawButtons ?? new List<string>())
                if (Enum.TryParse<Button>(s, true, out var b)) _buttons.Add(b);
                else Log.Warn($"[SnsClawInstant] unknown button in ClawButtons: {s}");
            _clawVks.Clear();
            foreach (var s in _config.ClawKeys ?? new List<string>())
            {
                if (Enum.TryParse<Key>(s, true, out var k))
                {
                    int vk = KeyToVk(k);
                    if (vk > 0 && vk < 256) _clawVks.Add(vk); else Log.Warn($"[SnsClawInstant] no Windows key code for {s}");
                }
                else Log.Warn($"[SnsClawInstant] unknown key in ClawKeys: {s}");
            }
            foreach (var s in _config.ClawMouseButtons ?? new List<string>())
                if (s != null && MouseCodes.TryGetValue(s, out var c)) _clawVks.Add(c);
                else Log.Warn($"[SnsClawInstant] unknown mouse button in ClawMouseButtons: {s}");
        }

        private bool HasKbmClaw() => (_config.ClawKeys?.Count ?? 0) + (_config.ClawMouseButtons?.Count ?? 0) > 0;
        private bool Learning => _config.AutoLearn && !HasKbmClaw();

        public PluginData Initialize() => new PluginData();

        public void OnLoad()
        {
            try
            {
                _config = ConfigManager.GetConfig<Config>(this);
                if (_config.DefaultsVersion < Config.CurrentDefaults) _config.DefaultsVersion = Config.CurrentDefaults;
                ConfigManager.SaveConfig<Config>(this); // writes the file with defaults on first run
            }
            catch (Exception e)
            {
                Log.Warn($"[SnsClawInstant] could not read the config, using defaults: {e.Message}");
                _config = new Config();
            }
            if (_config.WriteLog) OpenLog();

            try
            {
                if (_config.MinDelay < 0) _config.MinDelay = 0;

                _allow.Clear();
                foreach (var a in ParseActions(_config.AllowFrom, "AllowFrom")) _allow.Add(a);
                var up = ParseActions(new[] { _config.UpperAction }, "UpperAction");
                // 1.0.1: the game's start-action function does not check the set index (only the id), so a set
                // outside 0..3 could make it read unrelated memory and crash the game. Only accept sets 0..3.
                if (up.Count == 1 && up.First().Item1 >= 0 && up.First().Item1 <= 3) _upper = up.First();
                else
                {
                    if (!string.IsNullOrWhiteSpace(_config.UpperAction) && _config.UpperAction.Trim() != "3:65")
                        Log.Warn($"[SnsClawInstant] UpperAction \"{_config.UpperAction}\" is not one action in set 0-3; using 3:65");
                    _upper = (3, 65);
                }
                BuildInputs();
                BuildCandidates();
                _windup.Clear();
                foreach (var a in ParseActions(_config.WindupActions, "WindupActions")) _windup.Add(a);
                _tenderize.Clear();
                foreach (var a in ParseActions(_config.TenderizeActions, "TenderizeActions")) _tenderize.Add(a);
                BuildSpeeds();

                var msg = $"loaded {ModVersion}: enabled={_config.Enabled}, pad={string.Join(",", _buttons)}, keys={string.Join(",", _config.ClawKeys ?? new())}, " +
                          $"mouse={string.Join(",", _config.ClawMouseButtons ?? new())}, learning={Learning}, allow={string.Join(",", _config.AllowFrom ?? new())}, " +
                          $"min delay={_config.MinDelay:0.000}s, keep early press={_config.KeepEarlyPress}, upper={_upper.Item1}:{_upper.Item2}, " +
                          $"windup speed=x{_config.WindupSpeed:0.##} on {string.Join(",", _config.WindupActions ?? new())} (on={WindupOn}), max frames={_config.WindupMaxFrames}, " +
                          $"tenderize speed=x{_config.TenderizeSpeed:0.##} on {string.Join(",", _config.TenderizeActions ?? new())} (on={TenderizeOn}), max {_config.TenderizeMaxSeconds:0.#}s, " +
                          $"log file={(_w != null ? "on" : "off")}";
                Log.Info("[SnsClawInstant] " + msg);
                Write(msg);
            }
            catch (Exception e)
            {
                WriteError("OnLoad", e);   // also warns in SharpPluginLoader's log
            }
        }

        public void OnUnload()
        {
            Player p = null;
            try { p = Player.MainPlayer; } catch { }
            try { UnlockWindup(p, "unload"); } catch { }
            try { WriteSummary("unload"); } catch { }
            lock (_logLock) { try { _w?.Dispose(); } catch { } _w = null; }
        }

        // ---------- names ----------
        private readonly Dictionary<(int, int), string> _names = new();
        private bool _named;
        private int _nameRetries, _nameWait;
        private int _lastSet1Count = int.MinValue;   // size of action list 1 when the names were last checked

        private void ReadNames(Player player)
        {
            _named = true;
            _names.Clear();
            ActionController ac;
            try { ac = player.ActionController; } catch { return; }
            if (ac == null) return;
            for (int set = 1; set <= 3; set++)
            {
                try
                {
                    var list = ac.GetActionList(set);
                    if (list.Actions == IntPtr.Zero || list.Count <= 0 || list.Count > 4000) continue;
                    for (int id = 0; id < list.Count; id++)
                    {
                        try { var a = list[id]; if (a != null && a.Instance != IntPtr.Zero && !string.IsNullOrEmpty(a.Name)) _names[(set, id)] = a.Name; } catch { }
                    }
                }
                catch { }
            }
            Write($"action names read: {_names.Count}; upper {_upper.Item1}:{_upper.Item2} = {NameOf(_upper)}");
        }

        private string NameOf((int, int) k) => _names.TryGetValue(k, out var n) ? n : "?";
        private static string K((int, int) k) => $"{k.Item1}:{k.Item2}";

        // ---------- action tracking ----------
        private (int, int) _act = (-1, -1);
        private double _actStart;
        private bool _firing;               // inside our own call of the game's DoAction
        private double _lastFireTime = -10;
        private (int, int) _preFireKey = (-1, -1);
        private double _firePressElapsed;
        private double? _pending;           // press kept until MinDelay (seconds into the dodge)
        private bool _firedThisAction;
        private double _rollStart = -1;     // start of the current dodge (3:18-22); 3:94 continues it
        private double _windowUntil = -1;
        private readonly List<(double t, string name)> _rollPresses = new();   // AutoLearn only, in memory

        private class Attempt
        {
            public int N;
            public double T0;
            public (int, int) From;
            public double FromElapsed;
            public bool ByPlugin;
            public double PressElapsed;
            public double? T66;
            public float Speed;
        }
        private Attempt _att;
        private int _nAtt, _nPlugin, _nGame, _nLatch, _nMiss, _nOther, _nFire;

        private static bool IsMainPlayer(Player player)
        {
            var main = Player.MainPlayer;
            return main != null && player != null && main.Instance == player.Instance;
        }

        private static bool IsSns(Player p)
        {
            try { return p != null && p.CurrentWeaponType == WeaponType.SwordAndShield; } catch { return false; }
        }

        public void OnPlayerAction(Player player, ref ActionInfo action)
        {
            if (_config == null) return;
            try
            {
                if (!IsMainPlayer(player) || !IsSns(player)) return;
                OnActionStart(player, (action.ActionSet, action.ActionId), Now, _firing, "");
            }
            catch (Exception e) { WriteError("OnPlayerAction", e); }
        }

        private void OnActionStart(Player player, (int, int) key, double now, bool byPlugin, string note)
        {
            var prev = _act;
            double prevElapsed = now - _actStart;
            try
            {
                if (_config.LogAllActions || RollLike.Contains(key) || Tracked(key))
                    Write($"action {K(key)} {NameOf(key)}  (after {K(prev)} {prevElapsed:0.000}s){(byPlugin ? "  [started by SnsClawInstant]" : "")}{note}");

                // how long the tenderize took
                if (_tenderize.Contains(prev) && !_tenderize.Contains(key))
                {
                    _nTend++;
                    Write($"  tenderize {K(prev)} took {prevElapsed:0.000}s (x{_tendSpeed:0.##}{(_tendCut ? ", speed limit reached before the end" : "")}; about 3.6 s at x1), then {K(key)} {NameOf(key)}");
                }

                // wind-up / tenderize speed: lock while such an action plays, back to normal on any other action
                if (_speedOf.TryGetValue(key, out var sp)) LockWindup(player, key, sp);
                else if (_locked) UnlockWindup(player, $"next action {K(key)}");
                if (_tenderize.Contains(key) && !_tenderize.Contains(prev)) { _tendSpeed = _locked ? _lockedSpeed : 1f; _tendCut = false; }

                // the uppercut and what follows it
                if (key == _upper)
                {
                    if (_att != null) FinishAttempt($"unfinished, next uppercut started", ref _nOther);
                    _nAtt++;
                    _att = new Attempt { N = _nAtt, T0 = now, From = prev, FromElapsed = prevElapsed, ByPlugin = byPlugin, PressElapsed = _firePressElapsed, Speed = _locked ? _lockedSpeed : 1f };
                    if (byPlugin) _nPlugin++; else _nGame++;
                    Write(byPlugin
                        ? $"UPPER #{_nAtt} started by SnsClawInstant from {K(prev)} {NameOf(prev)} at {prevElapsed:0.000}s (pressed at {_firePressElapsed:0.000}s)"
                        : $"UPPER #{_nAtt} started by the game from {K(prev)} {NameOf(prev)} at {prevElapsed:0.000}s");
                    if (!byPlugin && Learning && RollLike.Contains(prev) && _rollStart >= 0)
                    {
                        // decide a few frames later, so a claw press that the game used at once
                        // (and that this plugin had not polled yet) is in the list too
                        _learnAt = now; _learnRollStart = _rollStart; _learnFrames = 0;
                    }
                }
                else if (_att != null)
                {
                    if (key == (3, 66) && _att.T66 == null)
                    {
                        _att.T66 = now;
                        Write($"  #{_att.N} windup 3:65 -> 3:66 {now - _att.T0:0.000}s (windup speed x{_att.Speed:0.##}; about 0.81 s at x1, about {0.81 / Math.Max(1f, _att.Speed):0.00} s expected if the windup follows the animation)");
                    }
                    else if (key == (3, 68)) FinishAttempt($"LATCHED (3:68) {now - _att.T0:0.000}s after 3:65", ref _nLatch);
                    else if (key == (3, 67)) FinishAttempt($"MISSED (3:67) {now - _att.T0:0.000}s after 3:65", ref _nMiss);
                    else FinishAttempt($"cut by {K(key)} {NameOf(key)} {now - _att.T0:0.000}s after 3:65", ref _nOther);
                }

                // dodge window for learning
                if (RollLike.Contains(key))
                {
                    if (key != (3, 94) || _rollStart < 0)
                    {
                        _rollStart = now; _rollPresses.Clear();
                    }
                    _windowUntil = double.MaxValue;
                }
                else if (_windowUntil == double.MaxValue)
                {
                    _windowUntil = now + TailSeconds;
                }
                if (!RollLike.Contains(key) && key != _upper) _rollStart = -1;
            }
            catch (Exception e) { WriteError("OnActionStart", e); }
            finally
            {
                // always follow the new action, so a failure above is not repeated every frame
                _act = key;
                _actStart = now;
                _pending = null;
                _firedThisAction = false;
            }
        }

        private static bool Tracked((int, int) k) => k.Item1 == 3 && k.Item2 >= 65 && k.Item2 <= 69;

        private void FinishAttempt(string result, ref int counter)
        {
            counter++;
            var a = _att;
            _att = null;
            Write($"  #{a.N} result: {result}; {(a.ByPlugin ? "by SnsClawInstant" : "by the game")} from {K(a.From)} at {a.FromElapsed:0.000}s" +
                  (a.T66.HasValue ? $", windup {a.T66.Value - a.T0:0.000}s at x{a.Speed:0.##}" : ", no 3:66"));
        }

        private void WriteSummary(string when)
        {
            Write($"summary ({when}): uppercuts {_nAtt} (by SnsClawInstant {_nPlugin}, by the game {_nGame}), latched {_nLatch}, missed {_nMiss}, other {_nOther}; DoAction calls {_nFire}; tenderizes {_nTend}");
        }

        // ---------- learning ----------
        private readonly List<HashSet<string>> _learnSets = new();

        private double _learnAt = -1, _learnRollStart = -1;
        private int _learnFrames;
        private const double LearnLateWindow = 0.10;   // presses up to this long after the 3:65 start still count

        private void Learn()
        {
            if (!Learning) return;
            double limit = _learnAt - _learnRollStart + LearnLateWindow;
            var set = new HashSet<string>(_rollPresses.Where(p => p.t <= limit).Select(p => p.name));
            if (set.Count == 0) { Write("  learn: no candidate input pressed during this dodge"); return; }
            _learnSets.Add(set);
            int need = Math.Max(1, _config.LearnNeeded);
            if (_learnSets.Count < need) { Write($"  learn: {_learnSets.Count} of {need} uppercuts seen"); return; }
            var last = _learnSets.Skip(_learnSets.Count - need).ToList();
            var common = new HashSet<string>(last[0]);
            foreach (var s in last.Skip(1)) common.IntersectWith(s);
            if (common.Count != 1)
            {
                Write($"  learn: not decided yet ({common.Count} candidates common to the last {need})");
                return;
            }
            var name = common.First();
            if (name.StartsWith("Mouse:")) _config.ClawMouseButtons = new List<string> { name.Substring(6) };
            else _config.ClawKeys = new List<string> { name.Substring(4) };
            try { ConfigManager.SaveConfig<Config>(this); } catch (Exception e) { Log.Warn($"[SnsClawInstant] could not save the config: {e.Message}"); }
            BuildInputs();
            _learnSets.Clear();
            _rollPresses.Clear();
            Write($"LEARNED the clutch-claw input: {name} (written to SnsClawInstant.json). From now on it starts the uppercut early.");
            Log.Info($"[SnsClawInstant] learned the clutch-claw input: {name}");
        }

        // ---------- starting the uppercut ----------
        // The game's "start action" function, from the pointer SharpPluginLoader found ("ActionController:DoAction").
        private static IntPtr _doActionPtr;
        private static bool _doActionLooked;

        private IntPtr DoActionPointer()
        {
            if (_doActionLooked) return _doActionPtr;
            _doActionLooked = true;
            try
            {
                var f = typeof(ActionController).GetField("DoActionFunc", BindingFlags.NonPublic | BindingFlags.Static);
                var nf = f?.GetValue(null);
                var p = nf?.GetType().GetProperty("NativePointer", BindingFlags.Public | BindingFlags.Instance);
                _doActionPtr = p != null ? (IntPtr)p.GetValue(nf) : IntPtr.Zero;
            }
            catch (Exception e) { Log.Warn($"[SnsClawInstant] could not find the game's DoAction: {e.Message}"); }
            Log.Info($"[SnsClawInstant] game DoAction {(_doActionPtr != IntPtr.Zero ? "found" : "NOT found")}");
            Write($"game DoAction {(_doActionPtr != IntPtr.Zero ? "found" : "NOT found")}");
            return _doActionPtr;
        }

        private unsafe int StartAction(ActionController ac, (int, int) a)
        {
            var fn = DoActionPointer();
            if (fn == IntPtr.Zero || ac == null || ac.Instance == IntPtr.Zero) return -1;
            var info = new ActionInfo(a.Item1, a.Item2);
            return ((delegate* unmanaged<IntPtr, ActionInfo*, byte>)fn)(ac.Instance, &info);
        }

        private void Fire(ActionController ac, (int, int) from, double elapsed, double pressElapsed)
        {
            _firedThisAction = true;
            _pending = null;
            _firePressElapsed = pressElapsed;
            _preFireKey = from;
            _lastFireTime = Now;
            _nFire++;
            int ret;
            _firing = true;
            try { ret = StartAction(ac, _upper); }
            catch (Exception e) { ret = -2; Log.Warn($"[SnsClawInstant] DoAction failed: {e.Message}"); Write($"DoAction failed: {e.Message}"); }
            finally { _firing = false; }
            string now;
            try
            {
                var after = ac.CurrentAction;
                var afterKey = (after.ActionSet, after.ActionId);
                now = $"{after.ActionSet}:{after.ActionId}" + (afterKey == _upper ? "" : "  (NOT YET 3:65: refused, or applied a frame later)");
            }
            catch (Exception e) { now = $"unknown ({e.GetType().Name})"; }
            Write($"FIRE {K(_upper)} from {K(from)} {NameOf(from)} at {elapsed:0.000}s (pressed at {pressElapsed:0.000}s); game returned {ret}; action now {now}");
        }

        // ---------- every frame ----------
        public void OnUpdate(float deltaTime)
        {
            if (_config == null) return;
            try { Update(); }
            catch (Exception e) { WriteError("OnUpdate", e); }
        }

        private void Update()
        {
            Player main;
            try { main = Player.MainPlayer; } catch { return; }
            if (main == null || !IsSns(main))
            {
                if (_locked) UnlockWindup(main, "not sword and shield");
                _act = (-1, -1); _pending = null; _candLast = false; return;
            }
            if (!_named) ReadNames(main);
            else if (_names.Count == 0 && _nameRetries < 5 && ++_nameWait > 600) { _nameWait = 0; _nameRetries++; ReadNames(main); }

            ActionController ac;
            try { ac = main.ActionController; } catch { return; }
            if (ac == null) return;
            if (_w != null)
            {
                // 1.0.1: the common action list (set 1) is swapped between the hub list and the field list after
                // the stage change, which comes after OnQuestLeave. Re-read the names (used only in the log) when
                // its size changes.
                int n1;
                try { n1 = ac.GetActionList(1).Count; } catch { n1 = -1; }
                if (n1 != _lastSet1Count) { if (_lastSet1Count != int.MinValue) _named = false; _lastSet1Count = n1; }
            }
            double now = Now;
            (int, int) key;
            try
            {
                var cur = ac.CurrentAction;
                key = (cur.ActionSet, cur.ActionId);
            }
            catch { return; }
            if (key != _act && _act == _upper && key == _preFireKey && now - _lastFireTime < 0.1)
            {
                // our DoAction was reported (OnPlayerAction) but CurrentAction still shows the dodge: wait a few frames
            }
            else if (key != _act)
            {
                // OnPlayerAction did not report it (or reported something else): follow the real current action
                bool mine = key == _upper && now - _lastFireTime < 0.2;
                OnActionStart(main, key, now, mine, "  (seen in update)");
            }
            if (_locked)
            {
                _lockedFrames++;
                if (!_speedOf.ContainsKey(key) && _lockedFrames > 2) UnlockWindup(main, $"sped-up action over, now {K(key)}");
                else if (_lockedIsTenderize ? now - _lockTime > Math.Max(0.5f, _config.TenderizeMaxSeconds)
                                            : _lockedFrames > Math.Max(1, _config.WindupMaxFrames))
                {
                    if (_lockedIsTenderize) _tendCut = true;
                    UnlockWindup(main, "safety limit");
                }
            }

            bool scan = Learning && (RollLike.Contains(key) || now < _windowUntil);
            bool clawPressed;
            try
            {
                bool front = GameInFront();
                clawPressed = PollClaw(front);
                if (scan) PollCandidates(front, now); else _candLast = false;
            }
            catch { return; }
            double el = now - _actStart;

            if (_learnAt >= 0 && ++_learnFrames >= 3 && now - _learnAt >= 0.05)
            {
                try { Learn(); } catch (Exception e) { WriteError("Learn", e); }
                _learnAt = -1;
            }

            if (!_config.Enabled) return;
            if (now - _lastFireTime < 0.1) return; // never two starts right after each other
            bool allowed = _allow.Contains(key) && !Never.Contains(key) && !_firedThisAction;
            if (!allowed) { _pending = null; return; }

            if (clawPressed)
            {
                if (el >= _config.MinDelay) { Fire(ac, key, el, el); return; }
                if (_config.KeepEarlyPress && !_pending.HasValue)
                {
                    _pending = el;
                    Write($"  claw press at {el:0.000}s kept until {_config.MinDelay:0.000}s");
                }
            }
            if (_pending.HasValue && el >= _config.MinDelay) Fire(ac, key, el, _pending.Value);
        }

        public void OnWeaponChange(Player player, WeaponType weaponType, int weaponId)
        {
            try
            {
                if (!IsMainPlayer(player)) return;
                _named = false; // action lists change with the weapon
                if (_locked) UnlockWindup(player, "weapon change");
            }
            catch (Exception e) { WriteError("OnWeaponChange", e); }
        }

        public void OnQuestEnter(int questId)
        {
            _named = false;
            Write($"quest enter {questId}");
        }

        public void OnQuestLeave(int questId)
        {
            _named = false;
            if (_locked) { try { UnlockWindup(Player.MainPlayer, "quest leave"); } catch { } }
            try { WriteSummary($"quest leave {questId}"); } catch { }
        }

        // ---------- wind-up / tenderize speed ----------
        // SharpPluginLoader 2.0: LockSpeed puts the layer in a list whose speed is written on every animation update;
        // UnlockSpeed only takes it out of the list and leaves the last speed in place, so the speed is also set back here.
        private readonly HashSet<(int, int)> _windup = new();
        private readonly HashSet<(int, int)> _tenderize = new();
        private readonly Dictionary<(int, int), float> _speedOf = new();   // action -> speed, both kinds together
        private static bool SpeedOk(float s) => s >= 0.1f && s <= 5f && Math.Abs(s - 1f) > 0.001f;
        private bool WindupOn => SpeedOk(_config.WindupSpeed) && _windup.Count > 0;
        private bool TenderizeOn => SpeedOk(_config.TenderizeSpeed) && _tenderize.Count > 0;
        private bool _locked;
        private bool _lockedIsTenderize;
        private int _lockedFrames;
        private float _savedSpeed = 1f;
        private float _lockedSpeed = 1f;
        private float _tendSpeed = 1f;
        private bool _tendCut;
        private int _nTend;
        private double _lockTime;
        private IntPtr _lockedLayer = IntPtr.Zero;   // native pointer of the layer that was locked

        private void BuildSpeeds()
        {
            _speedOf.Clear();
            if (WindupOn) foreach (var a in _windup) _speedOf[a] = _config.WindupSpeed;
            if (TenderizeOn) foreach (var a in _tenderize) _speedOf[a] = _config.TenderizeSpeed;
            // never speed up the dodges this plugin starts the uppercut from
            foreach (var a in RollLike)
                if (_speedOf.Remove(a)) Write($"  {K(a)} is a dodge; it is not sped up (left out of WindupActions / TenderizeActions)");
        }

        // the speed to write back after a lock: the speed seen before the lock when it looks normal (0.9-1.1),
        // otherwise 1, so a leftover x1.5 or x2 is never taken as "normal".
        private float BackSpeed() => _savedSpeed >= 0.9f && _savedSpeed <= 1.1f ? _savedSpeed : 1f;

        private void LockWindup(Player player, (int, int) key, float speed)
        {
            try
            {
                var layer = player?.AnimationLayer;
                if (layer == null) { Write($"  speed lock skipped for {K(key)}: no animation layer"); return; }
                if (_locked && _lockedLayer != IntPtr.Zero && _lockedLayer != layer.Instance)
                {
                    // a different layer than the one locked before: unlock fully (the old layer is not written to,
                    // it may be gone), then lock the new one as a fresh lock
                    UnlockWindup(player, "animation layer changed");
                }
                if (!_locked)
                {
                    try { _savedSpeed = layer.Speed; } catch { _savedSpeed = 1f; }
                }
                _lockTime = Now;   // the time limit counts from the latest locked action
                layer.LockSpeed(speed);
                _lockedLayer = layer.Instance;
                _locked = true;
                _lockedSpeed = speed;
                _lockedIsTenderize = TenderizeOn && _tenderize.Contains(key);
                _lockedFrames = 0;
                Write($"  speed locked x{speed:0.##} for {K(key)} {NameOf(key)} (speed before: {_savedSpeed:0.###})");
            }
            catch (Exception e) { Write($"  speed lock failed: {e.Message}"); }
        }

        private void UnlockWindup(Player player, string why)
        {
            if (!_locked) return;
            _locked = false;
            float back = BackSpeed();
            string done;
            try
            {
                // removes only the entry in SharpPluginLoader's list (no game memory is touched), so it is safe
                // even when the player is gone
                if (_lockedLayer != IntPtr.Zero) new AnimationLayerComponent(_lockedLayer).UnlockSpeed();
                var layer = player?.AnimationLayer;
                if (layer != null && layer.Instance == _lockedLayer)
                {
                    layer.Speed = back;
                    done = $"speed set to {back:0.###}";
                }
                else done = "lock removed; speed not written (player or layer changed)";
            }
            catch (Exception e) { done = "failed: " + e.Message; }
            _lockedLayer = IntPtr.Zero;
            Write($"  speed back to normal ({why}): {done}; locked {Now - _lockTime:0.000}s, {_lockedFrames} frames");
        }
    }
}
