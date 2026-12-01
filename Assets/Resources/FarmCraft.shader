Shader "Wheat Harvest/Farm Craft"
{
    Properties
    {
        _GrainAxis ("Wood grain follows Y", Float) = 0
        _Steel ("Forged finish", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            float _GrainAxis, _Steel;
            struct Output
            {
                float4 pos : SV_POSITION;
                float3 source : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                fixed4 tint : COLOR0;
                UNITY_FOG_COORDS(3)
            };
            float Hash(float2 p)
            {
                float3 v = frac(float3(p.xyx) * .1031);
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = lerp(Hash(i), Hash(i + float2(1,0)), f.x);
                float b = lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x);
                return lerp(lerp(a, b, f.y), .5, saturate(max(length(ddx(p)), length(ddy(p))) - .45));
            }
            Output vert(appdata_full v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.source = v.vertex.xyz;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.tint = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(Output i, float front : VFACE) : SV_Target
            {
                float3 n = normalize(i.normal) * (front >= 0 ? 1 : -1);
                float3 light = normalize(float3(-.43,.74,-.45));
                float diffuse = .76 + .24 * saturate(dot(n, light));
                float2 p = lerp(i.source.xy, i.source.yx, _GrainAxis);
                p.y += i.source.z * .92;
                float knot = Noise(p * float2(8, 18));
                float fibers = Noise(float2(p.x * 10, p.y * 72 + knot * 2.4));
                float woodTone = .87 + .17 * fibers + .09 * knot;
                float steelTone = .96 + .09 * Noise(i.source.xy * float2(28,78));
                float3 view = normalize(_WorldSpaceCameraPos.xyz - i.world);
                float grazing = pow(1 - saturate(dot(n, view)), 2.3) * .061;
                float gloss = pow(saturate(dot(n, normalize(light + view))), 19.0) * .095;
                float3 shade = i.tint.rgb * diffuse * lerp(woodTone, steelTone, _Steel)
                    + _Steel * (grazing + gloss) * float3(.87,.93,1);
                fixed4 color = fixed4(shade, 1);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
