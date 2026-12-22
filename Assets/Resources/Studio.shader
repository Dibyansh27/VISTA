Shader "Vista/Studio" {
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Background" }
        Pass {
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 pos : SV_POSITION; float4 screen : TEXCOORD0; };
            Varyings vert(float4 p : POSITION) {
                Varyings o;
                o.pos = UnityObjectToClipPos(p);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }
            float4 frag(Varyings i) : SV_Target {
                float2 p = i.screen.xy / i.screen.w;
                p.x = (p.x - .5) * _ScreenParams.x / _ScreenParams.y;
                float2 d = p - float2(0, .58);
                float3 color = float3(.044,.078,.132) + float3(.09,.32,.38)*exp(-6*dot(d,d));
                float2 floorUV = (p-float2(0,.38))*float2(1,5.3);
                float r = length(floorUV);
                color += float3(.07,.20,.17)*exp(-9*r*r);
                color += float3(.18,.5,.43)*(1-smoothstep(.0005,.0035,abs(r-.186)));
                color += float3(.06,.18,.18)*(1-smoothstep(.0005,.003,abs(r-.218)));
                color *= 1-.52*exp(-160*r*r);
                return float4(GammaToLinearSpace(color),1);
            }
            ENDCG
        }
    }
}
