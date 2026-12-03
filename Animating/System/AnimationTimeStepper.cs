using Unity.Burst;
using Unity.Entities;

namespace Graphix
{
    [RequireMatchingQueriesForUpdate]
    public partial struct AnimationTimeStepper : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            foreach (var (animation, bingings) in SystemAPI.Query<RefRW<AnimationState>, DynamicBuffer<ClipBinging>>())
            {
                ref var clip = ref bingings.ElementAt(animation.ValueRO.Index);

                animation.ValueRW.Time = (animation.ValueRO.Time + SystemAPI.Time.DeltaTime) % clip.Duration;
            }
        }
    }
}