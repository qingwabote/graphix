using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using Unity.Rendering;
using UnityEngine;
using Bag;

namespace Graphix
{
    [WorldSystemFilter(WorldSystemFilterFlags.Default | WorldSystemFilterFlags.Editor)]
    [UpdateInGroup(typeof(BatchGroup))]
    [CreateAfter(typeof(EntitiesGraphicsSystem))]
    [RequireMatchingQueriesForUpdate]
    public partial struct SkinnedBatchSystem : ISystem
    {
        private static readonly int s_JOINTS = Shader.PropertyToID("_JointMap");

        // escape from managed EntitiesGraphicsSystem
        private BatchQueue m_Queue;

        public void OnCreate(ref SystemState state)
        {
            m_Queue = state.World.GetExistingSystemManaged<EntitiesGraphicsSystem>().Queue;
        }

        public void OnUpdate(ref SystemState state)
        {
            var MaterialMeshInfoBuffered = SystemAPI.GetBufferTypeHandle<MaterialMeshInfoBuffered>(true);
            var SkinInfo = SystemAPI.GetComponentTypeHandle<SkinInfo>(true);
            var LocalToWorld = SystemAPI.GetComponentTypeHandle<LocalToWorld>(true);
            var RenderFilterSettings = SystemAPI.GetComponentTypeHandle<RenderFilterSettings>(true);

            state.EntityManager.CompleteDependencyBeforeRO<LocalToWorld>();

            foreach (var chunk in SystemAPI.QueryBuilder().WithAll<MaterialMeshInfoBuffered, SkinInfo>().Build().ToArchetypeChunkArray(Allocator.Temp))
            {
                using var batcher = m_Queue.Auto(in chunk);

                var materialMeshAccessor = chunk.GetBufferAccessor(ref MaterialMeshInfoBuffered);

                var skinInfos = chunk.GetNativeArray(ref SkinInfo);
                var localToWorlds = chunk.GetNativeArray(ref LocalToWorld);
                var masks = chunk.GetNativeArray(ref RenderFilterSettings);
                for (int entity = 0; entity < chunk.Count; entity++)
                {
                    var mmb = materialMeshAccessor[entity];
                    var skin = skinInfos[entity];
                    var jointMetaHash = skin.JointMeta.GetDataHash();
                    var instance = new Instance
                    {
                        objectToWorld = localToWorlds[entity].Value,
                        renderingLayerMask = masks.Length > 0 ? masks[entity].RenderingLayerMask : RenderingLayerMask.defaultRenderingLayerMask
                    };
                    for (int i = 0; i < mmb.Length; i++)
                    {
                        var length = m_Queue.Length;
                        ref var batch = ref batcher.Add(instance, mmb[i].Material, mmb[i].Mesh, entity, i, (int)jointMetaHash);
                        if (m_Queue.Length != length)
                        {
                            var store = PoseCache.Get(skin.JointMeta).GetStore(skin.Baking);
                            store.Update();
                            batch.PropertyTextureBind(s_JOINTS, store.Texture);
                        }
                    }
                }
            }
        }
    }
}
