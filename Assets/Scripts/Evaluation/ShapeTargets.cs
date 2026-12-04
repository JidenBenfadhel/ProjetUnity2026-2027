using UnityEngine;

// Formes attendues par les recettes, décrites par des fonctions mathématiques (formes implicites).
// Chaque forme répond à une seule question : "ce point (dans le repère du gâteau) est-il dans la forme ?"
// Ajouter une forme = ajouter une classe, sans toucher à l'algorithme de comparaison.
public interface IShapeTarget
{
    bool Contains(Vector3 localPoint);
}

public static class ShapeTargets
{
    // Fabrique : forme attendue pour une recette, construite sur le pavé de départ
    public static IShapeTarget Create(CakeRecipeSO.CakeShape shape, Bounds box)
    {
        switch (shape)
        {
            case CakeRecipeSO.CakeShape.CylindreCreux: return new HollowCylinderTarget(box);
            case CakeRecipeSO.CakeShape.Vague: return new SlopeTarget(box);
            case CakeRecipeSO.CakeShape.BaseBasse: return new LowCylinderTarget(box);
            default: return new CylinderTarget(box);
        }
    }

    // ---- Formes ----

    // Gâteau rond
    private class CylinderTarget : IShapeTarget
    {
        protected readonly Bounds box;
        protected readonly float radius;

        public CylinderTarget(Bounds box)
        {
            this.box = box;
            radius = CakeShapeSettings.RoundRadiusRatio * Mathf.Min(box.size.x, box.size.z);
        }

        protected float DistanceToAxis(Vector3 p)
        {
            Vector2 d = new Vector2(p.x - box.center.x, p.z - box.center.z);
            return d.magnitude;
        }

        public virtual bool Contains(Vector3 p)
        {
            return box.Contains(p) && DistanceToAxis(p) <= radius;
        }
    }

    // Rond avec un creux au centre (Cratère)
    private class HollowCylinderTarget : CylinderTarget
    {
        private readonly float innerRadius;

        public HollowCylinderTarget(Bounds box) : base(box)
        {
            innerRadius = CakeShapeSettings.HollowRadiusRatio * Mathf.Min(box.size.x, box.size.z);
        }

        public override bool Contains(Vector3 p)
        {
            return base.Contains(p) && DistanceToAxis(p) >= innerRadius;
        }
    }

    // Rond et bas (Tartelette)
    private class LowCylinderTarget : CylinderTarget
    {
        private readonly float maxHeight;

        public LowCylinderTarget(Bounds box) : base(box)
        {
            maxHeight = box.min.y + box.size.y * CakeShapeSettings.FlattenHeightRatio;
        }

        public override bool Contains(Vector3 p)
        {
            return base.Contains(p) && p.y <= maxHeight;
        }
    }

    // Dessus en pente / colline (Jardin)
    private class SlopeTarget : IShapeTarget
    {
        private readonly Bounds box;
        private readonly Vector3 planePoint;
        private readonly Vector3 planeNormal;

        public SlopeTarget(Bounds box)
        {
            this.box = box;
            planePoint = new Vector3(box.center.x, box.min.y + box.size.y * CakeShapeSettings.SlopeHeightRatio, box.center.z);
            planeNormal = CakeShapeSettings.SlopeNormal;
        }

        public bool Contains(Vector3 p)
        {
            return box.Contains(p) && Vector3.Dot(p - planePoint, planeNormal) <= 0f;
        }
    }
}
