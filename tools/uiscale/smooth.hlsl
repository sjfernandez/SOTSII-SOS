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
#define SMAASampleLevelZero(tex, coord) tex.SampleLevel(LinearSampler, coord, 0)
#define SMAASampleLevelZeroPoint(tex, coord) tex.SampleLevel(PointSampler, coord, 0)
#define SMAASampleLevelZeroOffset(tex, coord, offset) tex.SampleLevel(LinearSampler, coord, 0, offset)
#define SMAASample(tex, coord) tex.Sample(LinearSampler, coord)
#define SMAASamplePoint(tex, coord) tex.Sample(PointSampler, coord)
#define SMAASampleOffset(tex, coord, offset) tex.Sample(LinearSampler, coord, offset)
#define SMAA_FLATTEN [flatten]
#define SMAA_BRANCH [branch]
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
