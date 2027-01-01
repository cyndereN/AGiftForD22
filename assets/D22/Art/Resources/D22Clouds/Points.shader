Shader "D22/Sound Points"
{
    Properties
    {
        _Sweep ("Height and sound", Vector) = (0,1,0,0)
        _Spacing ("Sample spacing", Float) = .01
        _Motion ("Motion", Float) = 1
        _Pulse ("Sound brightness", Float) = 0
        _Wing ("Flight", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest LEqual
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../Shaders/D22Sweep.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Sweep, _Wing;
                float _Spacing, _Motion, _Pulse;
            CBUFFER_END
            struct Vertex { float3 pos:POSITION; float4 data:COLOR; uint id:SV_VertexID; };
            struct Pixel { float4 pos:SV_POSITION; half2 uv:TEXCOORD0; half4 ink:COLOR; };
            Pixel Vert(Vertex v)
            {
                Pixel o;
                float seed = v.data.w;
                float3 normal = v.data.xyz*2-1;
                D22Flight(v.pos, normal, _Wing);
                float3 world = TransformObjectToWorld(v.pos);
                float3 n = TransformObjectToWorldNormal(normal);
                float d = D22Distance(world, _Sweep);
                float front = saturate(1-abs(d)*10) * saturate(_Sweep.z*22);
                float beat = _Sweep.w;
                float wander = smoothstep(.80,1,seed);
                float wave = sin(_Time.y*2.6 + seed*47 + world.y*_Sweep.y*8);
                float dx = (wave*.21 + beat*.8 + wander*(1.35 + 2.3*beat)) * _Motion;
                world += n * (_Spacing * dx * saturate(d*9));
                float facing = abs(dot(n,GetWorldSpaceNormalizeViewDir(world)));
                float4 pos = TransformWorldToHClip(world);
                float2 corner = float2(v.id & 1u, (v.id >> 1u) & 1u)*2-1;
                float radius = _Spacing*(.34+.34*seed+.15*front+.15*beat);
                float pixelSize = 2*pos.w/(_ScreenParams.y * UNITY_MATRIX_P._m11);
                radius = max(radius, pixelSize*(1.02+.52*seed));
                pos.xy += corner*radius*float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11);
                o.pos = pos;
                o.uv = corner;
                half3 ice = lerp(half3(.048,.41,.60),half3(.47,1.44,1.6),seed);
                ice *= .50 + .7*(1-facing) + .58*_Pulse;
                o.ink.rgb = lerp(ice,half3(3.3,1.63,.43),front);
                o.ink.a = smoothstep(-.018,.012,d) * (.80+.2*wave*_Motion) * (1-.37*wander);
                return o;
            }
            half4 Frag(Pixel i):SV_Target
            {
                half r = dot(i.uv,i.uv);
                clip(1-r);
                return half4(i.ink.rgb,i.ink.a*(1-smoothstep(.13,1,r)));
            }
            ENDHLSL
        }
    }
}
