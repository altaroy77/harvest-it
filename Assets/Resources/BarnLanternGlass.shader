Shader "Wheat Harvest/Barn Lantern Glass"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct Output
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float height : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            Output vert(appdata_base input)
            {
                Output o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.world = mul(unity_ObjectToWorld,input.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.height = input.vertex.y;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            fixed4 frag(Output i) : SV_Target
            {
                half rim = pow(1 - abs(dot(normalize(i.normal),normalize(_WorldSpaceCameraPos-i.world))),2.1);
                half soot = smoothstep(.153,.24,i.height);
                fixed3 middle = lerp(fixed3(.62,.54,.39),fixed3(.35,.294,.209),soot*.8);
                fixed4 color = fixed4(lerp(middle,fixed3(.66,.65,.56),rim*.75),
                    .21 + .25*rim + .17*soot);
                UNITY_APPLY_FOG(i.fogCoord,color);
                return color;
            }
            ENDCG
        }
    }
}
