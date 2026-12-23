using UnityEngine;

public sealed class WorldVisualAssets : ScriptableObject
{
    public Mesh cube;
    public Mesh sphere;
    public Mesh cylinder;
    public Mesh capsule;
    public Material material;

    public Mesh GetMesh(PrimitiveType primitive)
    {
        switch(primitive)
        {
            case PrimitiveType.Cube: return cube;
            case PrimitiveType.Sphere: return sphere;
            case PrimitiveType.Cylinder: return cylinder;
            case PrimitiveType.Capsule: return capsule;
            default: return cube;
        }
    }
}
