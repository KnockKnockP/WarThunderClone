// Full-screen haze that builds up toward the outer edge of the terrain and is thickest at (and beyond) the edge.
// Fog density depends on where a point is (its distance inside the terrain's outer edge), not on its distance
// from the camera, so the playable middle stays clear. Drawn by MapBoundsFog after the scene, before post-processing.
Shader "Hidden/WarThunderClone/Map Bounds Fog"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"

            // xy: terrain centre (world x, z), zw: terrain half extents (x, z)
            float4 _MapFogBounds;
            // x: fade width inward from the edge (m), y: density at the edge (1/m), z: height falloff above the wall (m),
            // w: wall height (m), up to which the fog has full density
            float4 _MapFogParams;
            // x: ray length used for sky pixels (m), y: sun scatter strength
            float4 _MapFogParams2;
            half4 _MapFogColor;

            #define STEPS_PER_PIECE 8

            struct Attributes
            {
                uint vertexID : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                return output;
            }

            // signed distance (x, z) to the terrain's outer edge: negative inside, 0 on the edge
            float EdgeDistance(float2 p)
            {
                float2 q = abs(p - _MapFogBounds.xy) - _MapFogBounds.zw;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0);
            }

            float Density(float3 p)
            {
                float buildUp = smoothstep(-_MapFogParams.x, 0.0, EdgeDistance(p.xz));
                float height = exp(-max(p.y - _MapFogParams.w, 0.0) / _MapFogParams.z);
                return _MapFogParams.y * buildUp * height;
            }

            // entry / exit distances of the ray (x, z only) through an axis-aligned rectangle; x > y when it misses
            float2 RayRect(float2 origin, float2 direction, float2 halfSize)
            {
                float2 s = step(0.0, direction) * 2.0 - 1.0;
                float2 inv = 1.0 / (s * max(abs(direction), 1e-6));
                float2 t0 = (_MapFogBounds.xy - halfSize - origin) * inv;
                float2 t1 = (_MapFogBounds.xy + halfSize - origin) * inv;
                float2 tMin = min(t0, t1), tMax = max(t0, t1);
                return float2(max(tMin.x, tMin.y), min(tMax.x, tMax.y));
            }

            float MarchPiece(float3 origin, float3 direction, float start, float end, float jitter)
            {
                if (end <= start)
                    return 0.0;
                float dt = (end - start) / STEPS_PER_PIECE;
                float sum = 0.0;
                [unroll]
                for (int i = 0; i < STEPS_PER_PIECE; i++)
                    sum += Density(origin + direction * (start + (i + jitter) * dt));
                return sum * dt;
            }

            // optical depth over [start, end], split where the ray crosses the outer edge so the build-up zone
            // and the area beyond the edge each get their own samples
            float MarchSegment(float3 origin, float3 direction, float start, float end, float2 outer, float jitter)
            {
                if (end <= start)
                    return 0.0;
                float a = end, b = end;
                if (outer.x < outer.y)
                {
                    a = clamp(outer.x, start, end);
                    b = clamp(outer.y, start, end);
                }
                return MarchPiece(origin, direction, start, a, jitter)
                     + MarchPiece(origin, direction, a, b, jitter)
                     + MarchPiece(origin, direction, b, end, jitter);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;
                #if UNITY_REVERSED_Z
                float depth = SampleSceneDepth(uv);
                bool sky = depth <= 1e-7;
                #else
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, SampleSceneDepth(uv));
                bool sky = depth >= 1.0 - 1e-7;
                #endif

                float3 origin = _WorldSpaceCameraPos;
                float3 toSurface = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP) - origin;
                float rayLength = max(1e-3, sqrt(dot(toSurface, toSurface)));
                float3 direction = toSurface / rayLength;
                if (sky)
                    rayLength = _MapFogParams2.x;

                // fog only exists outside the clear inner rectangle
                float2 innerHalf = max(_MapFogBounds.zw - _MapFogParams.x, 0.0);
                float2 inner = RayRect(origin.xz, direction.xz, innerHalf);
                float2 outer = RayRect(origin.xz, direction.xz, _MapFogBounds.zw);

                float jitter = InterleavedGradientNoise(input.positionCS.xy, 0);
                float opticalDepth;
                if (inner.x < inner.y && inner.y > 0.0)
                {
                    float enter = clamp(inner.x, 0.0, rayLength), leave = clamp(inner.y, 0.0, rayLength);
                    opticalDepth = MarchSegment(origin, direction, 0.0, enter, outer, jitter)
                                 + MarchSegment(origin, direction, leave, rayLength, outer, jitter);
                }
                else
                {
                    opticalDepth = MarchSegment(origin, direction, 0.0, rayLength, outer, jitter);
                }

                half alpha = 1.0 - exp(-opticalDepth);
                if (alpha <= 1e-4)
                    discard;

                half3 color = _MapFogColor.rgb;
                half sun = pow(saturate(dot(direction, _MainLightPosition.xyz)), 12.0);
                color += _MainLightColor.rgb * sun * _MapFogParams2.y;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
