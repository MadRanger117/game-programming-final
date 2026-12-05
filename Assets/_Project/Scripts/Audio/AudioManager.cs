using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>Music/ambience mixer plus pooled 2D and 3D one-shot sources.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        AudioSource musicCalm, musicDread, ambience;
        readonly List<AudioSource> pool3D = new List<AudioSource>();
        readonly List<AudioSource> pool2D = new List<AudioSource>();
        int next3D, next2D;

        public float Dread;              // 0 = calm music, 1 = dread music
        public float AmbienceVolume = 0.45f;
        public float AmbiencePitch = 1f;
        public float MusicVolume = 0.35f;
        /// <summary>0..1: the calm café music drifts out of tune (later stages).</summary>
        public float MusicWarp;
        float dreadSmoothed, tapeT, tapeHold, tapeDur;
        /// <summary>0 on the title screen (silent), fades to 1 once the game starts.</summary>
        float started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        void Awake()
        {
            I = this;
            musicCalm = Loop("MusicCalm", ProcAudio.Get(Sfx.MusicCalm));
            musicDread = Loop("MusicDread", ProcAudio.Get(Sfx.MusicDread));
            ambience = Loop("Ambience", ProcAudio.Get(Sfx.CafeAmbience));
            musicDread.volume = 0;
            for (int i = 0; i < 28; i++)
            {
                var s = Child("Sfx3D_" + i);
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.5f;
                s.maxDistance = 25f;
                s.dopplerLevel = 0f;
                pool3D.Add(s);
            }
            for (int i = 0; i < 10; i++) pool2D.Add(Child("Sfx2D_" + i));
        }

        void OnDestroy() { if (I == this) I = null; }

        AudioSource Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            return s;
        }

        AudioSource Loop(string name, AudioClip clip)
        {
            var s = Child(name);
            s.clip = clip;
            s.loop = true;
            s.spatialBlend = 0;
            s.Play();
            return s;
        }

        void Update()
        {
            var gm = GameManager.I;
            // The title screen is silent; the café music fades in when the player presses Play.
            bool onMenu = gm == null || gm.State == GameState.Menu;
            if (onMenu)
            {
                started = 0f;
                if (musicCalm.isPlaying) { musicCalm.Stop(); musicDread.Stop(); ambience.Stop(); }
                return;
            }
            if (!musicCalm.isPlaying) { musicCalm.Play(); musicDread.Play(); ambience.Play(); }
            started = Mathf.MoveTowards(started, 1f, Time.unscaledDeltaTime / 2.5f);

            dreadSmoothed = Mathf.MoveTowards(dreadSmoothed, Dread, Time.unscaledDeltaTime * 0.15f);
            musicCalm.volume = MusicVolume * (1f - dreadSmoothed) * started;
            musicDread.volume = MusicVolume * 1.3f * dreadSmoothed * started;
            float pitch = Mathf.Lerp(1f, 0.94f, dreadSmoothed) + Mathf.Sin(Time.unscaledTime * 0.7f) * 0.035f * MusicWarp;
            if (tapeT > 0)
            {
                // tape-stop: pitch slides to nothing, holds in silence, then the music comes back
                tapeT -= Time.unscaledDeltaTime;
                float el = tapeDur + tapeHold - tapeT;
                float k = el < tapeDur ? 1f - el / tapeDur : 0f;
                pitch *= Mathf.Max(0.02f, k);
                musicCalm.volume *= el < tapeDur ? 1f : 0f;
                musicDread.volume *= el < tapeDur ? 1f : 0f;
                ambience.volume = el < tapeDur ? ambience.volume : 0f;
            }
            musicCalm.pitch = pitch;
            ambience.volume = Mathf.MoveTowards(ambience.volume, AmbienceVolume * started, Time.unscaledDeltaTime * 0.2f);
            ambience.pitch = Mathf.MoveTowards(ambience.pitch, AmbiencePitch, Time.unscaledDeltaTime * 0.05f);

            bool paused = gm != null && (gm.State == GameState.Paused || gm.State == GameState.GameOver);
            foreach (var s in pool3D) if (paused && s.isPlaying) s.Pause(); else if (!paused) s.UnPause();
        }

        /// <summary>True while the music is actually playing at a non-zero volume.</summary>
        public bool MusicAudible => (musicCalm.isPlaying && musicCalm.volume > 0.001f) || (musicDread.isPlaying && musicDread.volume > 0.001f);

        /// <summary>The music winds down like a stopped tape, stays silent for a moment, then resumes.</summary>
        public void TapeStop(float slide, float hold)
        {
            tapeDur = slide; tapeHold = hold; tapeT = slide + hold;
            Play2D(Sfx.TapeStop, 0.5f);
        }

        public static void Play2D(Sfx s, float vol = 1f, float pitch = 1f)
        {
            if (I == null) return;
            var src = I.pool2D[I.next2D];
            I.next2D = (I.next2D + 1) % I.pool2D.Count;
            src.clip = ProcAudio.Get(s);
            src.volume = vol;
            src.pitch = pitch;
            src.Play();
        }

        public static AudioSource At(Sfx s, Vector3 pos, float vol = 1f, float pitch = 1f, float maxDist = 25f)
        {
            if (I == null) return null;
            AudioSource src = null;
            for (int i = 0; i < I.pool3D.Count; i++)
            {
                var c = I.pool3D[(I.next3D + i) % I.pool3D.Count];
                if (!c.isPlaying) { src = c; I.next3D = (I.next3D + i + 1) % I.pool3D.Count; break; }
            }
            if (src == null) { src = I.pool3D[I.next3D]; I.next3D = (I.next3D + 1) % I.pool3D.Count; }
            src.transform.position = pos;
            src.clip = ProcAudio.Get(s);
            src.volume = vol;
            src.pitch = pitch;
            src.maxDistance = maxDist;
            src.Play();
            return src;
        }

        /// <summary>Creates a dedicated looping 3D source (machinery hum, heartbeat etc.).</summary>
        public static AudioSource MakeLoop(Transform parent, Sfx s, float vol, float maxDist, bool play = true)
        {
            var go = new GameObject("Loop_" + s);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = ProcAudio.Get(s);
            src.loop = true;
            src.volume = vol;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 1f;
            src.maxDistance = maxDist;
            src.dopplerLevel = 0;
            if (play) src.Play();
            return src;
        }
    }
}
