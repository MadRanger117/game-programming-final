using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// A placeholder humanoid assembled from primitives, with procedural animation (idle breathing, walk
    /// cycle, zombie shamble, attack swipe, stagger, head look). Replace with a rigged model + Animator later;
    /// the AI scripts only talk to the public pose fields below.
    /// </summary>
    public class HumanoidRig : MonoBehaviour
    {
        public struct Look
        {
            public Color Skin, Shirt, Pants, Hair, Shoes;
            public bool Apron;
            public Color ApronColor;
            public bool LongHair;
            public float Height; // scale multiplier
        }

        public Transform Hips, Spine, Neck, Head, LShoulder, RShoulder, LElbow, RElbow, LHip, RHip, LKnee, RKnee;
        public List<Renderer> SkinRenderers = new List<Renderer>();
        public List<Renderer> ClothRenderers = new List<Renderer>();
        public Renderer[] Eyes;

        // ---- pose inputs (set by AI each frame)
        public float MoveSpeed;          // m/s
        public float ZombieBlend;        // 0 = human posture, 1 = zombie posture
        public float AttackT;            // 0..1 swipe progress
        public float Stagger;            // 0..1
        public float HeadYaw, HeadPitch, HeadRoll; // degrees
        public float Twitch;             // 0..1 random jerks
        public bool Talking;

        float phase, breathe, twitchTimer;
        Vector3 twitchOffset, hipsBase;
        float sh = 1f;

        public static HumanoidRig Build(Transform parent, Look look)
        {
            var root = new GameObject("Rig").transform;
            root.SetParent(parent, false);
            var rig = root.gameObject.AddComponent<HumanoidRig>();
            rig.sh = look.Height <= 0 ? 1f : look.Height;
            root.localScale = Vector3.one * rig.sh;

            var skin = Mats.Lit(look.Skin, 0.35f);
            var shirt = Mats.Lit(look.Shirt, 0.15f);
            var pants = Mats.Lit(look.Pants, 0.15f);
            var hair = Mats.Lit(look.Hair, 0.3f);
            var shoes = Mats.Lit(look.Shoes, 0.4f);
            var eyeM = Mats.Emissive(new Color(0.05f, 0.05f, 0.05f), Color.black);

            GameObject P(PrimitiveType t, Transform p, string n, Vector3 pos, Vector3 s, Material m, List<Renderer> list = null)
            {
                var g = B.Prim(t, p, n, pos, s, m);
                list?.Add(g.GetComponent<Renderer>());
                return g;
            }

            Transform J(string n, Transform p, Vector3 pos)
            {
                var j = new GameObject(n).transform;
                j.SetParent(p, false);
                j.localPosition = pos;
                return j;
            }

            rig.Hips = J("Hips", root, new Vector3(0, 0.95f, 0));
            rig.hipsBase = rig.Hips.localPosition;
            P(PrimitiveType.Cube, rig.Hips, "Pelvis", new Vector3(0, -0.02f, 0), new Vector3(0.34f, 0.16f, 0.2f), pants, rig.ClothRenderers);

            // legs
            rig.LHip = J("LHip", rig.Hips, new Vector3(-0.1f, -0.06f, 0));
            rig.RHip = J("RHip", rig.Hips, new Vector3(0.1f, -0.06f, 0));
            foreach (var hip in new[] { rig.LHip, rig.RHip })
            {
                P(PrimitiveType.Capsule, hip, "Thigh", new Vector3(0, -0.22f, 0), new Vector3(0.14f, 0.24f, 0.14f), pants, rig.ClothRenderers);
                var knee = J("Knee", hip, new Vector3(0, -0.44f, 0));
                P(PrimitiveType.Capsule, knee, "Shin", new Vector3(0, -0.21f, 0), new Vector3(0.12f, 0.23f, 0.12f), pants, rig.ClothRenderers);
                P(PrimitiveType.Cube, knee, "Foot", new Vector3(0, -0.43f, 0.05f), new Vector3(0.1f, 0.07f, 0.24f), shoes);
                if (hip == rig.LHip) rig.LKnee = knee; else rig.RKnee = knee;
            }

            // torso
            rig.Spine = J("Spine", rig.Hips, new Vector3(0, 0.06f, 0));
            P(PrimitiveType.Capsule, rig.Spine, "Torso", new Vector3(0, 0.25f, 0), new Vector3(0.36f, 0.27f, 0.22f), shirt, rig.ClothRenderers);
            P(PrimitiveType.Cube, rig.Spine, "Chest", new Vector3(0, 0.32f, 0), new Vector3(0.38f, 0.26f, 0.21f), shirt, rig.ClothRenderers);
            if (look.Apron)
            {
                var apron = Mats.Lit(look.ApronColor, 0.1f);
                P(PrimitiveType.Cube, rig.Spine, "Apron", new Vector3(0, 0.02f, 0.115f), new Vector3(0.34f, 0.55f, 0.02f), apron, rig.ClothRenderers);
            }

            // neck + head
            rig.Neck = J("Neck", rig.Spine, new Vector3(0, 0.5f, 0));
            P(PrimitiveType.Cylinder, rig.Neck, "NeckMesh", new Vector3(0, 0.03f, 0), new Vector3(0.09f, 0.05f, 0.09f), skin, rig.SkinRenderers);
            rig.Head = J("Head", rig.Neck, new Vector3(0, 0.08f, 0));
            P(PrimitiveType.Sphere, rig.Head, "Skull", new Vector3(0, 0.1f, 0), new Vector3(0.2f, 0.24f, 0.22f), skin, rig.SkinRenderers);
            P(PrimitiveType.Sphere, rig.Head, "Hair", new Vector3(0, 0.15f, -0.02f), new Vector3(0.215f, 0.2f, 0.225f), hair);
            if (look.LongHair) P(PrimitiveType.Cube, rig.Head, "HairBack", new Vector3(0, 0.02f, -0.08f), new Vector3(0.2f, 0.26f, 0.08f), hair);
            P(PrimitiveType.Cube, rig.Head, "Nose", new Vector3(0, 0.08f, 0.11f), new Vector3(0.03f, 0.05f, 0.03f), skin, rig.SkinRenderers);
            P(PrimitiveType.Cube, rig.Head, "Mouth", new Vector3(0, 0.02f, 0.103f), new Vector3(0.06f, 0.01f, 0.01f), Mats.Lit(new Color(0.3f, 0.12f, 0.12f)));
            var eyeL = P(PrimitiveType.Sphere, rig.Head, "EyeL", new Vector3(-0.045f, 0.12f, 0.098f), Vector3.one * 0.032f, eyeM);
            var eyeR = P(PrimitiveType.Sphere, rig.Head, "EyeR", new Vector3(0.045f, 0.12f, 0.098f), Vector3.one * 0.032f, eyeM);
            var eyeMat = eyeL.GetComponent<Renderer>().material;
            eyeR.GetComponent<Renderer>().sharedMaterial = eyeMat;
            rig.Eyes = new[] { eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>() };

            // arms
            rig.LShoulder = J("LShoulder", rig.Spine, new Vector3(-0.23f, 0.43f, 0));
            rig.RShoulder = J("RShoulder", rig.Spine, new Vector3(0.23f, 0.43f, 0));
            foreach (var shd in new[] { rig.LShoulder, rig.RShoulder })
            {
                P(PrimitiveType.Capsule, shd, "UpperArm", new Vector3(0, -0.15f, 0), new Vector3(0.11f, 0.17f, 0.11f), shirt, rig.ClothRenderers);
                var elbow = J("Elbow", shd, new Vector3(0, -0.3f, 0));
                P(PrimitiveType.Capsule, elbow, "Forearm", new Vector3(0, -0.13f, 0), new Vector3(0.09f, 0.15f, 0.09f), skin, rig.SkinRenderers);
                P(PrimitiveType.Sphere, elbow, "Hand", new Vector3(0, -0.29f, 0), new Vector3(0.08f, 0.1f, 0.06f), skin, rig.SkinRenderers);
                if (shd == rig.LShoulder) rig.LElbow = elbow; else rig.RElbow = elbow;
            }
            rig.phase = Random.value * 10f;
            rig.breathe = Random.value * 10f;
            return rig;
        }

        public void SetSkin(Color c)
        {
            foreach (var r in SkinRenderers) Mats.SetColor(r.material, c);
        }

        public void DarkenClothes(float k)
        {
            foreach (var r in ClothRenderers)
            {
                var m = r.material;
                var col = Mats.GetColor(m);
                Mats.SetColor(m, Color.Lerp(col, new Color(0.18f, 0.16f, 0.14f), k));
            }
        }

        public void SetEyes(Color emission)
        {
            if (Eyes == null || Eyes.Length == 0) return;
            Mats.SetEmission(Eyes[0].sharedMaterial, emission);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float walk = Mathf.Clamp01(MoveSpeed / 1.6f);
            float z = ZombieBlend;
            phase += dt * (MoveSpeed / sh) * (z > 0.5f ? 3.6f : 4.6f);
            breathe += dt * (Talking ? 3.5f : 1.6f);

            // random twitches
            twitchTimer -= dt;
            if (twitchTimer <= 0)
            {
                twitchTimer = Random.Range(0.08f, 0.6f);
                twitchOffset = Random.value < Twitch ? Random.insideUnitSphere * 25f * Twitch : Vector3.zero;
            }

            float s = Mathf.Sin(phase);
            float c = Mathf.Cos(phase);
            float swing = 32f * walk;

            Hips.localPosition = hipsBase + new Vector3(0, -Mathf.Abs(c) * 0.035f * walk - z * 0.04f, 0);
            Hips.localRotation = Quaternion.Euler(0, s * 6f * walk, s * 5f * z * walk);

            LHip.localRotation = Quaternion.Euler(-s * swing, 0, 0);
            RHip.localRotation = Quaternion.Euler(s * swing, 0, 0);
            LKnee.localRotation = Quaternion.Euler(Mathf.Max(0, c) * 45f * walk + z * 10f, 0, 0);
            RKnee.localRotation = Quaternion.Euler(Mathf.Max(0, -c) * 45f * walk + z * 10f, 0, 0);

            float lean = z * 14f + Stagger * -25f + Mathf.Sin(breathe) * 1.2f;
            Spine.localRotation = Quaternion.Euler(lean, 0, z * Mathf.Sin(phase * 0.5f) * 6f) * Quaternion.Euler(twitchOffset * 0.3f);

            // arms: human swing vs zombie reach
            float armSwing = swing * 0.8f * (1f - z);
            float reach = Mathf.Lerp(0f, -82f, z);
            float atk = AttackT > 0 ? Mathf.Sin(AttackT * Mathf.PI) : 0f;
            float attackRaise = -60f * atk;
            float lA = reach + s * armSwing + Mathf.Sin(phase * 0.5f + 1f) * 8f * z + attackRaise;
            float rA = reach - s * armSwing + Mathf.Sin(phase * 0.5f) * 8f * z + attackRaise * 0.8f;
            if (Talking && z < 0.5f) rA += Mathf.Sin(breathe * 1.3f) * 10f - 15f;
            LShoulder.localRotation = Quaternion.Euler(lA, 0, -6f - z * 6f + Stagger * -30f);
            RShoulder.localRotation = Quaternion.Euler(rA, 0, 6f + z * 6f + Stagger * 30f);
            LElbow.localRotation = Quaternion.Euler(-12f - z * 10f - 30f * atk, 0, 0);
            RElbow.localRotation = Quaternion.Euler(-12f - z * 10f - 30f * atk, 0, 0);

            Neck.localRotation = Quaternion.Euler(z * -10f, 0, 0);
            Head.localRotation = Quaternion.Euler(HeadPitch + Stagger * -20f, HeadYaw, HeadRoll + z * 18f) * Quaternion.Euler(twitchOffset);
        }
    }
}
