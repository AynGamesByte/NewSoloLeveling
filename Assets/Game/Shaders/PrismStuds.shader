Shader "SoloLeveling/PrismHub/Studs And Energy"
{
    Properties
    {
        _BaseMap("Prism palette",2D)="white"{}
        _BaseColor("Tint",Color)=(1,1,1,1)
        _StudTex("Raised square studs",2D)="white"{}
        _StudScale("Studs per metre",Float)=3.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            TEXTURE2D(_StudTex);SAMPLER(sampler_StudTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _StudScale;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float2 energy:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half2 energy:TEXCOORD3;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes v)
            {
                Varyings o=(Varyings)0;UNITY_SETUP_INSTANCE_ID(v);UNITY_TRANSFER_INSTANCE_ID(v,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.uv=v.uv;o.energy=v.energy;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 normal=normalize(i.normalWS);half3 an=abs(normal);
                float2 plane=an.y>an.x&&an.y>an.z?i.positionWS.xz:(an.x>an.z?i.positionWS.zy:i.positionWS.xy);
                float2 studUV=plane*_StudScale;
                half stud=SAMPLE_TEXTURE2D(_StudTex,sampler_StudTex,studUV).r;
                half detail=saturate(1.4-length(fwidth(studUV))*.8)*i.energy.y;
                half3 color=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                Light light=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half diffuse=saturate(dot(normal,light.direction));
                half shade=(.55h+.45h*diffuse)*lerp(.6h,1.0h,light.shadowAttenuation);
                half3 lit=color*shade*lerp(1.0h,.83h+stud*.25h,detail);
                half pulse=.94h+.06h*sin(_Time.y*1.7h+i.positionWS.y*.3h);
                return half4(lit+color*i.energy.x*pulse,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
