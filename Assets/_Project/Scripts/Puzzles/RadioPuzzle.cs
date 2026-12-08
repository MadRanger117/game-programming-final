using System.Collections;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// The bunker radio. Static on most of the band; three "stations": 91.3 (the café's music, warped),
    /// 99.1 (voices played backwards) and 104.7 (someone talking to you). The frequency is split across
    /// three clues: the station card in the café clock ("10_._"), the bookstore's radio listing ("__4._")
    /// and a scrawl in the bunker ("___.7"). Landing on 104.7 plays the message and releases the
    /// power-panel lockout. E tunes up, right mouse tunes down; hold to sweep.
    /// </summary>
    public class RadioTuner : MonoBehaviour, IAdjustable
    {
        public const int Min = 880, Max = 1080, Target = 1047;
        public int Freq = 962;                 // tenths of MHz
        public Renderer Display;
        public Transform Needle;               // slides along the dial window
        public float NeedleX0 = -0.13f, NeedleX1 = 0.13f;
        public Transform Knob;
        public bool Tuned { get; private set; }

        AudioSource staticSrc, musicSrc, reverseSrc, voiceSrc;
        float settle;
        bool playing;

        public string Prompt => Tuned ? null : $"tune the radio  ({Freq / 10}.{Freq % 10} MHz)   <size=20>hold E / right click to sweep</size>";
        public bool CanInteract => !Tuned && !playing;
        public bool Repeat => true;

        void Start()
        {
            staticSrc = AudioManager.MakeLoop(transform, Sfx.RadioStatic, 0.35f, 10f);
            musicSrc = AudioManager.MakeLoop(transform, Sfx.MusicCalm, 0f, 10f);
            musicSrc.pitch = 0.78f;
            reverseSrc = AudioManager.MakeLoop(transform, Sfx.ReverseVoices, 0f, 10f);
            voiceSrc = AudioManager.MakeLoop(transform, Sfx.RadioVoice, 0f, 12f, false);
            voiceSrc.loop = false;
            Apply();
        }

        public void Interact(PlayerInteractor who) => Adjust(1);

        public void Adjust(int dir)
        {
            if (Tuned || playing) return;
            Freq = Mathf.Clamp(Freq + dir, Min, Max);
            settle = 0;
            if (Knob != null) Knob.localRotation *= Quaternion.Euler(0, 0, -dir * 9f);
            if (Freq % 5 == 0) AudioManager.At(Sfx.UiClick, transform.position, 0.25f, 0.7f, 6f);
            Apply();
        }

        static float Near(int f, int station) => Mathf.Clamp01(1f - Mathf.Abs(f - station) / 4f);

        void Apply()
        {
            if (Display != null)
            {
                string txt = (Freq / 10).ToString().PadLeft(3, ' ') + "." + (Freq % 10);
                var tex = Tex.SevenSeg(txt, new Color(1f, 0.62f, 0.2f), new Color(0.05f, 0.025f, 0.01f), 32, 56);
                Display.material.SetTexture("_BaseMap", tex);
                Display.material.SetTexture("_EmissionMap", tex);
            }
            if (Needle != null)
            {
                var p = Needle.localPosition;
                p.x = Mathf.Lerp(NeedleX0, NeedleX1, (Freq - Min) / (float)(Max - Min));
                Needle.localPosition = p;
            }
        }

        void Update()
        {
            if (staticSrc == null) return;
            float music = Near(Freq, 913), rev = Near(Freq, 991), voice = Near(Freq, Target);
            float signal = Mathf.Max(music, Mathf.Max(rev, voice));
            if (!Tuned)
            {
                staticSrc.volume = Mathf.Lerp(staticSrc.volume, 0.35f * (1f - signal * 0.8f), Time.deltaTime * 10f);
                musicSrc.volume = Mathf.Lerp(musicSrc.volume, 0.45f * music, Time.deltaTime * 10f);
                reverseSrc.volume = Mathf.Lerp(reverseSrc.volume, 0.55f * rev, Time.deltaTime * 10f);
                // a faint carrier hum near the target so a careful sweep can find it
                if (Freq == Target && !playing)
                {
                    settle += Time.deltaTime;
                    if (settle > 0.6f) StartCoroutine(Transmission());
                }
            }
        }

        IEnumerator Transmission()
        {
            playing = true;
            musicSrc.volume = 0; reverseSrc.volume = 0;
            staticSrc.volume = 0.08f;
            AudioManager.At(Sfx.Static, transform.position, 0.6f);
            yield return new WaitForSeconds(0.8f);
            voiceSrc.volume = 0.9f;
            voiceSrc.Play();
            var ui = UIManager.I;
            string[] lines =
            {
                "...can you hear me?",
                "You've been here longer than you think.",
                "You put your keys down. You ordered. You sat where you always sit.",
                "You remember the rest. Don't you?",
                "You need to wake up.",
            };
            float[] waits = { 2.2f, 2.8f, 3.6f, 2.6f, 2.8f };
            for (int i = 0; i < lines.Length; i++)
            {
                ui?.Subtitle("Radio", lines[i], waits[i] + 0.3f);
                yield return new WaitForSeconds(waits[i]);
            }
            AudioManager.At(Sfx.Static, transform.position, 0.7f, 0.8f);
            staticSrc.volume = 0.05f;
            Tuned = true;
            playing = false;
            Progression.Set(Flag.RadioTuned);
            yield return new WaitForSeconds(0.8f);
            AudioManager.At(Sfx.Unlatch, new Vector3(LevelLayout.BunkerX1 - 0.2f, -2.6f, 40f), 0.9f, 0.8f, 30f);
            UIManager.I?.Toast("Across the bunker, something heavy unlatches. The power panel's lockout light goes dark.", 5f);
        }
    }
}
