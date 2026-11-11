Shader "WarThunderClone/Explosion Particle"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Fragment
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Fragment vert(Vertex input)
            {
                Fragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.uv = input.uv * 2 - 1;
                return output;
            }

            float4 frag(Fragment input) : SV_Target
            {
                float radiusSquared = dot(input.uv, input.uv);
                input.color.a *= 1 - smoothstep(0.1, 1, radiusSquared);
                return input.color;
            }
            ENDCG
        }
    }
}
