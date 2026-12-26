Shader "Apartment/Faceted Props"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Cull("Cull", Float) = 2
        _Cutoff("Cutoff", Float) = .5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(room_point_repeat_sampler);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
            CBUFFER_END
            float4 _HallRetro;
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 uvWeight : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fog : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };
            Varyings vert(float3 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                float4 p = TransformWorldToHClip(o.positionWS);
                float2 grid = max(_HallRetro.xy * .5, 1.0);
                if (p.w > .01)
                {
                    float2 snapped = round(p.xy / p.w * grid) / grid * p.w;
                    p.xy = lerp(p.xy, snapped, _HallRetro.z);
                }
                o.uv = TRANSFORM_TEX(uv, _BaseMap);
                float weight = max(p.w, .01);
                o.uvWeight = float3(o.uv * weight, weight);
                o.positionCS = p;
                o.fog = ComputeFogFactor(p.z);
                return o;
            }
            half3 diffuseLight(Light lamp, half3 normal)
            {
                return lamp.color * lamp.distanceAttenuation * lamp.shadowAttenuation
                    * saturate(dot(normal, lamp.direction));
            }
            half4 frag(Varyings i) : SV_Target
            {
                // Long walls can span the camera plane. Limit drift in screen pixels
                // so lettering and small details stay anchored as the camera turns.
                float2 affine = i.uvWeight.xy / max(i.uvWeight.z, .001);
                float2 limit = min(2.0 * fwidth(i.uv), .012);
                float2 uv = i.uv + clamp(affine - i.uv, -limit, limit) * _HallRetro.w;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, room_point_repeat_sampler, uv).rgb * _BaseColor.rgb;
                half3 n = normalize(i.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 illumination = SampleSH(n) + diffuseLight(sun,n);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                        illumination += diffuseLight(lamp, n);
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(albedo * illumination, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
