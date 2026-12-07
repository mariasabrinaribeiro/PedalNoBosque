Shader "GirlPower/OrlaACNHCozyFade"
{
    Properties
    {
        _Color ("Base Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _ShadowColor ("Cozy Shadow Tint", Color) = (0.38, 0.34, 0.52, 1)
        _RimColor ("Sun Rim Color", Color) = (1.0, 0.90, 0.72, 1)
        _RimPower ("Rim Sharpness", Range(1.0, 8.0)) = 4.2
        _RimStrength ("Rim Strength", Range(0.0, 1.0)) = 0.06
        _WrapAmount ("Soft Wrap Diffuse", Range(0.0, 1.0)) = 0.28
        _Glossiness ("Softness Specular", Range(0.0, 1.0)) = 0.10
        _GroundAO ("Ground Contact AO", Range(0.0, 1.0)) = 0.34
        _GroundAOHeight ("Ground AO Height", Range(0.1, 2.5)) = 0.72
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _CurveStrength ("ACNH Horizon Curve", Range(0.0, 0.01)) = 0.0008
        _OccluderEnabled ("Smooth House Occlusion", Range(0.0, 1.0)) = 1.0
        _OccluderRadius ("Fade Radius", Range(0.5, 2.5)) = 1.35
        _FadeStartHeight ("Fade Only Above Roofline", Range(0.5, 4.0)) = 1.70
        _UseWorldUV ("World Space Tiling", Range(0.0, 1.0)) = 0.0
        _TileScale ("World Tile Scale", Range(0.05, 4.0)) = 0.35
        _TexStrength ("Texture Blend", Range(0.0, 1.0)) = 0.28
        _MicroDetail ("Surface Micro-Grain", Range(0.0, 0.15)) = 0.045
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 200

        CGPROGRAM
        #pragma surface surf CozyACNH fullforwardshadows vertex:vert addshadow noambient alpha:fade
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _ShadowColor;
        fixed4 _RimColor;
        half _RimPower;
        half _RimStrength;
        half _WrapAmount;
        half _Glossiness;
        half _GroundAO;
        half _GroundAOHeight;
        fixed4 _EmissionColor;
        float _CurveStrength;
        half _OccluderEnabled;
        half _OccluderRadius;
        half _FadeStartHeight;
        half _UseWorldUV;
        float _TileScale;
        half _TexStrength;
        half _MicroDetail;
        float4 _BaiaPlayerPos;
        float4 _BaiaCamPos;
        float _BaiaOccluderActive;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
            float3 worldPos;
        };

        void vert(inout appdata_full v)
        {
            if (_CurveStrength > 0.00001)
            {
                float4 worldPos = mul(unity_ObjectToWorld, v.vertex);
                float dz = worldPos.z - _WorldSpaceCameraPos.z;
                float dx = worldPos.x - _WorldSpaceCameraPos.x;
                float distSq = dz * dz + dx * dx * 0.12;
                worldPos.y -= distSq * _CurveStrength;
                v.vertex = mul(unity_WorldToObject, worldPos);
            }
        }

        half4 LightingCozyACNH(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half NdotL = dot(s.Normal, lightDir);
            half wrap = saturate((NdotL + _WrapAmount) / (1.0 + _WrapAmount));
            half3 halfVec = normalize(lightDir + viewDir);
            half NdotH = saturate(dot(s.Normal, halfVec));

            #ifdef UNITY_PASS_FORWARDADD
                half addAtten = smoothstep(0.02, 0.92, atten);
                half3 addDiffuse = s.Albedo * _LightColor0.rgb * (wrap * addAtten * 0.72);
                half addSpec = pow(NdotH, 36.0) * _Glossiness * addAtten * 0.12;
                return half4(addDiffuse + _LightColor0.rgb * addSpec, s.Alpha);
            #else
                half lit = smoothstep(0.08, 0.74, wrap * atten);
                half hemi = saturate(s.Normal.y * 0.5 + 0.5);
                half3 ambientTint = lerp(UNITY_LIGHTMODEL_AMBIENT.rgb * 0.72, unity_AmbientSky.rgb * 0.62, hemi);
                half3 shadowCol = s.Albedo * lerp(_ShadowColor.rgb, _ShadowColor.rgb * 0.75 + ambientTint * 0.45, 0.55);
                half3 litCol = s.Albedo * (_LightColor0.rgb * 0.94 + ambientTint * 0.22);
                half3 finalDiffuse = lerp(shadowCol, litCol, lit);
                half specPower = lerp(12.0, 48.0, saturate(_Glossiness * 2.2));
                half specGain = lerp(0.08, 0.24, saturate(_Glossiness * 2.0));
                half spec = pow(NdotH, specPower) * _Glossiness * lit * specGain;
                return half4(finalDiffuse + _LightColor0.rgb * spec, s.Alpha);
            #endif
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            float alphaFade = 1.0;
            if (_OccluderEnabled > 0.5 && _BaiaOccluderActive > 0.5 && IN.worldPos.y > _FadeStartHeight)
            {
                float3 camToPlayer = _BaiaPlayerPos.xyz - _BaiaCamPos.xyz;
                float camToPlayerLen = max(0.01, length(camToPlayer));
                float3 rayDir = camToPlayer / camToPlayerLen;
                float proj = dot(IN.worldPos - _BaiaCamPos.xyz, rayDir);

                if (proj > 1.5 && proj < camToPlayerLen - 0.35)
                {
                    float3 closest = _BaiaCamPos.xyz + rayDir * proj;
                    float distToRay = length(IN.worldPos - closest);
                    alphaFade = lerp(0.22, 1.0, smoothstep(_OccluderRadius * 0.18, _OccluderRadius, distToRay));
                }
            }

            float2 sampleUV = (_UseWorldUV > 0.5)
                ? (IN.worldPos.xz * _TileScale + float2(IN.worldPos.y * _TileScale * 0.5, 0.0))
                : IN.uv_MainTex;
            fixed3 texSample = tex2D(_MainTex, sampleUV).rgb;
            fixed3 blendedTex = lerp(fixed3(1.0, 1.0, 1.0), texSample, _TexStrength);
            fixed4 c = fixed4(blendedTex, 1.0) * _Color;

            float g1 = sin(IN.worldPos.x * 27.0 + IN.worldPos.z * 21.0);
            float g2 = cos(IN.worldPos.y * 31.0 - IN.worldPos.x * 17.0);
            float microMod = 1.0 + (g1 * g2) * _MicroDetail;

            float aoH = saturate((IN.worldPos.y + 0.16) / max(0.1, _GroundAOHeight));
            float groundAO = lerp(1.0 - _GroundAO * 0.55, 1.0, smoothstep(0.0, 1.0, aoH));
            o.Albedo = saturate(c.rgb * microMod * groundAO);
            o.Alpha = c.a * alphaFade;

            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
            half3 rimEmit = _RimColor.rgb * pow(rim, _RimPower) * _RimStrength * groundAO;
            o.Emission = _EmissionColor.rgb + rimEmit;
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}
