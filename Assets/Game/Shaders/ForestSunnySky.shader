Shader "SoloLeveling/Forest Sunny Sky"
{
    Properties
    {
        _Zenith ("Upper sky", Color) = (0.12, 0.48, 0.94, 1)
        _Horizon ("Horizon", Color) = (0.48, 0.81, 0.98, 1)
        _CloudColor ("Cloud light", Color) = (1, 0.99, 0.95, 1)
        _CloudShade ("Cloud underside", Color) = (0.66, 0.82, 0.96, 1)
        _CloudAmount ("Cloud coverage", Range(0, 1)) = 0.65
        _SunSize ("Sun radius", Range(0.005, 0.08)) = 0.025
        _Exposure ("Exposure", Range(0.2, 2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _CloudColor, _CloudShade;
                float _CloudAmount, _SunSize, _Exposure;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.direction = TransformObjectToWorldDir(input.positionOS.xyz);
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(d.y), 0.55));
                // Static stepped cloud silhouettes match the world's block shapes.
                // All clouds live in this single background pass: no meshes or updates.
                float azimuth = atan2(d.x, d.z) * (1.0 / 6.2831853) + 0.5;
                float cell = floor(azimuth * 12.0);
                float seed = frac(sin(cell * 57.31 + 3.7) * 43758.54);
                float x = frac(azimuth * 12.0) - 0.5;
                float baseHeight = 0.065 + seed * 0.15;
                float y = d.y - baseHeight;
                float width = 0.27 + seed * 0.08;
                float height = 0.028 + 0.035 * step(abs(x + 0.055), width * 0.68)
                    + 0.038 * step(abs(x + 0.035), width * 0.32);
                float edge = max(abs(x) - width, max(-y, y - height));
                float aa = max(fwidth(edge), 0.0008);
                float cloud = (1.0 - smoothstep(-aa, aa, edge)) * step(seed, _CloudAmount);
                half3 cloudColor = lerp(_CloudShade.rgb, _CloudColor.rgb, smoothstep(0.0, 0.024, y));
                sky = lerp(sky, cloudColor, cloud);
                float sunDistance = length(d - GetMainLight().direction);
                float disc = 1.0 - smoothstep(_SunSize * 0.88, _SunSize, sunDistance);
                float halo = exp2(-sunDistance * sunDistance / (_SunSize * _SunSize * 9.0));
                sky += half3(1.0, 0.78, 0.38) * (disc * 3.0 + halo * 0.22) * (1.0 - cloud);
                return half4(sky * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
