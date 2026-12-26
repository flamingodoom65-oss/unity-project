Shader "Apartment/LowResolutionDisplay"
{
    Properties { [PerRendererData] _MainTex ("Frame", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            float4 _Look;
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(vertex.xyz);
                o.uv = uv;
                return o;
            }

            float bayer2(float2 p)
            {
                float2 b = fmod(floor(p), 2.0);
                return 2.0*b.x + 3.0*b.y - 4.0*b.x*b.y;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 pixel = floor(i.uv * _MainTex_TexelSize.zw);
                float2 uv = (pixel + .5) * _MainTex_TexelSize.xy;
                float3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    c = LinearToSRGB(c);
                #endif
                float luma = dot(c, float3(.299,.587,.114));
                float3 aged = lerp(c, luma.xxx, .24);
                aged *= lerp(float3(.82,.99,1.04), float3(1.09,1,.83), saturate(luma*1.6));
                c = lerp(c, aged, _Look.z);
                float2 edge = 2*uv-1;
                c *= 1 - _Look.y * smoothstep(.16,1.85,dot(edge,edge));
                float threshold = (4*bayer2(pixel)+bayer2(pixel*.5)+.5)/16;
                c = floor(saturate(c)*31 + lerp(.5,threshold,_Look.x))/31;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    c = SRGBToLinear(c);
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
