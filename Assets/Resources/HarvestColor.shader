Shader "Wheat Harvest/Harvest Color"
{
    Properties
    {
        _Foliage ("Foliage", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "FarmDaylight.cginc"
            #include "FarmTerrainDetail.cginc"

            float _Foliage;

            struct Vertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Interpolator
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                UNITY_FOG_COORDS(0)
                float3 world : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            Interpolator vert(Vertex v)
            {
                Interpolator o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float gust = sin(o.world.x * .31 + o.world.z * .16 - _Time.y * 1.6);
                float sway = gust * .068 + sin(o.world.z * .73 + _Time.y * 2.2) * .029;
                v.vertex.x += sway * v.uv.x;
                v.vertex.z += sway * v.uv.x * .58;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 normal = UnityObjectToWorldNormal(v.normal);
                float light = lerp(.88 + .12 * abs(dot(normal,_FarmSunDirection)),1,_Foliage);
                o.color = fixed4(v.color.rgb * light, 1);
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(Interpolator i) : SV_Target
            {
                fixed4 color = i.color;
                if (_Foliage > .5)
                {
                    float2 leaves = i.world.xz + i.world.y * float2(.53,-.37);
                    float groups = TerrainNoise(leaves*3.1);
                    float flecks = TerrainNoise(leaves*12.7 + 4.1);
                    half variation = .81 + .15*groups + .24*flecks;
                    half shadow = SHADOW_ATTENUATION(i);
                    color.rgb *= variation * lerp(half3(.72,.79,.80),1,shadow);
                }
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
