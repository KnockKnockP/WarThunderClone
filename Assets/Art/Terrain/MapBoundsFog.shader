Shader "Hidden/WarThunderClone/Map Bounds Fog"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "MapBoundsFog"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
            
            float4 _MapFogBounds,
                   _MapFogParams,
                   _MapFogParams2;
            half4 _MapFogColor, _MapFogSunColor;
            float3 _MapFogSunDirection;

            #define STEPS_PER_PIECE 8

            
            float EdgeDistance(float2 p)
            {
                float2 q = abs(p - _MapFogBounds.xy) - _MapFogBounds.zw;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0);
            }

            float Density(float3 p)
            {
                float buildUp = smoothstep(-_MapFogParams.x, 0.0, EdgeDistance(p.xz)), height = exp(-max(p.y - _MapFogParams.w, 0.0) / _MapFogParams.z);
                return _MapFogParams.y * buildUp * height;
            }
            
            float2 RayRect(float2 origin, float2 direction, float2 halfSize)
            {
                float2 s = step(0.0, direction) * 2.0 - 1.0,
                       inv = 1.0 / (s * max(abs(direction), 1e-6)),
                       t0 = (_MapFogBounds.xy - halfSize - origin) * inv,
                       t1 = (_MapFogBounds.xy + halfSize - origin) * inv,
                       tMin = min(t0, t1),
                       tMax = max(t0, t1);
                return float2(max(tMin.x, tMin.y), min(tMax.x, tMax.y));
            }

            float MarchPiece(float3 origin,
                             float3 direction,
                             float start,
                             float end,
                             float jitter)
            {
                if (end <= start)
                    return 0.0;
                
                float dt = (end - start) / STEPS_PER_PIECE, sum = 0.0;
                
                [unroll]
                for (int i = 0; i < STEPS_PER_PIECE; ++i)
                    sum += Density(origin + direction * (start + (i + jitter) * dt));
                return sum * dt;
            }
            
            float MarchSegment(float3 origin,
                               float3 direction,
                               float start,
                               float end,
                               float2 outer,
                               float jitter)
            {
                if (end <= start)
                    return 0.0;
                
                float a = end, b = end;
                if (outer.x < outer.y)
                {
                    a = clamp(outer.x, start, end);
                    b = clamp(outer.y, start, end);
                }
                return MarchPiece(origin, direction, start, a, jitter) +
                       MarchPiece(origin, direction, a, b, jitter) +
                       MarchPiece(origin, direction, b, end, jitter);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float depth = LoadCameraDepth(input.positionCS.xy);
                bool sky = depth <= 1e-7;
                PositionInputs position = GetPositionInput(input.positionCS.xy, _ScreenSize.zw, max(depth, 1e-7), UNITY_MATRIX_I_VP, UNITY_MATRIX_V);
                float3 origin = _WorldSpaceCameraPos, toSurface = GetAbsolutePositionWS(position.positionWS) - origin;
                float rayLength = max(1e-3, sqrt(dot(toSurface, toSurface)));
                float3 direction = toSurface / rayLength;
                if (sky)
                    rayLength = _MapFogParams2.x;
                
                float2 innerHalf = max(_MapFogBounds.zw - _MapFogParams.x, 0.0),
                       inner = RayRect(origin.xz, direction.xz, innerHalf),
                       outer = RayRect(origin.xz, direction.xz, _MapFogBounds.zw);

                float jitter = InterleavedGradientNoise(input.positionCS.xy, 0), opticalDepth;
                if (inner.x < inner.y && inner.y > 0.0)
                {
                    float enter = clamp(inner.x, 0.0, rayLength), leave = clamp(inner.y, 0.0, rayLength);
                    opticalDepth = MarchSegment(origin, direction, 0.0, enter, outer, jitter) + MarchSegment(origin, direction, leave, rayLength, outer, jitter);
                }
                else
                    opticalDepth = MarchSegment(origin, direction, 0.0, rayLength, outer, jitter);

                half alpha = 1.0 - exp(-opticalDepth);
                if (alpha <= 1e-4)
                    discard;

                half3 color = _MapFogColor.rgb;
                half sun = pow(saturate(dot(direction, _MapFogSunDirection)), 12.0);
                color += _MapFogSunColor.rgb * sun * _MapFogParams2.y;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
