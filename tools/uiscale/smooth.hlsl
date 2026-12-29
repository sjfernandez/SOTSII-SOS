// The three SMAA passes, run in place of the engine's own FXAA (see uiscale.c). SMAA is by Jorge Jimenez
// and others, see smaa/LICENSE.txt.
//
// All three are drawn with the engine's own full screen square, so the inputs match its vertex shader.
// The size is read from the picture itself: the one the engine passes in is wrong when the interface is scaled.
Texture2D Picture : register(t0);
Texture2D Second : register(t1); // the edges, or in the last pass the blend weights
Texture2D Area : register(t2);
Texture2D Search : register(t3);
SamplerState LinearSampler : register(s0);
SamplerState PointSampler : register(s1);

static float4 Metrics;
#define SMAA_RT_METRICS Metrics
#define SMAA_PRESET_ULTRA
// The same as its SMAA_HLSL_4 setting, but that one leaves the sampler slots to chance.
#define SMAA_CUSTOM_SL
#define SMAATexture2D(tex) Texture2D tex
#define SMAATexturePass2D(tex) tex
#ifdef PASS_Blend
#define SMAASampleLevelZero(tex, coord) Mix(tex, coord)
#else
#define SMAASampleLevelZero(tex, coord) tex.SampleLevel(LinearSampler, coord, 0)
#endif
#define SMAASampleLevelZeroPoint(tex, coord) tex.SampleLevel(PointSampler, coord, 0)
#define SMAASampleLevelZeroOffset(tex, coord, offset) tex.SampleLevel(LinearSampler, coord, 0, offset)
#define SMAASample(tex, coord) tex.Sample(LinearSampler, coord)
#ifdef PASS_Edges
#define SMAASamplePoint(tex, coord) saturate(tex.Sample(PointSampler, coord))
#else
#define SMAASamplePoint(tex, coord) tex.Sample(PointSampler, coord)
#endif
#define SMAASampleOffset(tex, coord, offset) tex.Sample(LinearSampler, coord, offset)
#define SMAA_FLATTEN [flatten]
#define SMAA_BRANCH [branch]

// The engine's lights and explosions go far above white. Half of 5 is still white on the screen, so mixing
// them as they are leaves their edges jagged. This is the same mix, with every pixel cut off at white first.
// A pixel that isn't mixed keeps its full brightness.
float4 Mix(Texture2D tex, float2 coord)
{
	float2 p = coord * Metrics.zw - 0.5, whole = floor(p + 0.001), part = saturate(p - whole);
	float2 a = (whole + 0.5) * Metrics.xy, b = a + Metrics.xy;
	float4 color = tex.SampleLevel(PointSampler, a, 0);
	if (any(part > 0.002))
	{
		float4 top = lerp(saturate(color), saturate(tex.SampleLevel(PointSampler, float2(b.x, a.y), 0)), part.x);
		float4 low = lerp(saturate(tex.SampleLevel(PointSampler, float2(a.x, b.y), 0)), saturate(tex.SampleLevel(PointSampler, b, 0)), part.x);
		color = lerp(top, low, part.y);
	}
	return color;
}

#include "smaa/SMAA.hlsl"

void Measure()
{
	float w, h;
	Picture.GetDimensions(w, h);
	Metrics = float4(1 / w, 1 / h, w, h);
}

float4 Edges(float4 p : SV_Position) : SV_Target
{
	float4 o[3];
	Measure();
	float2 t = p.xy * Metrics.xy;
	SMAAEdgeDetectionVS(t, o);
	return float4(SMAAColorEdgeDetectionPS(t, o, Picture), 0, 0);
}

float4 Weights(float4 p : SV_Position) : SV_Target
{
	float4 o[3]; float2 pix;
	Measure();
	float2 t = p.xy * Metrics.xy;
	SMAABlendingWeightCalculationVS(t, pix, o);
	return SMAABlendingWeightCalculationPS(t, pix, o, Second, Area, Search, 0);
}

float4 Blend(float4 p : SV_Position, float2 t : TEXCOORD0) : SV_Target
{
	float4 o;
	Measure();
	SMAANeighborhoodBlendingVS(t, o);
	return SMAANeighborhoodBlendingPS(t, o, Picture, Second);
}
