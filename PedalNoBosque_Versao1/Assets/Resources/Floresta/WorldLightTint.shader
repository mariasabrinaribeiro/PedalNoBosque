Shader "PedalNoBosque/WorldLightTint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Headlight ("Headlight viewport center and radii", Vector) = (0, 0, 1, 1)
        _LightStrength ("Light Strength", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct VertexInput
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            float4 _Headlight;
            half _LightStrength;

            FragmentInput vert(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            fixed4 frag(FragmentInput input) : SV_Target
            {
                float2 delta = (input.uv - _Headlight.xy) / max(_Headlight.zw, float2(.001, .001));
                float light = 1.0 - smoothstep(.15, 1.0, length(delta));
                fixed4 tint = input.color;
                tint.a *= 1.0 - light * _LightStrength;
                return tint;
            }
            ENDCG
        }
    }
}
