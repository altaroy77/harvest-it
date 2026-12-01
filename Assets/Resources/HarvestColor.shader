Shader "Wheat Harvest/Harvest Color"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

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
            };

            Interpolator vert(Vertex v)
            {
                Interpolator o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float gust = sin(world.x * .31 + world.z * .16 - _Time.y * 1.6);
                float sway = gust * .068 + sin(world.z * .73 + _Time.y * 2.2) * .029;
                v.vertex.x += sway * v.uv.x;
                v.vertex.z += sway * v.uv.x * .58;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 normal = UnityObjectToWorldNormal(v.normal);
                float light = .92 + .08 * abs(dot(normal, normalize(float3(-.46, .72, -.52))));
                o.color = fixed4(v.color.rgb * light, 1);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(Interpolator i) : SV_Target
            {
                fixed4 color = i.color;
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
