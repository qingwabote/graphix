using Unity.Entities;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unity.Rendering
{
#if !UNITY_DISABLE_MANAGED_COMPONENTS
    class LightCompanionBaker : Baker<Light>
    {
        public override void Bake(Light authoring)
        {
            // Setting companions to Dynamic
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponentObject(entity, authoring);

#if UNITY_EDITOR
            // Explicitly store the LightBakingOutput using a component, so we can restore it
            // at runtime.
            var bakingOutput = authoring.bakingOutput;
            AddComponent(entity, new LightBakingOutputData {Value = bakingOutput});
#endif // UNITY_EDITOR
        }
    }

    class UniversalAdditionalLightDataCompanionBaker : Baker<UniversalAdditionalLightData>
    {
        public override void Bake(UniversalAdditionalLightData authoring)
        {
            var light = GetComponent<Light>();

            // A disabled light component won't be added to the companion GameObject,
            // other components that require the light component should not be added either.
            if (light.enabled)
            {
                // Setting companions to Dynamic
                var entity = GetEntity(TransformUsageFlags.Dynamic);
#if UNITY_EDITOR
                var isBaking = light.lightmapBakeType == LightmapBakeType.Baked;
                if (!isBaking)
                    AddComponentObject(entity, authoring);
#else
            AddComponentObject(entity, authoring);
#endif // UNITY_EDITOR
            }
        }
    }
#endif // !UNITY_DISABLE_MANAGED_COMPONENTS
}
