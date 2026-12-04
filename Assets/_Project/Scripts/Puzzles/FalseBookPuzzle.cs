using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace ZombieEscape
{
    /// <summary>A pullable book. The correct one opens the secret shelf; wrong ones give harmless feedback.</summary>
    public class BookInteractable : MonoBehaviour, IInteractable
    {
        public string Title;
        public Symbol Mark;
        public bool IsCorrect;
        public SecretShelf Shelf;
        bool animating;

        public string Prompt => $"pull the book \"{Title}\"";
        public bool CanInteract => !animating && !(IsCorrect && Shelf != null && Shelf.IsOpen);

        public void Interact(PlayerInteractor who)
        {
            if (IsCorrect && Shelf != null)
            {
                if (!Progression.Has(Flag.HallPowerRestored))
                {
                    // the mechanism behind it needs power
                    StartCoroutine(Wiggle());
                    AudioManager.At(Sfx.Unlatch, transform.position, 0.6f, 0.7f);
                    Progression.Set(Flag.ShelfNeedsPower);
                    UIManager.I?.Toast("The book tilts and something behind the shelf goes *clunk* - then nothing. A motor, without power.", 5f);
                    return;
                }
                StartCoroutine(PullCorrect());
            }
            else
            {
                StartCoroutine(Wiggle());
                AudioManager.At(Sfx.BookThud, transform.position, 0.6f);
                AudioManager.Play2D(Sfx.Wrong, 0.35f);
                string mark = Mark != Symbol.None ? $" There's a {Tex.SymbolName(Mark)} on the spine." : "";
                UIManager.I?.Toast($"Just a book: \"{Title}\".{mark} Nothing happens.");
            }
        }

        IEnumerator Wiggle()
        {
            animating = true;
            var basePos = transform.localPosition;
            var baseRot = transform.localRotation;
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                float k = Mathf.Sin(t / 0.5f * Mathf.PI);
                transform.localPosition = basePos + new Vector3(0, 0, -0.06f * k);
                transform.localRotation = baseRot * Quaternion.Euler(-12f * k, 0, 0);
                yield return null;
            }
            transform.localPosition = basePos;
            transform.localRotation = baseRot;
            animating = false;
        }

        IEnumerator PullCorrect()
        {
            animating = true;
            var basePos = transform.localPosition;
            var baseRot = transform.localRotation;
            AudioManager.At(Sfx.Lever, transform.position, 0.8f, 0.8f);
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / 0.6f);
                transform.localRotation = baseRot * Quaternion.Euler(-28f * k, 0, 0);
                transform.localPosition = basePos + new Vector3(0, 0, -0.04f * k);
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            Shelf.Open();
            animating = false;
        }
    }

    /// <summary>The bookshelf that swings away to reveal the stairs down to the bunker.</summary>
    public class SecretShelf : MonoBehaviour
    {
        public Transform Pivot;
        public float OpenAngle = 95f;
        public NavMeshObstacle Obstacle;
        public bool IsOpen { get; private set; }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            var gm = GameManager.I;
            Vector3 mid = Pivot.position + Pivot.rotation * new Vector3(0.7f, 1.2f, -0.2f);
            // 1. the latch lets go, the motor spins up
            AudioManager.At(Sfx.Unlatch, mid, 1f, 0.75f, 25f);
            yield return new WaitForSeconds(0.35f);
            AudioManager.At(Sfx.Hum, mid, 0.5f, 1.6f, 15f);
            // 2. the whole unit pops forward out of the wall a few centimetres
            var basePos = Pivot.localPosition;
            var popped = basePos + Pivot.localRotation * new Vector3(0, 0, -0.12f);
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                Pivot.localPosition = Vector3.Lerp(basePos, popped, Mathf.SmoothStep(0, 1, t / 0.4f));
                yield return null;
            }
            Dust(mid);
            // 3. it swings on its hinge with a heavy grind, easing in and out, the floor shaking
            AudioManager.At(Sfx.ShelfGrind, mid, 1f, 0.9f, 35f);
            AudioManager.At(Sfx.Rumble, mid, 0.7f, 1f, 25f);
            if (gm != null && gm.Player != null) gm.Player.AddShake(0.35f);
            var start = Pivot.localRotation;
            var end = Quaternion.Euler(0, OpenAngle, 0);
            const float dur = 3.0f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float u = t / dur;
                float k = u < 0.5f ? 4f * u * u * u : 1f - Mathf.Pow(-2f * u + 2f, 3f) / 2f; // ease in-out cubic
                Pivot.localRotation = Quaternion.Slerp(start, end, k);
                Pivot.localPosition = Vector3.Lerp(popped, basePos, Mathf.Clamp01(u * 3f)) + Pivot.localRotation * new Vector3(0, 0, -0.12f) * (1f - Mathf.Clamp01(u * 3f));
                if (Random.value < 0.04f && gm != null && gm.Player != null) gm.Player.AddShake(0.12f);
                yield return null;
            }
            Pivot.localRotation = end;
            Pivot.localPosition = basePos;
            // 4. it hits the stop
            AudioManager.At(Sfx.Bang, mid, 0.6f, 0.7f, 25f);
            if (gm != null && gm.Player != null) gm.Player.AddShake(0.25f);
            Progression.Set(Flag.ShelfOpened);
            UIManager.I?.Toast("Cold air rises from the opening. Stairs lead down.");
        }

        static void Dust(Vector3 pos)
        {
            var go = new GameObject("ShelfDust");
            go.transform.position = pos + Vector3.up * 0.6f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1.5f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startColor = new Color(0.6f, 0.56f, 0.5f, 0.25f);
            main.gravityModifier = 0.03f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)40) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1.4f, 2.2f, 0.2f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = DustMat();
            ps.Play();
        }

        static Material dustMat;
        static Material DustMat()
        {
            if (dustMat != null) return dustMat;
            dustMat = Mats.Glass(new Color(0.6f, 0.56f, 0.5f), 0.22f, 0f);
            var t = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 16f;
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d)));
                }
            t.Apply();
            dustMat.SetTexture("_BaseMap", t);
            return dustMat;
        }
    }
}
