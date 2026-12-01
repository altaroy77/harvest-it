Shader "Wheat Harvest/Book Surface"
{
    Properties { _Finish ("Paper, cloth, leather or spread", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Ink
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            struct Output
            {
                float4 pos : SV_POSITION;
                float3 fibre : TEXCOORD0;
                float3 normal : TEXCOORD1;
                fixed4 tint : COLOR;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
            };
            float _Finish;

            float Hash(float2 p)
            {
                float3 v = frac(float3(p.xyx) * .1031);
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }

            float PaperNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float value = lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                    lerp(Hash(i + float2(0,1)), Hash(i + float2(1,1)), f.x), f.y);
                return lerp(value, .5, saturate(max(length(ddx(p)), length(ddy(p))) - .35));
            }

            Output Vert(appdata_full v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.fibre = v.vertex.xyz;
                o.tint = v.color;
                o.normal = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 Ink(Output i, float front : VFACE) : SV_Target
            {
                float2 p = i.fibre.xz;
                float clouds = PaperNoise(p * 18 + 1.0);
                float tooth = PaperNoise(p * float2(246,176) + i.fibre.y * 81);
                float tone = .975 + (clouds - .5) * .045 + (tooth - .5) * .067;
                if (_Finish > .5 && _Finish < 1.5)
                {
                    float warp = PaperNoise(p * float2(232,64));
                    float weft = PaperNoise(p * float2(65,226) + 10);
                    tone = .92 + (clouds - .5) * .15 + (warp + weft - 1) * .20;
                }
                if (_Finish > 1.5 && _Finish < 2.5)
                    tone = .96 + (clouds - .5) * .13 + (tooth - .5) * .113;
                if (_Finish > 2.5)
                    tone *= lerp(.79, 1, smoothstep(.010, .077, abs(i.fibre.x)));
                float3 n = normalize(i.normal) * (front < 0 ? -1 : 1);
                float leafLight = lerp(.74, 1, smoothstep(-.35, .85, dot(n, normalize(float3(-.46,.72,-.52)))));
                float shade = lerp(.81, 1, SHADOW_ATTENUATION(i));
                fixed4 result = fixed4(i.tint.rgb * (leafLight * tone * shade), 1);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
