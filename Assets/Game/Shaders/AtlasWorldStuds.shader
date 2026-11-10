Shader "SoloLeveling/Atlas World Studs"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette / Base Map (mesh UV)", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [Normal][NoScaleOffset] _StudNormalMap("Stud Normal Map", 2D) = "bump" {}
        _StudSize("Stud Size (metres)", Float) = 0.5
        _StudsPerTile("Studs Across Normal Texture", Float) = 1
        _StudStrength("Stud Strength", Range(0, 2)) = 1
        [Enum(Object Locked, 0, World, 1)] _StudSpace("Stud Coordinates", Float) = 0
        _StudOffset("Stud Offset (metres XYZ)", Vector) = (0, 0, 0, 0)
        _Metallic("Metallic", Range(0, 1)) = 0
        _Smoothness("Smoothness", Range(0, 1)) = 0.15
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200
        Cull Back
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_StudNormalMap); SAMPLER(sampler_StudNormalMap);

        // Identical material layout in every pass keeps the SRP Batcher compatible.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float4 _StudOffset;
            float _StudSize;
            float _StudsPerTile;
            half _StudStrength;
            half _StudSpace;
            half _Metallic;
            half _Smoothness;
        CBUFFER_END

        struct StudAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float2 lightmapUV : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct StudVaryings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float3 normalWS : TEXCOORD2;
            float3 metricPositionOS : TEXCOORD3;
            float3 normalOS : TEXCOORD4;
            DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 5);
            half4 fogAndVertexLight : TEXCOORD6;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        StudVaryings StudVertex(StudAttributes input)
        {
            StudVaryings output = (StudVaryings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionCS = position.positionCS;
            output.positionWS = position.positionWS;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.normalOS = input.normalOS;
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);

            // Column lengths include nonuniform Transform and parent scale.
            // Position retains local orientation, but distances are measured in metres.
            float3 scale = float3(length(unity_ObjectToWorld._m00_m10_m20),
                                  length(unity_ObjectToWorld._m01_m11_m21),
                                  length(unity_ObjectToWorld._m02_m12_m22));
            output.metricPositionOS = input.positionOS.xyz * scale;
            OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
            OUTPUT_SH(output.normalWS, output.vertexSH);
            output.fogAndVertexLight = half4(ComputeFogFactor(position.positionCS.z),
                VertexLighting(position.positionWS, output.normalWS));
            return output;
        }

        half3 StudNormalWS(StudVaryings input)
        {
            half3 geometricNormal = normalize(input.normalWS);
            bool worldSpace = _StudSpace > 0.5h;
            float3 position = (worldSpace ? input.positionWS : input.metricPositionOS) + _StudOffset.xyz;
            float3 faceNormal = worldSpace ? geometricNormal : normalize(input.normalOS);
            float3 axis = abs(faceNormal);
            float2 plane;
            float3 tangent, bitangent;

            // Box projection: one normal-map sample per pixel, independent of atlas UVs.
            // Signed bases make the relief point outwards on all six cube faces.
            if (axis.y >= axis.x && axis.y >= axis.z)
            {
                float side = faceNormal.y >= 0 ? 1 : -1;
                plane = float2(position.x, -position.z * side);
                tangent = float3(1, 0, 0); bitangent = float3(0, 0, -side);
            }
            else if (axis.x >= axis.z)
            {
                float side = faceNormal.x >= 0 ? 1 : -1;
                plane = float2(-position.z * side, position.y);
                tangent = float3(0, 0, -side); bitangent = float3(0, 1, 0);
            }
            else
            {
                float side = faceNormal.z >= 0 ? 1 : -1;
                plane = float2(position.x * side, position.y);
                tangent = float3(side, 0, 0); bitangent = float3(0, 1, 0);
            }

            float tileMetres = max(0.01, _StudSize) * max(1.0, _StudsPerTile);
            float2 uv = plane / tileMetres;
            half3 detail = UnpackNormalScale(SAMPLE_TEXTURE2D(_StudNormalMap, sampler_StudNormalMap, uv), _StudStrength);
            if (!worldSpace)
            {
                // Transform unit directions, not inverse-scaled normals: stretching
                // a cube must not weaken the bump along its stretched axis.
                tangent = TransformObjectToWorldDir(tangent);
                bitangent = TransformObjectToWorldDir(bitangent);
            }
            float3 slope = detail.x * tangent + detail.y * bitangent;
            slope -= geometricNormal * dot(slope, geometricNormal);
            return normalize(geometricNormal * max(0.01h, detail.z) + slope);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex StudVertex
            #pragma fragment StudFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK

            half4 StudFragment(StudVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normalWS = StudNormalWS(input);
                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normalWS;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.fogCoord = input.fogAndVertexLight.x;
                lighting.vertexLighting = input.fogAndVertexLight.yzw;
                lighting.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, normalWS);
                lighting.shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.normalTS = half3(0, 0, 1);
                surface.occlusion = 1;
                surface.alpha = 1;
                half4 color = UniversalFragmentPBR(lighting, surface);
                color.rgb = MixFog(color.rgb, lighting.fogCoord);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex StudVertex
            #pragma fragment StudDepthNormals
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 StudDepthNormals(StudVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 normalWS = StudNormalWS(input);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = saturate(PackNormalOctQuadEncode(normalWS) * 0.5 + 0.5);
                    return half4(PackFloat2To888(oct), 0);
                #else
                    return half4(normalWS, 0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
