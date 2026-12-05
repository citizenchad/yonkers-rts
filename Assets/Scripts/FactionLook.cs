using UnityEngine;

namespace Yonkers
{
    // Small faction-colored marks parented onto a mesh so olive armor, tan kit,
    // and pale lantern aircraft stay readable after the shared shape is drawn.
    public static class FactionLook
    {
        public static void Unit(Transform body, UnitKind kind, int faction)
        {
            if (body == null) return;
            if (kind == UnitKind.Scout) Mark(body, faction, new Vector3(0f, 0.34f, 1.72f), new Vector3(0.08f, 0.08f, 0.08f));
            else if (kind == UnitKind.Gunship) Mark(body, faction, new Vector3(0f, 0.5f, 1.62f), new Vector3(0.12f, 0.08f, 0.1f));
            else if (kind == UnitKind.Bomber) Mark(body, faction, new Vector3(0f, 0.44f, 1.55f), new Vector3(0.1f, 0.08f, 0.1f));
            else if (kind == UnitKind.Fighter) Mark(body, faction, new Vector3(0f, 0.5f, 0.15f), new Vector3(0.42f, 0.04f, 0.08f));
            else if (kind == UnitKind.Tank) Mark(body, faction, new Vector3(0f, 0.9f, -0.12f), new Vector3(0.74f, 0.06f, 0.22f));
            else if (kind == UnitKind.Artillery) Mark(body, faction, new Vector3(0f, 0.62f, 0.16f), new Vector3(0.48f, 0.08f, 0.05f));
            else if (kind == UnitKind.Mortar) Mark(body, faction, new Vector3(0f, 0.58f, -0.24f), new Vector3(0.28f, 0.08f, 0.04f));
            else if (kind == UnitKind.Engineer) Mark(body, faction, new Vector3(0f, 1.02f, 0.1f), new Vector3(0.14f, 0.05f, 0.04f));
            else if (kind == UnitKind.Rifle && FactionCatalog.Role(faction) == FactionRole.Ground)
                Mark(body, faction, new Vector3(0.24f, 1.12f, 0.06f), new Vector3(0.1f, 0.06f, 0.12f));
            else if (kind == UnitKind.Rifle)
                Mark(body, faction, new Vector3(0f, 1.05f, 0.1f), new Vector3(0.14f, 0.05f, 0.04f));
        }

        public static void Wall(Transform visual, int faction)
        {
            if (visual == null) return;
            FactionRole role = FactionCatalog.Role(faction);
            if (role == FactionRole.Air) Mark(visual, faction, new Vector3(0.4f, 0.94f, 0f), new Vector3(0.12f, 0.1f, 0.12f));
            else if (role == FactionRole.Balanced) Mark(visual, faction, new Vector3(0f, 0.64f, 0.3f), new Vector3(0.86f, 0.05f, 0.05f));
            else Mark(visual, faction, new Vector3(0f, 1.1f, 0.02f), new Vector3(0.92f, 0.05f, 0.18f));
        }

        public static void Turret(Transform visual, int faction)
        {
            if (visual == null) return;
            FactionRole role = FactionCatalog.Role(faction);
            if (role == FactionRole.Air) Mark(visual, faction, new Vector3(0f, 1.34f, 0f), new Vector3(0.18f, 0.05f, 0.18f));
            else if (role == FactionRole.Balanced) Mark(visual, faction, new Vector3(0f, 0.8f, -0.05f), new Vector3(0.22f, 0.05f, 0.16f));
            else Mark(visual, faction, new Vector3(0f, 0.8f, -0.28f), new Vector3(0.2f, 0.06f, 0.1f));
        }

        public static void Building(Transform visual, int faction, bool plant, bool airport)
        {
            if (visual == null) return;
            if (airport) Mark(visual, faction, new Vector3(-0.7f, 1.74f, -0.45f), new Vector3(0.2f, 0.12f, 0.2f));
            else if (plant) Mark(visual, faction, new Vector3(0.55f, 1.72f, -0.3f), new Vector3(0.28f, 0.07f, 0.28f));
            else Mark(visual, faction, new Vector3(0.62f, 1.62f, -0.28f), new Vector3(0.2f, 0.05f, 0.05f));
        }

        static void Mark(Transform host, int faction, Vector3 pos, Vector3 scale)
        {
            var mark = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.AccentMat(faction), host, pos, 1f);
            mark.transform.localScale = scale;
        }
    }
}
