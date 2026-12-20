using UnityEngine;

// Both builds resolve immutable meshes, materials and textures by the same index.
// Only runtime-created geometry/materials need to cross the connection.
public sealed class NorthPoleNetworkAssets : ScriptableObject
{
    public string fingerprint;
    public Object[] assets = new Object[0];
}
