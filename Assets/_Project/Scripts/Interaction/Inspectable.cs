using System;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>Flavour object: shows a short message when examined. Messages can depend on the wave stage.</summary>
    public class Inspectable : MonoBehaviour, IInteractable
    {
        public string Noun = "it";
        public string Verb = "examine";
        public string[] Messages;
        public Func<string> Dynamic;   // optional: overrides Messages
        public Sfx? Sound;
        int idx;

        public string Prompt => Verb + " " + Noun;
        public bool CanInteract => true;

        public void Interact(PlayerInteractor who)
        {
            string msg = Dynamic != null ? Dynamic() : (Messages != null && Messages.Length > 0 ? Messages[Mathf.Min(idx++, Messages.Length - 1)] : null);
            if (Sound.HasValue) AudioManager.At(Sound.Value, transform.position, 0.7f);
            if (!string.IsNullOrEmpty(msg)) UIManager.I?.Toast(msg, 4.5f);
        }

        public static Inspectable Attach(GameObject go, string noun, params string[] messages)
        {
            var i = go.AddComponent<Inspectable>();
            i.Noun = noun;
            i.Messages = messages;
            return i;
        }
    }
}
