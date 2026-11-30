using Unity.Entities;

namespace Graphix
{
    public struct RenderFilterSettings : IComponentData
    {
        public uint RenderingLayerMask;
    }
}
