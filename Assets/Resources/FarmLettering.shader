Shader "Wheat Harvest/Farm Lettering"
{
    Properties
    {
        _MainTex ("Font atlas or printed illustration", 2D) = "white" {}
        _PrintedImage ("Use printed colours", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Ink
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR0;
            };

            sampler2D _MainTex;
            float _PrintedImage;

            Varyings Vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color;
                return o;
            }

            fixed4 Ink(Varyings i) : SV_Target
            {
                fixed4 sample = tex2D(_MainTex, i.uv);
                i.color.rgb *= lerp(1, sample.rgb, _PrintedImage);
                i.color.a *= sample.a;
                return i.color;
            }
            ENDCG
        }
    }
}
