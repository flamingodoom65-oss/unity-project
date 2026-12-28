Shader "Apartment/Tenement"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float4 _HallRetro;
            float _Night;
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 pos : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 paint : COLOR;
            };
            Varyings vert(float3 p : POSITION, float3 n : NORMAL, half4 paint : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.pos);
                o.normal = TransformObjectToWorldNormal(n);
                o.paint = paint;
                float2 grid = max(_HallRetro.xy*.5,1.0);
                if(o.positionCS.w>.01 && paint.a<.5/255.)
                    o.positionCS.xy=lerp(o.positionCS.xy,round(o.positionCS.xy/o.positionCS.w*grid)/grid*o.positionCS.w,_HallRetro.z*.48);
                return o;
            }
            float noise(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 p=i.pos;
                float3 n=abs(i.normal);
                float2 uv=n.y>.7 ? p.xz : float2(n.x>.7 ? p.z : p.x,p.y);
                float2 px=floor(uv*40);
                float finish=round(i.paint.a*255);
                float3 tint=i.paint.rgb;
                float grain=noise(px);
                float shade=.86+.19*grain+.08*noise(floor(uv*3.5));
                if(finish==2) {
                    float2 f=frac(px/40);
                    shade*=min(f.x,f.y)<.024 ? .42 : (.79+.22*noise(floor(px/40)));
                }
                if(finish==3) shade*=.81+.22*noise(floor(px*float2(.7,.12)));
                // Periodic pools below the ceiling tubes. Cooler at the stairwell.
                float h=frac((p.y+.02)/5.2)*5.2;
                float dz=frac((p.z+11.5)/9)*9-4.5;
                float dx=p.x<9.5 ? p.x-6 : p.x-13.6;
                float pool=1/(1+.065*(dx*dx+dz*dz));
                float3 light=lerp(float3(.55,.59,.65),float3(1.11,1.01,.85),pool);
                if(p.z>23.9) light=float3(.71,.81,.89);
                if(p.y>5 && p.x>9.45) light=lerp(light,float3(1.25,.84,.62),_Night);
                shade*=.85+.14*i.normal.y+.07*i.normal.z;
                shade*=.79+.21*saturate(h*2.7+abs(i.normal.y));
                float3 c=finish==1 ? tint : tint*light*shade;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=SRGBToLinear(saturate(c));
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
