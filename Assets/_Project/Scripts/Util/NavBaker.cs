using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ZombieEscape
{
    /// <summary>
    /// Bakes the zombie NavMesh at runtime from the static geometry the level builder registers.
    /// Doors and the secret shelf are NOT registered; they carve the mesh with NavMeshObstacles instead,
    /// so zombies can only path through them while they are open.
    /// </summary>
    public static class NavBaker
    {
        public static readonly List<NavMeshBuildSource> Sources = new List<NavMeshBuildSource>();
        static NavMeshDataInstance instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Sources.Clear(); instance = default; }

        public static void Clear()
        {
            Sources.Clear();
            if (instance.valid) instance.Remove();
            instance = default;
        }

        public static void AddBox(Transform t, Vector3 size)
        {
            Sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = size,
                transform = Matrix4x4.TRS(t.position, t.rotation, Vector3.one),
                area = 0
            });
        }

        public static void AddBox(Vector3 center, Quaternion rot, Vector3 size)
        {
            Sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = size,
                transform = Matrix4x4.TRS(center, rot, Vector3.one),
                area = 0
            });
        }

        public static bool Bake(Bounds bounds)
        {
            var s = NavMesh.GetSettingsByID(0);
            s.agentRadius = 0.3f;
            s.agentHeight = 1.8f;
            s.agentClimb = 0.35f;
            s.agentSlope = 42f;
            s.overrideVoxelSize = true;
            s.voxelSize = 0.08f;
            var data = NavMeshBuilder.BuildNavMeshData(s, Sources, bounds, Vector3.zero, Quaternion.identity);
            if (data == null) { Debug.LogError("[ZombieEscape] NavMesh bake failed"); return false; }
            if (instance.valid) instance.Remove();
            instance = NavMesh.AddNavMeshData(data);
            return instance.valid;
        }
    }
}
