using System.Collections.Generic;
using UnityEngine;

namespace AD
{
    /// Tiny retro sound effects generated in code (no audio files needed yet).
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class Sfx : MonoBehaviour
    {
        static Sfx _i;
        AudioSource _src;
        readonly Dictionary<string, AudioClip> _clips = new();

        public static void Play(string name, float volume = 0.5f)
        {
            if (_i == null)
            {
                var go = new GameObject("Sfx");
                DontDestroyOnLoad(go);
                _i = go.AddComponent<Sfx>();
                _i._src = go.AddComponent<AudioSource>();
            }
            _i._src.PlayOneShot(_i.Get(name), volume);
        }

        AudioClip Get(string name)
        {
            if (_clips.TryGetValue(name, out var c)) return c;
            c = name switch
            {
                "jump" => Sweep(0.12f, 300, 620, Wave.Square, 0.25f),
                "coin" or "coin1" => Arp(new[] { 988f, 1319f }, 0.07f),
                "coin2" => Arp(new[] { 1047f, 1397f }, 0.07f),
                "coin3" => Arp(new[] { 1175f, 1568f }, 0.07f),
                "coin4" => Arp(new[] { 1319f, 1760f }, 0.07f),
                "coin5" => Arp(new[] { 1397f, 1760f, 2093f }, 0.06f),
                "bump" => Sweep(0.08f, 180, 120, Wave.Square, 0.3f),
                "power" => Arp(new[] { 523f, 784f, 1047f, 1568f, 2093f }, 0.06f),
                "shield" => Sweep(0.25f, 900, 300, Wave.Saw, 0.2f),
                "stomp" => Sweep(0.12f, 400, 120, Wave.Square, 0.35f),
                "hurt" => Sweep(0.3f, 380, 90, Wave.Saw, 0.3f),
                "postcard" => Arp(new[] { 523f, 659f, 784f, 1047f }, 0.09f),
                "talk" => Sweep(0.05f, 700, 650, Wave.Square, 0.15f),
                "deny" => Arp(new[] { 220f, 180f }, 0.09f),
                "win" => Arp(new[] { 523f, 659f, 784f, 1047f, 784f, 1047f }, 0.12f),
                "checkpoint" => Arp(new[] { 659f, 988f }, 0.1f),
                _ => Sweep(0.05f, 440, 440, Wave.Square, 0.2f)
            };
            _clips[name] = c;
            return c;
        }

        enum Wave { Square, Saw }
        const int Rate = 22050;

        static AudioClip Sweep(float dur, float f0, float f1, Wave w, float vol)
        {
            int n = (int)(dur * Rate);
            var data = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = Mathf.Lerp(f0, f1, t);
                phase += f / Rate;
                float p = (float)(phase % 1.0);
                float s = w == Wave.Square ? (p < 0.5f ? 1 : -1) : p * 2 - 1;
                data[i] = s * vol * (1 - t);
            }
            var clip = AudioClip.Create("sfx", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Arp(float[] notes, float each)
        {
            int per = (int)(each * Rate);
            var data = new float[per * notes.Length];
            for (int k = 0; k < notes.Length; k++)
            {
                double phase = 0;
                for (int i = 0; i < per; i++)
                {
                    phase += notes[k] / Rate;
                    float s = (phase % 1.0) < 0.5 ? 1 : -1;
                    data[k * per + i] = s * 0.18f * (1 - (float)i / per * 0.7f);
                }
            }
            var clip = AudioClip.Create("arp", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
