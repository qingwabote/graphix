using Bag;
using Bastard;
using Unity.Collections;
using Unity.Entities;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;

namespace Graphix
{
    [WorldSystemFilter(WorldSystemFilterFlags.Default | WorldSystemFilterFlags.Editor)]
    [UpdateInGroup(typeof(BatchGroup))]
    [CreateAfter(typeof(EntitiesGraphicsSystem))]
    [RequireMatchingQueriesForUpdate]
    public partial struct BatchSystem : ISystem
    {
        private static readonly Profile.Handle s_Profile = Profile.DefineEntry("Batcher");

        // escape from managed EntitiesGraphicsSystem
        private BatchQueue m_Queue;

        public void OnCreate(ref SystemState state)
        {
            m_Queue = state.World.GetExistingSystemManaged<EntitiesGraphicsSystem>().Queue;
        }

        // [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            using (s_Profile.Auto())
            {
                var MaterialMeshInfo = SystemAPI.GetComponentTypeHandle<MaterialMeshInfo>(true);
                var MaterialMeshInfoBuffered = SystemAPI.GetBufferTypeHandle<MaterialMeshInfoBuffered>(true);
                var LocalToWorld = SystemAPI.GetComponentTypeHandle<LocalToWorld>(true);
                var RenderFilterSettings = SystemAPI.GetComponentTypeHandle<RenderFilterSettings>(true);

                state.EntityManager.CompleteDependencyBeforeRO<LocalToWorld>();

                // make MaterialMeshInfo writable for WriteGroup
                foreach (var chunk in SystemAPI.QueryBuilder().WithAllRW<MaterialMeshInfo>().WithOptions(EntityQueryOptions.FilterWriteGroup).Build().ToArchetypeChunkArray(Allocator.Temp))
                {
                    using var batcher = m_Queue.Auto(in chunk);

                    var mms = chunk.GetNativeArray(ref MaterialMeshInfo);
                    var localToWorlds = chunk.GetNativeArray(ref LocalToWorld);
                    var masks = chunk.GetNativeArray(ref RenderFilterSettings);
                    for (int entity = 0; entity < chunk.Count; entity++)
                    {
                        batcher.Add(new Instance
                        {
                            objectToWorld = localToWorlds[entity].Value,
                            renderingLayerMask = masks.Length > 0 ? masks[entity].RenderingLayerMask : RenderingLayerMask.defaultRenderingLayerMask
                        }, mms[entity].Material, mms[entity].Mesh, entity);
                    }
                }

                // make MaterialMeshInfoBuffered writable for WriteGroup
                foreach (var chunk in SystemAPI.QueryBuilder().WithAllRW<MaterialMeshInfoBuffered>().WithOptions(EntityQueryOptions.FilterWriteGroup).Build().ToArchetypeChunkArray(Allocator.Temp))
                {
                    using var batcher = m_Queue.Auto(in chunk);

                    var materialMeshAccessor = chunk.GetBufferAccessor(ref MaterialMeshInfoBuffered);
                    var localToWorlds = chunk.GetNativeArray(ref LocalToWorld);
                    var masks = chunk.Has(ref RenderFilterSettings) ? chunk.GetNativeArray(ref RenderFilterSettings) : default;

                    for (int entity = 0; entity < chunk.Count; entity++)
                    {
                        var mmb = materialMeshAccessor[entity];
                        var instance = new Instance
                        {
                            objectToWorld = localToWorlds[entity].Value,
                            renderingLayerMask = masks.Length > 0 ? masks[entity].RenderingLayerMask : RenderingLayerMask.defaultRenderingLayerMask
                        };
                        for (int element = 0; element < mmb.Length; element++)
                        {
                            batcher.Add(instance, mmb[element].Material, mmb[element].Mesh, entity, element);
                        }
                    }
                }
            }
        }

    }
}
