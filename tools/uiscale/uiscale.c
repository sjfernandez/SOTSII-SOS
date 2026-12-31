// UI scaling helper for Sword of the Stars II.
//
// The engine draws its interface one pixel per pixel, so it shrinks on big screens. This DLL sits
// beside mars.exe under the name of a small sound library that mars.exe loads (X3DAudio1_7.dll)
// and passes the sound calls on to the real one. It tells the engine the window is 1080 pixels
// high, then enlarges every screen sized image and drawing area behind its back. The window and
// the 3D stay at full resolution, mouse positions are converted, and mars.exe is never edited.
//
// It also tells Windows that the game copes with display scaling. Without that, a screen set to 125%
// gives the game fewer pixels and Windows stretches the picture, which blurs it.
//
// It gives empty station slots on the star map a picture of their own (see EmptySlots) and keeps
// fleet paths and node lines behind the icons and name plates (see PathsBehind).
//
// Last, it draws parts of the 3D better than the engine does: smoother edges (see Smooth) and softer
// shading in corners and gaps (see Occlude). Some of the engine's shaders it swaps for its own (see g_swaps):
// that gives soft shadow edges, and glows and bright lights that keep their color.
//
// uiscale.ini beside the DLL: [UI] Height=1080 and SharpScaling=1, [Picture] EdgeSmoothing=1,
// Occlusion=1, SoftShadows=1 and Colors=1. 0 turns any of them off. Delete the DLL to remove it.
#define COBJMACROS
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <d3d10.h>
#include "smaa/AreaTex.h"
#include "smaa/SearchTex.h"
#include "Edges.h" // these are made from smooth.hlsl and occlude.hlsl by build.sh
#include "Weights.h"
#include "Blend.h"
#include "Occlude.h"
#include "Soften.h"
#include "Light.h" // from light.hlsl
#include "Bright.h" // from color.hlsl
#include "Final.h"

static int g_target = 1080;
static int g_rw, g_rh, g_vw, g_vh; // real size, and the size the engine is told
static HWND g_wnd;
static HANDLE g_log = INVALID_HANDLE_VALUE;
static int g_logLines;
static wchar_t g_dir[MAX_PATH];

void *memset(void *d, int c, size_t n) { unsigned char *p = d; while (n--) *p++ = (unsigned char)c; return d; }
void *memcpy(void *d, const void *s, size_t n) { unsigned char *p = d; const unsigned char *q = s; while (n--) *p++ = *q++; return d; }
int memcmp(const void *a, const void *b, size_t n) { const unsigned char *p = a, *q = b; for (; n; n--, p++, q++) if (*p != *q) return *p - *q; return 0; }
int _fltused = 0;

static void Log(const char *f, ...)
{
	char b[1024]; DWORD n; va_list a;
	if (g_log == INVALID_HANDLE_VALUE || g_logLines > 400) return;
	g_logLines++;
	va_start(a, f); n = (DWORD)wvsprintfA(b, f, a); va_end(a);
	b[n++] = '\r'; b[n++] = '\n';
	WriteFile(g_log, b, n, &n, 0);
}

static BOOL Scaling(void) { return g_vh && g_vh != g_rh; }

static void SetSize(int w, int h)
{
	if (w <= 0 || h <= 0 || (w == g_rw && h == g_rh)) return;
	g_rw = g_vw = w; g_rh = g_vh = h;
	if (g_target > 0 && h > g_target) { g_vh = g_target; g_vw = MulDiv(w, g_target, h); }
	Log("window %dx%d, engine told %dx%d", g_rw, g_rh, g_vw, g_vh);
}

static int FloorDiv(int v, int num, int den) // v * num / den, rounded down
{
	double r = (double)v * num / den; int i = (int)r;
	return r < i ? i - 1 : i;
}
static int UpX(int v) { return FloorDiv(v, g_rw, g_vw); }
static int UpY(int v) { return FloorDiv(v, g_rh, g_vh); }
static int DownX(int v) { return FloorDiv(v, g_vw, g_rw); }
static int DownY(int v) { return FloorDiv(v, g_vh, g_rh); }

// ---- window and mouse ----
static WNDPROC g_proc;
static LRESULT CALLBACK Proc(HWND h, UINT m, WPARAM w, LPARAM l)
{
	if (!g_wnd) g_wnd = h;
	if (h == g_wnd)
	{
		if (m == WM_SIZE && l)
		{
			SetSize(LOWORD(l), HIWORD(l));
			if (Scaling()) l = MAKELPARAM(g_vw, g_vh);
		}
		else if (m >= WM_MOUSEFIRST && m <= WM_XBUTTONDBLCLK && m != WM_MOUSEWHEEL && Scaling())
			l = MAKELPARAM(DownX((short)LOWORD(l)), DownY((short)HIWORD(l)));
	}
	return CallWindowProcW(g_proc, h, m, w, l);
}

static ATOM (WINAPI *o_RegisterClassExW)(const WNDCLASSEXW *);
static ATOM WINAPI h_RegisterClassExW(const WNDCLASSEXW *c)
{
	WNDCLASSEXW d;
	if (g_proc || !c) return o_RegisterClassExW(c);
	d = *c; g_proc = d.lpfnWndProc; d.lpfnWndProc = Proc;
	return o_RegisterClassExW(&d);
}

static BOOL (WINAPI *o_GetClientRect)(HWND, RECT *);
static BOOL WINAPI h_GetClientRect(HWND h, RECT *r)
{
	BOOL ok = o_GetClientRect(h, r);
	if (ok && h == g_wnd && r->right > 0 && r->bottom > 0)
	{
		SetSize(r->right, r->bottom);
		r->right = g_vw; r->bottom = g_vh;
	}
	return ok;
}

static BOOL (WINAPI *o_ScreenToClient)(HWND, POINT *);
static BOOL WINAPI h_ScreenToClient(HWND h, POINT *p)
{
	BOOL ok = o_ScreenToClient(h, p);
	if (ok && h == g_wnd && Scaling()) { p->x = DownX(p->x); p->y = DownY(p->y); }
	return ok;
}

// ---- drawing ----
// The engine gets stand-ins for the device and swap chain. Patching the real ones doesn't last:
// Windows rewrites the device's function table when multithread protection is switched off.
#define SLOTS 128
typedef struct { void **vtbl; void *real; void *table[SLOTS]; } StandIn;
static StandIn g_dev, g_chain;
#define DEV(d) ((ID3D10Device *)((StandIn *)(d))->real)
#define CHAIN(s) ((IDXGISwapChain *)((StandIn *)(s))->real)
static ID3D10Texture2DVtbl o_tex;
static BOOL g_texDone;
static BYTE *g_code; // one small jump per function: swap in the real object, call its function

static BOOL MakeStandIn(StandIn *s, void *real, int slots, BYTE *code)
{
	int i;
	for (i = 0; i < slots; i++, code += 32)
	{
		BYTE *p = code;
		*p++ = 0x8B; *p++ = 0x44; *p++ = 0x24; *p++ = 0x04;            // mov eax, [esp+4]
		*p++ = 0x8B; *p++ = 0x40; *p++ = 0x04;                         // mov eax, [eax+4]
		*p++ = 0x89; *p++ = 0x44; *p++ = 0x24; *p++ = 0x04;            // mov [esp+4], eax
		*p++ = 0x8B; *p++ = 0x00;                                      // mov eax, [eax]
		*p++ = 0xFF; *p++ = 0xA0; *(DWORD *)p = (DWORD)i * 4;          // jmp [eax+slot*4]
		s->table[i] = code;
	}
	s->real = real; s->vtbl = s->table;
	return TRUE;
}
#define SLOT(T, F) (FIELD_OFFSET(T, F) / sizeof(void *))

static BOOL g_smoothing, g_occluding; // the engine's shader for that is the current one
static BOOL g_big; // the current target is one we enlarged
static UINT g_nvp, g_nsc;
static D3D10_VIEWPORT g_vp[16];
static D3D10_RECT g_sc[16];

static BOOL Patch(void **slot, void *fn)
{
	DWORD old;
	if (!VirtualProtect(slot, sizeof(void *), PAGE_EXECUTE_READWRITE, &old)) return FALSE;
	*slot = fn;
	VirtualProtect(slot, sizeof(void *), old, &old);
	return TRUE;
}

static BOOL TargetLike(const D3D10_TEXTURE2D_DESC *d)
{
	return (d->BindFlags & (D3D10_BIND_RENDER_TARGET | D3D10_BIND_DEPTH_STENCIL)) || d->Usage == D3D10_USAGE_STAGING;
}

static BYTE *g_mod[2]; static DWORD g_modSize[2];
static BOOL FromEngine(void *caller)
{
	int i;
	for (i = 0; i < 2; i++) if (g_mod[i] && (DWORD)((BYTE *)caller - g_mod[i]) < g_modSize[i]) return TRUE;
	return FALSE;
}
static void FindEngine(void)
{
	int i;
	g_mod[0] = (BYTE *)GetModuleHandleW(0); g_mod[1] = (BYTE *)GetModuleHandleW(L"d3dx10_42.dll");
	for (i = 0; i < 2; i++) if (g_mod[i]) g_modSize[i] = ((IMAGE_NT_HEADERS *)(g_mod[i] + ((IMAGE_DOS_HEADER *)g_mod[i])->e_lfanew))->OptionalHeader.SizeOfImage;
}

static void STDMETHODCALLTYPE h_TexGetDesc(ID3D10Texture2D *t, D3D10_TEXTURE2D_DESC *d)
{
	o_tex.GetDesc(t, d);
	if (FromEngine(__builtin_return_address(0)) && Scaling() && (int)d->Width == g_rw && (int)d->Height == g_rh && TargetLike(d)) { d->Width = g_vw; d->Height = g_vh; }
}

static void HookTexture(ID3D10Texture2D *t)
{
	if (g_texDone || !t) return;
	g_texDone = TRUE;
	o_tex = *t->lpVtbl;
	if (!Patch((void **)&t->lpVtbl->GetDesc, h_TexGetDesc)) Log("could not hook textures");
}

static BOOL IsBig(ID3D10Resource *r)
{
	D3D10_TEXTURE2D_DESC d; ID3D10Texture2D *t; BOOL big = FALSE;
	if (!r || !Scaling()) return FALSE;
	if (SUCCEEDED(ID3D10Resource_QueryInterface(r, &IID_ID3D10Texture2D, (void **)&t)))
	{
		HookTexture(t);
		o_tex.GetDesc(t, &d);
		big = (int)d.Width == g_rw && (int)d.Height == g_rh && TargetLike(&d);
		ID3D10Texture2D_Release(t);
	}
	return big;
}

static void ApplyViewports(ID3D10Device *d)
{
	D3D10_VIEWPORT v[16]; UINT i;
	for (i = 0; i < g_nvp; i++)
	{
		v[i] = g_vp[i];
		if (g_big)
		{
			int l = UpX(v[i].TopLeftX), t = UpY(v[i].TopLeftY);
			v[i].Width = (UINT)(UpX(g_vp[i].TopLeftX + (int)g_vp[i].Width) - l);
			v[i].Height = (UINT)(UpY(g_vp[i].TopLeftY + (int)g_vp[i].Height) - t);
			v[i].TopLeftX = l; v[i].TopLeftY = t;
		}
	}
	ID3D10Device_RSSetViewports(DEV(d), g_nvp, g_nvp ? v : 0);
}

static void ApplyScissors(ID3D10Device *d)
{
	D3D10_RECT r[16]; UINT i;
	for (i = 0; i < g_nsc; i++)
	{
		r[i] = g_sc[i];
		if (g_big) { r[i].left = UpX(r[i].left); r[i].top = UpY(r[i].top); r[i].right = UpX(r[i].right); r[i].bottom = UpY(r[i].bottom); }
	}
	ID3D10Device_RSSetScissorRects(DEV(d), g_nsc, g_nsc ? r : 0);
}

static void STDMETHODCALLTYPE h_OMSetRenderTargets(ID3D10Device *d, UINT n, ID3D10RenderTargetView *const *rt, ID3D10DepthStencilView *ds)
{
	ID3D10Resource *r = 0; BOOL big;
	ID3D10Device_OMSetRenderTargets(DEV(d), n, rt, ds);
	if (n && rt && rt[0]) ID3D10RenderTargetView_GetResource(rt[0], &r);
	else if (ds) ID3D10DepthStencilView_GetResource(ds, &r);
	if (!r) return;
	big = IsBig(r);
	ID3D10Resource_Release(r);
	if (big && !g_big) { static int k; if (k++ < 5) Log("drawing to an enlarged target, area %d,%d %ux%u", g_nvp ? g_vp[0].TopLeftX : 0, g_nvp ? g_vp[0].TopLeftY : 0, g_nvp ? g_vp[0].Width : 0, g_nvp ? g_vp[0].Height : 0); }
	if (big != g_big) { g_big = big; ApplyViewports(d); ApplyScissors(d); }
}

static void STDMETHODCALLTYPE h_RSSetViewports(ID3D10Device *d, UINT n, const D3D10_VIEWPORT *v)
{
	UINT i;
	g_nvp = v ? min(n, 16) : 0;
	for (i = 0; i < g_nvp; i++) g_vp[i] = v[i];
	ApplyViewports(d);
}

static void STDMETHODCALLTYPE h_RSSetScissorRects(ID3D10Device *d, UINT n, const D3D10_RECT *r)
{
	UINT i;
	g_nsc = r ? min(n, 16) : 0;
	for (i = 0; i < g_nsc; i++) g_sc[i] = r[i];
	ApplyScissors(d);
}

// Anything that saves and restores these must see the engine's numbers, or they'd be enlarged twice.
static void STDMETHODCALLTYPE h_RSGetViewports(ID3D10Device *d, UINT *n, D3D10_VIEWPORT *v)
{
	UINT i, c = *n;
	if (v) { memset(v, 0, c * sizeof *v); for (i = 0; i < c && i < g_nvp; i++) v[i] = g_vp[i]; }
	*n = g_nvp;
}
static void STDMETHODCALLTYPE h_RSGetScissorRects(ID3D10Device *d, UINT *n, D3D10_RECT *r)
{
	UINT i, c = *n;
	if (r) { memset(r, 0, c * sizeof *r); for (i = 0; i < c && i < g_nsc; i++) r[i] = g_sc[i]; }
	*n = g_nsc;
}
static void STDMETHODCALLTYPE h_ClearState(ID3D10Device *d)
{
	g_nvp = g_nsc = 0; g_big = FALSE; g_smoothing = g_occluding = FALSE;
	ID3D10Device_ClearState(DEV(d));
}

static HRESULT STDMETHODCALLTYPE h_CreateTexture2D(ID3D10Device *d, const D3D10_TEXTURE2D_DESC *c, const D3D10_SUBRESOURCE_DATA *init, ID3D10Texture2D **out)
{
	D3D10_TEXTURE2D_DESC n; HRESULT hr; BOOL big;
	if (!c) return ID3D10Device_CreateTexture2D(DEV(d), c, init, out);
	n = *c;
	big = Scaling() && !init && (int)c->Width == g_vw && (int)c->Height == g_vh && TargetLike(c);
	if (big) { n.Width = g_rw; n.Height = g_rh; }
	hr = ID3D10Device_CreateTexture2D(DEV(d), &n, init, out);
	if (TargetLike(c)) Log("target %ux%u format %u bind %x usage %u samples %u mips %u%s hr %x", c->Width, c->Height, c->Format, c->BindFlags, c->Usage, c->SampleDesc.Count, c->MipLevels, big ? " ENLARGED" : "", hr);
	if (SUCCEEDED(hr) && out) HookTexture(*out);
	return hr;
}

static HRESULT STDMETHODCALLTYPE h_CreateSamplerState(ID3D10Device *d, const D3D10_SAMPLER_DESC *s, ID3D10SamplerState **out)
{
	if (s) Log("sampler filter %x address %u", s->Filter, s->AddressU);
	return ID3D10Device_CreateSamplerState(DEV(d), s, out);
}

static void STDMETHODCALLTYPE h_CopySubresourceRegion(ID3D10Device *d, ID3D10Resource *dst, UINT ds, UINT x, UINT y, UINT z, ID3D10Resource *src, UINT ss, const D3D10_BOX *b)
{
	BOOL sb = IsBig(src), db = IsBig(dst); D3D10_BOX n;
	if (db) { x = UpX(x); y = UpY(y); }
	if (sb && b)
	{
		n = *b; n.left = UpX(b->left); n.top = UpY(b->top);
		n.right = db ? (UINT)UpX(b->right) : n.left + (b->right - b->left);
		n.bottom = db ? (UINT)UpY(b->bottom) : n.top + (b->bottom - b->top);
		b = &n;
	}
	ID3D10Device_CopySubresourceRegion(DEV(d), dst, ds, x, y, z, src, ss, b);
}

static HRESULT STDMETHODCALLTYPE h_ScGetDesc(IDXGISwapChain *s, DXGI_SWAP_CHAIN_DESC *d)
{
	HRESULT hr = IDXGISwapChain_GetDesc(CHAIN(s), d);
	if (SUCCEEDED(hr) && Scaling() && (int)d->BufferDesc.Width == g_rw && (int)d->BufferDesc.Height == g_rh) { d->BufferDesc.Width = g_vw; d->BufferDesc.Height = g_vh; }
	return hr;
}
static HRESULT STDMETHODCALLTYPE h_ResizeBuffers(IDXGISwapChain *s, UINT n, UINT w, UINT h, DXGI_FORMAT f, UINT fl)
{
	HRESULT hr; UINT rw = w, rh = h;
	if (Scaling() && (int)w == g_vw && (int)h == g_vh) { rw = g_rw; rh = g_rh; }
	hr = IDXGISwapChain_ResizeBuffers(CHAIN(s), n, rw, rh, f, fl);
	Log("screen buffer asked %ux%u, made %ux%u, hr %x", w, h, rw, rh, hr);
	return hr;
}
static HRESULT STDMETHODCALLTYPE h_ResizeTarget(IDXGISwapChain *s, const DXGI_MODE_DESC *m)
{
	DXGI_MODE_DESC n;
	if (!m) return IDXGISwapChain_ResizeTarget(CHAIN(s), m);
	n = *m;
	if (Scaling() && (int)n.Width == g_vw && (int)n.Height == g_vh) { n.Width = g_rw; n.Height = g_rh; }
	return IDXGISwapChain_ResizeTarget(CHAIN(s), &n);
}

// ---- edge smoothing ----
// The engine smooths edges with FXAA, one shader that blurs along anything that looks like an edge. This
// draws SMAA instead: find the edges, work out their shapes, then blend only those pixels. It runs in the
// same place and only when the launcher's antialiasing is on. If anything is missing, FXAA runs as before.
enum { EDGES, WEIGHTS, BLEND };
static BOOL g_smooth;
static ID3D10PixelShader *g_fxaa, *g_pass[3];
static ID3D10ShaderResourceView *g_area, *g_search, *g_view[2];
static ID3D10RenderTargetView *g_step[2];
static ID3D10SamplerState *g_sampler[2];
static UINT g_smoothW, g_smoothH;
typedef struct { BOOL indexed; UINT n, start; int base; } Square; // the draw call the engine makes

#define FREE(p) do { if (p) { IUnknown_Release((IUnknown *)(p)); (p) = 0; } } while (0)

static BOOL Picture(ID3D10Device *r, UINT w, UINT h, DXGI_FORMAT f, const void *data, UINT pitch, ID3D10ShaderResourceView **view, ID3D10RenderTargetView **target)
{
	D3D10_TEXTURE2D_DESC d = { w, h, 1, 1, f, { 1, 0 }, D3D10_USAGE_DEFAULT, D3D10_BIND_SHADER_RESOURCE, 0, 0 };
	D3D10_SUBRESOURCE_DATA s = { data, pitch, 0 }; ID3D10Texture2D *t; BOOL ok;
	if (target) d.BindFlags |= D3D10_BIND_RENDER_TARGET;
	if (FAILED(ID3D10Device_CreateTexture2D(r, &d, data ? &s : 0, &t))) return FALSE;
	ok = SUCCEEDED(ID3D10Device_CreateShaderResourceView(r, (ID3D10Resource *)t, 0, view))
		&& (!target || SUCCEEDED(ID3D10Device_CreateRenderTargetView(r, (ID3D10Resource *)t, 0, target)));
	ID3D10Texture2D_Release(t);
	return ok;
}

static BOOL SmoothReady(ID3D10Device *r, UINT w, UINT h)
{
	if (!g_sampler[1])
	{
		D3D10_SAMPLER_DESC s = { D3D10_FILTER_MIN_MAG_LINEAR_MIP_POINT, D3D10_TEXTURE_ADDRESS_CLAMP, D3D10_TEXTURE_ADDRESS_CLAMP, D3D10_TEXTURE_ADDRESS_CLAMP, 0, 1, D3D10_COMPARISON_NEVER, { 0 }, 0, D3D10_FLOAT32_MAX };
		if (!Picture(r, AREATEX_WIDTH, AREATEX_HEIGHT, DXGI_FORMAT_R8G8_UNORM, areaTexBytes, AREATEX_PITCH, &g_area, 0)
			|| !Picture(r, SEARCHTEX_WIDTH, SEARCHTEX_HEIGHT, DXGI_FORMAT_R8_UNORM, searchTexBytes, SEARCHTEX_PITCH, &g_search, 0)
			|| FAILED(ID3D10Device_CreatePixelShader(r, c_Edges, sizeof c_Edges, &g_pass[EDGES]))
			|| FAILED(ID3D10Device_CreatePixelShader(r, c_Weights, sizeof c_Weights, &g_pass[WEIGHTS]))
			|| FAILED(ID3D10Device_CreatePixelShader(r, c_Blend, sizeof c_Blend, &g_pass[BLEND]))
			|| FAILED(ID3D10Device_CreateSamplerState(r, &s, &g_sampler[0]))) return FALSE;
		s.Filter = D3D10_FILTER_MIN_MAG_MIP_POINT;
		if (FAILED(ID3D10Device_CreateSamplerState(r, &s, &g_sampler[1]))) return FALSE;
	}
	if (w == g_smoothW && h == g_smoothH) return TRUE;
	FREE(g_view[0]); FREE(g_view[1]); FREE(g_step[0]); FREE(g_step[1]);
	g_smoothW = g_smoothH = 0;
	if (!Picture(r, w, h, DXGI_FORMAT_R8G8_UNORM, 0, 0, &g_view[EDGES], &g_step[EDGES])
		|| !Picture(r, w, h, DXGI_FORMAT_R8G8B8A8_UNORM, 0, 0, &g_view[WEIGHTS], &g_step[WEIGHTS])) return FALSE;
	g_smoothW = w; g_smoothH = h;
	return TRUE;
}

static void DrawSquare(ID3D10Device *r, const Square *q)
{
	if (q->indexed) ID3D10Device_DrawIndexed(r, q->n, q->start, q->base); else ID3D10Device_Draw(r, q->n, q->start);
}

// Everything here goes to the real device, and every setting is put back at the end.
static BOOL Smooth(ID3D10Device *r, const Square *q)
{
	enum { RT = D3D10_SIMULTANEOUS_RENDER_TARGET_COUNT };
	static const float none[4];
	ID3D10ShaderResourceView *in[4] = { 0 }, *look[3]; ID3D10SamplerState *sm[2] = { 0 };
	ID3D10RenderTargetView *rt[RT] = { 0 }; ID3D10DepthStencilView *ds = 0; ID3D10BlendState *bs = 0;
	ID3D10Resource *res = 0; ID3D10Texture2D *t = 0; D3D10_TEXTURE2D_DESC d; D3D10_VIEWPORT vp[16], full = { 0 };
	float factor[4]; UINT mask, nvp = 16; int i; BOOL ok = FALSE;

	ID3D10Device_PSGetShaderResources(r, 0, 4, in);
	if (in[0]) ID3D10ShaderResourceView_GetResource(in[0], &res);
	if (res && SUCCEEDED(ID3D10Resource_QueryInterface(res, &IID_ID3D10Texture2D, (void **)&t)))
	{
		ID3D10Texture2D_GetDesc(t, &d);
		ok = d.SampleDesc.Count == 1 && SmoothReady(r, d.Width, d.Height);
	}
	FREE(t); FREE(res);
	if (ok)
	{
		ID3D10Device_OMGetRenderTargets(r, RT, rt, &ds);
		ID3D10Device_OMGetBlendState(r, &bs, factor, &mask);
		ID3D10Device_PSGetSamplers(r, 0, 2, sm);
		ID3D10Device_RSGetViewports(r, &nvp, vp);
		full.Width = d.Width; full.Height = d.Height; full.MaxDepth = 1;

		ID3D10Device_PSSetSamplers(r, 0, 2, g_sampler);
		ID3D10Device_OMSetBlendState(r, 0, none, 0xffffffff);
		ID3D10Device_RSSetViewports(r, 1, &full);
		look[0] = g_view[EDGES]; look[1] = g_area; look[2] = g_search;
		for (i = EDGES; i <= WEIGHTS; i++)
		{
			ID3D10Device_OMSetRenderTargets(r, 1, &g_step[i], 0);
			ID3D10Device_ClearRenderTargetView(r, g_step[i], none);
			if (i == WEIGHTS) ID3D10Device_PSSetShaderResources(r, 1, 3, look);
			ID3D10Device_PSSetShader(r, g_pass[i]);
			DrawSquare(r, q);
		}

		ID3D10Device_OMSetRenderTargets(r, RT, rt, ds);
		ID3D10Device_OMSetBlendState(r, bs, factor, mask);
		ID3D10Device_RSSetViewports(r, nvp, nvp ? vp : 0);
		ID3D10Device_PSSetShaderResources(r, 1, 1, &g_view[WEIGHTS]);
		ID3D10Device_PSSetShader(r, g_pass[BLEND]);
		DrawSquare(r, q);

		ID3D10Device_PSSetShader(r, g_fxaa);
		ID3D10Device_PSSetShaderResources(r, 0, 4, in);
		ID3D10Device_PSSetSamplers(r, 0, 2, sm);
		{ static BOOL said; if (!said) { said = TRUE; Log("smoothing edges, picture %ux%u format %u, %s %u", d.Width, d.Height, d.Format, q->indexed ? "indexed" : "plain", q->n); } }
	}
	else { g_smooth = g_smoothing = FALSE; Log("COULD NOT SMOOTH EDGES, the engine's own way stays"); }
	for (i = 0; i < 4; i++) FREE(in[i]);
	for (i = 0; i < RT; i++) FREE(rt[i]);
	FREE(sm[0]); FREE(sm[1]); FREE(ds); FREE(bs);
	return ok;
}

// ---- corners and gaps ----
// The engine darkens places that less light gets into, but with hard lines beside every edge and stripes on
// flat hulls. This does the same job in two steps, a rough one and one that evens it out (see occlude.hlsl).
// It runs in the same place and only when the launcher's ambient occlusion is on.
static BOOL g_occlude;
static ID3D10PixelShader *g_crease, *g_rough, *g_soften;
static ID3D10ShaderResourceView *g_roughView;
static ID3D10RenderTargetView *g_roughStep;
static UINT g_roughW, g_roughH;

static BOOL OccludeReady(ID3D10Device *r, UINT w, UINT h)
{
	if (!g_soften && (FAILED(ID3D10Device_CreatePixelShader(r, c_Occlude, sizeof c_Occlude, &g_rough))
		|| FAILED(ID3D10Device_CreatePixelShader(r, c_Soften, sizeof c_Soften, &g_soften)))) return FALSE;
	if (w == g_roughW && h == g_roughH) return TRUE;
	FREE(g_roughView); FREE(g_roughStep);
	g_roughW = g_roughH = 0;
	if (!Picture(r, w, h, DXGI_FORMAT_R8_UNORM, 0, 0, &g_roughView, &g_roughStep)) return FALSE;
	g_roughW = w; g_roughH = h;
	return TRUE;
}

// The engine has the surface directions and positions in the first two slots, and only lets the last step
// write the one channel it keeps this in. Everything is put back at the end.
static BOOL Occlude(ID3D10Device *r, const Square *q)
{
	enum { RT = D3D10_SIMULTANEOUS_RENDER_TARGET_COUNT };
	static const float none[4], open[4] = { 1, 1, 1, 1 };
	ID3D10ShaderResourceView *in[3] = { 0 }; ID3D10RenderTargetView *rt[RT] = { 0 }; ID3D10DepthStencilView *ds = 0; ID3D10BlendState *bs = 0;
	ID3D10Resource *res = 0; ID3D10Texture2D *t = 0; D3D10_TEXTURE2D_DESC d; float factor[4]; UINT mask; int i; BOOL ok = FALSE;

	ID3D10Device_PSGetShaderResources(r, 0, 3, in);
	if (in[1]) ID3D10ShaderResourceView_GetResource(in[1], &res);
	if (res && SUCCEEDED(ID3D10Resource_QueryInterface(res, &IID_ID3D10Texture2D, (void **)&t)))
	{
		ID3D10Texture2D_GetDesc(t, &d);
		ok = d.SampleDesc.Count == 1 && OccludeReady(r, d.Width, d.Height);
	}
	FREE(t); FREE(res);
	if (ok)
	{
		ID3D10Device_OMGetRenderTargets(r, RT, rt, &ds);
		ID3D10Device_OMGetBlendState(r, &bs, factor, &mask);
		ID3D10Device_OMSetBlendState(r, 0, none, 0xffffffff);
		ID3D10Device_OMSetRenderTargets(r, 1, &g_roughStep, 0);
		ID3D10Device_ClearRenderTargetView(r, g_roughStep, open);
		ID3D10Device_PSSetShader(r, g_rough);
		DrawSquare(r, q);

		ID3D10Device_OMSetRenderTargets(r, RT, rt, ds);
		ID3D10Device_OMSetBlendState(r, bs, factor, mask);
		ID3D10Device_PSSetShaderResources(r, 2, 1, &g_roughView);
		ID3D10Device_PSSetShader(r, g_soften);
		DrawSquare(r, q);

		ID3D10Device_PSSetShader(r, g_crease);
		ID3D10Device_PSSetShaderResources(r, 2, 1, &in[2]);
		{ static BOOL said; if (!said) { said = TRUE; Log("softer corners and gaps, picture %ux%u", d.Width, d.Height); } }
	}
	else { g_occlude = g_occluding = FALSE; Log("COULD NOT SOFTEN CORNERS, the engine's own way stays"); }
	for (i = 0; i < 3; i++) FREE(in[i]);
	for (i = 0; i < RT; i++) FREE(rt[i]);
	FREE(ds); FREE(bs);
	return ok;
}

// True when one of the engine's squares has been drawn a better way.
static BOOL Better(ID3D10Device *r, const Square *q)
{
	return (g_smoothing && Smooth(r, q)) || (g_occluding && Occlude(r, q));
}

// ---- shaders swapped for our own ----
// These take the same inputs as the engine's and give the same kind of output, so the engine can go on using
// them as if they were its own. Each is told by its length and the compiler's checksum.
static BOOL g_shadows, g_colors;
static const struct { const char *what; BOOL *on; SIZE_T len; BYTE sum[16]; const BYTE *code; SIZE_T size; } g_swaps[] =
{
	{ "sunlight", &g_shadows, 5100, { 0x2a, 0xf3, 0x43, 0xcb, 0x13, 0xce, 0x5b, 0x2a, 0x5b, 0x12, 0x45, 0x24, 0xae, 0xf8, 0x64, 0x93 }, c_Light, sizeof c_Light },
	{ "glow", &g_colors, 2412, { 0xfc, 0x68, 0xfe, 0x17, 0xa4, 0xd8, 0x48, 0x3f, 0x52, 0x77, 0x4e, 0x9d, 0x40, 0xac, 0x83, 0xdb }, c_Bright, sizeof c_Bright },
	{ "last step", &g_colors, 3224, { 0x6f, 0xbf, 0xdb, 0xbe, 0xa2, 0x7c, 0xbd, 0xc8, 0xb2, 0xfe, 0x25, 0x1d, 0xaa, 0xe2, 0xee, 0xb0 }, c_Final, sizeof c_Final },
};
static BOOL Swap(ID3D10Device *r, const void *code, SIZE_T len, ID3D10PixelShader **out)
{
	int i;
	for (i = 0; i < sizeof g_swaps / sizeof *g_swaps; i++)
		if (*g_swaps[i].on && len == g_swaps[i].len && !memcmp((const BYTE *)code + 4, g_swaps[i].sum, 16))
		{
			BOOL ok = SUCCEEDED(ID3D10Device_CreatePixelShader(r, g_swaps[i].code, g_swaps[i].size, out));
			Log("%s %s", g_swaps[i].what, ok ? "swapped" : "COULD NOT BE SWAPPED, the engine's own stays");
			return ok;
		}
	return FALSE;
}

static HRESULT STDMETHODCALLTYPE h_CreatePixelShader(ID3D10Device *d, const void *code, SIZE_T len, ID3D10PixelShader **out)
{
	// The compiler's own checksums of the engine's shaders.
	static const BYTE crease[16] = { 0x36, 0xf9, 0x43, 0x17, 0x3c, 0x02, 0xd7, 0x9e, 0x1a, 0x3c, 0x19, 0xc3, 0x86, 0x7c, 0xfa, 0xf6 };
	static const BYTE fxaa[16] = { 0x55, 0x34, 0x87, 0x9c, 0xe2, 0x0d, 0x19, 0x48, 0x57, 0xf4, 0x8f, 0xd0, 0x54, 0x7f, 0xf6, 0x3a };
	HRESULT hr;
	if (code && out && Swap(DEV(d), code, len, out)) return S_OK;
	hr = ID3D10Device_CreatePixelShader(DEV(d), code, len, out);
	if (g_smooth && SUCCEEDED(hr) && out && len == 11180 && !memcmp((const BYTE *)code + 4, fxaa, 16))
	{
		// Held on to, so that no other shader can turn up at the same address.
		FREE(g_fxaa); g_fxaa = *out; ID3D10PixelShader_AddRef(g_fxaa);
		Log("found the engine's edge smoothing");
	}
	if (g_occlude && SUCCEEDED(hr) && out && len == 2996 && !memcmp((const BYTE *)code + 4, crease, 16))
	{
		FREE(g_crease); g_crease = *out; ID3D10PixelShader_AddRef(g_crease);
		Log("found the engine's occlusion");
	}
	return hr;
}
static void STDMETHODCALLTYPE h_PSSetShader(ID3D10Device *d, ID3D10PixelShader *p)
{
	g_smoothing = g_smooth && p && p == g_fxaa;
	g_occluding = g_occlude && p && p == g_crease;
	ID3D10Device_PSSetShader(DEV(d), p);
}
static void STDMETHODCALLTYPE h_Draw(ID3D10Device *d, UINT n, UINT start)
{
	Square q = { FALSE, n, start, 0 };
	if (!Better(DEV(d), &q)) ID3D10Device_Draw(DEV(d), n, start);
}
static void STDMETHODCALLTYPE h_DrawIndexed(ID3D10Device *d, UINT n, UINT start, INT base)
{
	Square q = { TRUE, n, start, base };
	if (!Better(DEV(d), &q)) ID3D10Device_DrawIndexed(DEV(d), n, start, base);
}

// Asking the stand-in for the device again must give the stand-in, not the real one.
static HRESULT STDMETHODCALLTYPE h_DevQuery(ID3D10Device *d, REFIID id, void **out)
{
	if (out && (IsEqualGUID(id, &IID_ID3D10Device) || IsEqualGUID(id, &IID_IUnknown))) { ID3D10Device_AddRef(DEV(d)); *out = d; return S_OK; }
	return ID3D10Device_QueryInterface(DEV(d), id, out);
}
static HRESULT STDMETHODCALLTYPE h_ScQuery(IDXGISwapChain *s, REFIID id, void **out)
{
	if (out && (IsEqualGUID(id, &IID_IDXGISwapChain) || IsEqualGUID(id, &IID_IUnknown))) { IDXGISwapChain_AddRef(CHAIN(s)); *out = s; return S_OK; }
	return IDXGISwapChain_QueryInterface(CHAIN(s), id, out);
}

typedef HRESULT (WINAPI *CreateFn)(IDXGIAdapter *, D3D10_DRIVER_TYPE, HMODULE, UINT, UINT, DXGI_SWAP_CHAIN_DESC *, IDXGISwapChain **, ID3D10Device **);
static CreateFn o_Create;
static HRESULT WINAPI h_Create(IDXGIAdapter *a, D3D10_DRIVER_TYPE t, HMODULE sw, UINT fl, UINT ver, DXGI_SWAP_CHAIN_DESC *d, IDXGISwapChain **sc, ID3D10Device **dev)
{
	enum { DEVSLOTS = sizeof(ID3D10DeviceVtbl) / sizeof(void *), SCSLOTS = sizeof(IDXGISwapChainVtbl) / sizeof(void *) };
	DXGI_SWAP_CHAIN_DESC n; HRESULT hr; DWORD old;
	// Set up even when there's nothing to scale yet, as a small window can be made bigger later.
	if (!d || !sc || !dev || g_dev.real) { Log("left alone"); return o_Create(a, t, sw, fl, ver, d, sc, dev); }
	if (!g_code) g_code = VirtualAlloc(0, (DEVSLOTS + SCSLOTS) * 32, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
	if (!g_code) { Log("NO MEMORY"); return E_OUTOFMEMORY; }
	n = *d;
	if (Scaling() && (int)n.BufferDesc.Width == g_vw && (int)n.BufferDesc.Height == g_vh) { n.BufferDesc.Width = g_rw; n.BufferDesc.Height = g_rh; }
	hr = o_Create(a, t, sw, fl, ver, &n, sc, dev);
	Log("device driver %u windowed %u samples %u made %ux%u hr %x", t, n.Windowed, n.SampleDesc.Count, n.BufferDesc.Width, n.BufferDesc.Height, hr);
	if (FAILED(hr) || !*dev || !*sc) return hr;
	FindEngine();
	MakeStandIn(&g_dev, *dev, DEVSLOTS, g_code);
	MakeStandIn(&g_chain, *sc, SCSLOTS, g_code + DEVSLOTS * 32);
	if (!VirtualProtect(g_code, (DEVSLOTS + SCSLOTS) * 32, PAGE_EXECUTE_READ, &old)) Log("COULD NOT START THE STAND-INS");
	FlushInstructionCache(GetCurrentProcess(), g_code, (DEVSLOTS + SCSLOTS) * 32);
#define D(F) g_dev.table[SLOT(ID3D10DeviceVtbl, F)] = (void *)h_##F
#define S(F, N) g_chain.table[SLOT(IDXGISwapChainVtbl, F)] = (void *)N
	D(OMSetRenderTargets); D(RSSetViewports); D(RSSetScissorRects); D(RSGetViewports); D(RSGetScissorRects);
	D(ClearState); D(CreateTexture2D); D(CopySubresourceRegion); D(CreateSamplerState);
	if (g_smooth || g_occlude || g_shadows || g_colors) { D(CreatePixelShader); D(PSSetShader); D(Draw); D(DrawIndexed); }
	g_dev.table[0] = (void *)h_DevQuery;
	S(QueryInterface, h_ScQuery); S(GetDesc, h_ScGetDesc); S(ResizeBuffers, h_ResizeBuffers); S(ResizeTarget, h_ResizeTarget);
	*dev = (ID3D10Device *)&g_dev; *sc = (IDXGISwapChain *)&g_chain;
	Log("stand-ins ready, %d and %d functions", DEVSLOTS, SCSLOTS);
	return hr;
}

// ---- start up ----
static BOOL HookImport(const char *dll, const char *name, void *fn, void **old)
{
	BYTE *b = (BYTE *)GetModuleHandleW(0);
	IMAGE_NT_HEADERS *nt = (IMAGE_NT_HEADERS *)(b + ((IMAGE_DOS_HEADER *)b)->e_lfanew);
	IMAGE_IMPORT_DESCRIPTOR *i = (IMAGE_IMPORT_DESCRIPTOR *)(b + nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT].VirtualAddress);
	for (; i->Name; i++)
	{
		IMAGE_THUNK_DATA *o = (IMAGE_THUNK_DATA *)(b + i->OriginalFirstThunk), *f = (IMAGE_THUNK_DATA *)(b + i->FirstThunk);
		if (!i->OriginalFirstThunk || lstrcmpiA((char *)b + i->Name, dll)) continue;
		for (; o->u1.AddressOfData; o++, f++)
		{
			if (IMAGE_SNAP_BY_ORDINAL(o->u1.Ordinal) || lstrcmpA((char *)((IMAGE_IMPORT_BY_NAME *)(b + o->u1.AddressOfData))->Name, name)) continue;
			*old = (void *)f->u1.Function;
			return Patch((void **)&f->u1.Function, fn);
		}
	}
	return FALSE;
}

static void *p_Calculate, *p_Initialize;
void __cdecl LoadReal(void)
{
	wchar_t p[MAX_PATH]; HMODULE m;
	if (p_Calculate) return;
	GetSystemDirectoryW(p, MAX_PATH - 20); lstrcatW(p, L"\\X3DAudio1_7.dll");
	m = LoadLibraryW(p);
	p_Initialize = (void *)GetProcAddress(m, "X3DAudioInitialize");
	p_Calculate = (void *)GetProcAddress(m, "X3DAudioCalculate");
	Log("real sound library %s", p_Calculate && p_Initialize ? "loaded" : "MISSING");
}
__declspec(naked) void X3DAudioCalculate(void) { __asm { call LoadReal } __asm { jmp dword ptr [p_Calculate] } }
__declspec(naked) void X3DAudioInitialize(void) { __asm { call LoadReal } __asm { jmp dword ptr [p_Initialize] } }

// Has to run before the game makes a window or asks for the screen size. Loading with mars.exe is early enough.
static void SharpScaling(void)
{
	HMODULE u = GetModuleHandleW(L"user32.dll");
	BOOL (WINAPI *context)(HANDLE) = (void *)GetProcAddress(u, "SetProcessDpiAwarenessContext"); // Windows 10 and later
	BOOL (WINAPI *aware)(void) = (void *)GetProcAddress(u, "SetProcessDPIAware");
	BOOL ok = context && context((HANDLE)-3); // per screen, so a second screen with another scale is sharp too
	if (!ok && aware) ok = aware();
	Log("sharp scaling %s, screen %dx%d", ok ? "on" : "NOT ACCEPTED", GetSystemMetrics(SM_CXSCREEN), GetSystemMetrics(SM_CYSCREEN));
}

// ---- empty station slots on the star map ----
// The engine draws a ring for each slot under a system's name plate. For an empty one it uses the same
// ring, much fainter, which can't be seen zoomed out. This draws the sprite SystemTagEmpty (skin1.xml)
// there instead, the same way the engine draws the station icons, and hides the faint ring.
// Without the sprite, or with another mars.exe, the engine's own ring stays.
static void *g_empty, *p_find, *p_texture, *p_coords, *p_draw, *p_iconsDone, *p_dimRest, *p_dimDone;
static const wchar_t *p_name = L"SystemTagEmpty";

// Runs where the engine looks up its last station icon: ecx is the skin, the name and a 0 are on the stack.
static __declspec(naked) void FindIcons(void)
{
	__asm {
		push ecx
		push 0
		push dword ptr [p_name]
		call dword ptr [p_find]
		mov g_empty, eax
		pop ecx
		jmp dword ptr [p_find]
	}
}

// Runs once per slot, 45 units apart, when the engine has no built station left to draw.
static __declspec(naked) void DrawEmpty(void)
{
	__asm {
		cmp g_empty, 0
		je done
		mov eax, [esp + 0x6c]
		mov ecx, [eax + 0x844] // slots in this system
		imul ecx, 45
		cmp [esp + 0x30], ecx
		jge done
		mov edx, g_empty
		mov eax, [edx + 0x4c]
		call dword ptr [p_texture]
		mov edi, [esp + 0x64]
		mov esi, eax
		cmp [edi + 0x90], esi
		je same
		test esi, esi
		je drop
		mov eax, [esi]
		push esi
		call dword ptr [eax + 4]
	drop:
		mov eax, [edi + 0x90]
		test eax, eax
		je keep
		mov ecx, [eax]
		push eax
		call dword ptr [ecx + 8]
	keep:
		mov [edi + 0x90], esi
	same:
		mov eax, g_empty
		lea edx, [esp + 0xcc]
		lea esi, [esp + 0xd8]
		call dword ptr [p_coords]
		dec dword ptr [esp + 0x28] // the engine counts what it draws here as built
		jmp dword ptr [p_draw]
	done:
		jmp dword ptr [p_iconsDone]
	}
}

// Runs for each piece of an empty slot's ring, to pick its color.
static __declspec(naked) void DimRing(void)
{
	__asm {
		cmp g_empty, 0
		je dim
		xor eax, eax
		mov [esp + 0xa4], eax
		mov [esp + 0xa8], eax
		mov [esp + 0xac], eax
		mov [esp + 0xb0], eax
		jmp dword ptr [p_dimDone]
	dim:
		mov ecx, [esp + 0x164]
		jmp dword ptr [p_dimRest]
	}
}

static BOOL PatchCode(BYTE *at, const char *head, int nh, void *fn, int len)
{
	DWORD old; int i;
	if (!VirtualProtect(at, len, PAGE_EXECUTE_READWRITE, &old)) return FALSE;
	for (i = 0; i < nh; i++) at[i] = (BYTE)head[i];
	*(int *)(at + nh) = (int)((BYTE *)fn - (at + nh + 4));
	for (i = nh + 4; i < len; i++) at[i] = 0x90;
	VirtualProtect(at, len, old, &old);
	FlushInstructionCache(GetCurrentProcess(), at, len);
	return TRUE;
}

typedef struct { DWORD at; int n; const char *is; } Code; // what this mars.exe has in the places we use

static BOOL Known(const Code *c, int n)
{
	BYTE *b = (BYTE *)GetModuleHandleW(0);
	DWORD size = ((IMAGE_NT_HEADERS *)(b + ((IMAGE_DOS_HEADER *)b)->e_lfanew))->OptionalHeader.SizeOfImage;
	for (; n; n--, c++) if (c->at + c->n > size || memcmp(b + c->at, c->is, c->n)) return FALSE;
	return TRUE;
}

static void EmptySlots(void)
{
	static const Code code[] = {
		{ 0x1601ef, 5, "\xe8\xdc\x97\x07\x00" },
		{ 0x15eef6, 6, "\x0f\x84\xb1\x03\x00\x00" },
		{ 0x15ef04, 6, "\x0f\x85\xa3\x03\x00\x00" },
		{ 0x15ef53, 29, "\x8b\x4c\x24\x60\x8b\x81\x5c\x14\x00\x00\x8d\x94\x24\xcc\x00\x00\x00\x8d\xb4\x24\xd8\x00\x00\x00\xe8\xc0\x25\x0d\x00" },
		{ 0x15ef78, 12, "\x8b\x4c\x24\x64\x8b\x11\x8b\x02\xff\x44\x24\x28" },
		{ 0x15f2ad, 11, "\x8b\x44\x24\x6c\x83\xb8\x44\x08\x00\x00\x00" },
		{ 0x15f4fb, 2, "\x7d\x3a" },
		{ 0x15f537, 14, "\x8b\x8c\x24\x64\x01\x00\x00\x8b\x94\x24\x68\x01\x00\x00" },
	};
	BYTE *b = (BYTE *)GetModuleHandleW(0); int i;
	if (!Known(code, sizeof(code) / sizeof(code[0]))) { Log("not the mars.exe we know, empty station slots left alone"); return; }
	p_find = b + 0x1d99d0; p_texture = b + 0x3d4c0; p_coords = b + 0x231530; p_draw = b + 0x15ef78;
	p_iconsDone = b + 0x15f2ad; p_dimRest = b + 0x15f53e; p_dimDone = b + 0x15f56f;
	i = PatchCode(b + 0x1601ef, "\xe8", 1, FindIcons, 5) && PatchCode(b + 0x15eef6, "\x0f\x84", 2, DrawEmpty, 6)
		&& PatchCode(b + 0x15ef04, "\x0f\x85", 2, DrawEmpty, 6) && PatchCode(b + 0x15f537, "\xe9", 1, DimRing, 7);
	Log(i ? "empty station slots on" : "COULD NOT CHANGE THE EMPTY STATION SLOTS");
}

// ---- fleet paths and node lines on the star map ----
// The engine draws the map in passes: 0x800 has the system icons, 0x1000 the name plates and stations,
// 0x2000 comes last. Each pass starts with the fleet paths, node lines and Zuul tunnels, so the last one
// puts them on top of it all. This draws them in the first of the three only. That pass comes out paler
// than the last one, so the color going in is squared and dimmed a little, which gives back the shade the
// paths had. Node lines and tunnels have pictures with colors of their own, so theirs was matched by eye.
// A tunnel's color shows its health, from red to purple, so those have to stay easy to tell apart.
static void *p_path, *p_pathDone, *p_node, *p_nodeColor, *p_tunnel, *p_tunnelColor;
static const float g_pathDim = 0.82f;
static const float g_nodeColor[3] = { 0.9f, 0.3f, 1.4f }, g_tunnelColor[3] = { 0.72f, 1.1f, 0.9f }; // red, green, blue

// Runs for each path: eax is the path, edi what the engine knows about this pass.
static __declspec(naked) void DrawPath(void)
{
	__asm {
		cmp dword ptr [edi + 0x1c], 0x800
		jne skip
		sub esp, 12
		mov ecx, esp
		fld dword ptr [eax + 0x18]
		fmul dword ptr [eax + 0x18]
		fmul dword ptr [g_pathDim]
		fstp dword ptr [ecx]
		fld dword ptr [eax + 0x1c]
		fmul dword ptr [eax + 0x1c]
		fmul dword ptr [g_pathDim]
		fstp dword ptr [ecx + 4]
		fld dword ptr [eax + 0x20]
		fmul dword ptr [eax + 0x20]
		fmul dword ptr [g_pathDim]
		fstp dword ptr [ecx + 8]
		mov edx, [ecx + 8]
		jmp dword ptr [p_path] // sets ecx + 8 to edx and goes on
	skip:
		jmp dword ptr [p_pathDone]
	}
}

static __declspec(naked) void DrawNode(void)
{
	__asm {
		cmp dword ptr [edi + 0x1c], 0x800
		jne skip
		sub esp, 16
		mov ecx, esp
		jmp dword ptr [p_node]
	skip:
		jmp dword ptr [p_pathDone]
	}
}

static __declspec(naked) void DrawTunnel(void)
{
	__asm {
		cmp dword ptr [edi + 0x1c], 0x800
		jne skip
		mov edx, [eax + 0x14]
		lea ecx, [eax + 0x24]
		jmp dword ptr [p_tunnel]
	skip:
		jmp dword ptr [p_pathDone]
	}
}

// eax is the color about to be used.
static __declspec(naked) void NodeColor(void)
{
	__asm {
		fld dword ptr [eax]
		fmul dword ptr [g_nodeColor]
		fstp dword ptr [eax]
		fld dword ptr [eax + 4]
		fmul dword ptr [g_nodeColor + 4]
		fstp dword ptr [eax + 4]
		fld dword ptr [eax + 8]
		fmul dword ptr [g_nodeColor + 8]
		fstp dword ptr [eax + 8]
		push eax
		push edx
		mov edx, [ecx + 0x20]
		jmp dword ptr [p_nodeColor]
	}
}

static __declspec(naked) void TunnelColor(void)
{
	__asm {
		fld dword ptr [eax]
		fmul dword ptr [g_tunnelColor]
		fstp dword ptr [eax]
		fld dword ptr [eax + 4]
		fmul st, st
		fmul dword ptr [g_tunnelColor + 4]
		fstp dword ptr [eax + 4]
		fld dword ptr [eax + 8]
		fmul dword ptr [g_tunnelColor + 8]
		fstp dword ptr [eax + 8]
		push eax
		push edx
		mov edx, [ecx + 0x24]
		jmp dword ptr [p_tunnelColor]
	}
}

static void PathsBehind(void)
{
	static const Code code[] = {
		{ 0x25dcd, 4, "\x8b\x7c\x24\x14" },
		{ 0x25e10, 25, "\x8b\x50\x18\x83\xec\x0c\x8b\xcc\x89\x11\x8b\x50\x1c\x89\x51\x04\x8b\x50\x20\x83\xec\x10\x89\x51\x08" },
		{ 0x25e66, 6, "\x8b\x4e\x18\x2b\x4e\x14" },
		{ 0x25e47, 5, "\x83\xec\x10\x8b\xcc" },
		{ 0x25de7, 6, "\x8b\x50\x14\x8d\x48\x24" },
		{ 0x25b91, 5, "\x50\x52\x8b\x51\x20" },
		{ 0x25d60, 5, "\x50\x52\x8b\x51\x24" },
	};
	BYTE *b = (BYTE *)GetModuleHandleW(0); int i;
	if (!Known(code, sizeof(code) / sizeof(code[0]))) { Log("not the mars.exe we know, fleet paths and node lines left alone"); return; }
	p_path = b + 0x25e23; p_pathDone = b + 0x25e66;
	p_node = b + 0x25e4c; p_nodeColor = b + 0x25b96; p_tunnel = b + 0x25ded; p_tunnelColor = b + 0x25d65;
	i = PatchCode(b + 0x25e10, "\xe9", 1, DrawPath, 6)
		&& PatchCode(b + 0x25e47, "\xe9", 1, DrawNode, 5) && PatchCode(b + 0x25b91, "\xe9", 1, NodeColor, 5)
		&& PatchCode(b + 0x25de7, "\xe9", 1, DrawTunnel, 6) && PatchCode(b + 0x25d60, "\xe9", 1, TunnelColor, 5);
	Log(i ? "fleet paths and node lines behind the icons" : "COULD NOT MOVE THE FLEET PATHS AND NODE LINES");
}

// ---- the Suul'ka reflect shield ----
// The shield puts a plate in front of each ship and missile aimed at the Suul'ka, and the plate follows it
// by a bare pointer. It does the same with Tempest Array shots, but only missiles and torpedoes tell the
// shield when they end, so the plate's next move reads freed memory and the game can crash. The engine takes an object off its list of live ones as soon as it's removed,
// whatever removed it, so look there first: plates let go of what's gone, and never pick it up.
static void *p_ship, *p_shipSkip, *p_missile, *p_missileSkip, *p_plate, *p_plateSkip, *p_letGo;
static int g_gone;

static BOOL __cdecl StillThere(BYTE *scene, BYTE *o)
{
	BYTE *n = *(BYTE **)(*(BYTE **)(scene + 0x2c) + 4); int id;
	if (!ReadProcessMemory(GetCurrentProcess(), o + 8, &id, 4, 0)) return FALSE; // its memory may be gone too
	while (!n[0x15])
	{
		int is = *(int *)(n + 0xc);
		if (is == id) return *(BYTE **)(n + 0x10) == o;
		n = *(BYTE **)(n + (is < id ? 8 : 0));
	}
	return FALSE;
}

static void __cdecl WasGone(int plate)
{
	int lines = g_logLines;
	if (g_gone++ >= 10) return;
	g_logLines = 0; // say it even when the log is full, crash reports need it
	Log("reflect shield: plate %d let go of something that was gone", plate);
	g_logLines = lines;
}

static __declspec(naked) void ShieldShip(void)
{
	__asm {
		push dword ptr [ebx]
		push dword ptr [ebp + 0x3c]
		call StillThere
		add esp, 8
		test eax, eax
		jz gone
		mov ecx, [ebx]
		mov eax, [ecx]
		mov edx, [eax + 0x1c]
		jmp dword ptr [p_ship]
	gone:
		jmp dword ptr [p_shipSkip]
	}
}

static __declspec(naked) void ShieldMissile(void)
{
	__asm {
		push dword ptr [ebx]
		push dword ptr [ebp + 0x3c]
		call StillThere
		add esp, 8
		test eax, eax
		jz gone
		mov ecx, [ebx]
		mov edx, [ecx]
		mov eax, [edx + 0x1c]
		jmp dword ptr [p_missile]
	gone:
		jmp dword ptr [p_missileSkip]
	}
}

static __declspec(naked) void ShieldPlate(void)
{
	__asm {
		mov ecx, [edi + 4]
		test ecx, ecx
		jz done
		push ecx
		push dword ptr [ebx + 0x3c]
		call StillThere
		add esp, 8
		test eax, eax
		jz gone
		mov ecx, [edi + 4]
		jmp dword ptr [p_plate]
	gone:
		push dword ptr [edi + 0x1c]
		call WasGone
		add esp, 4
		push edi
		call dword ptr [p_letGo]
	done:
		jmp dword ptr [p_plateSkip]
	}
}

static void ReflectShield(void)
{
	static const Code code[] = {
		{ 0x124b51, 10, "\x8b\x0b\x8b\x01\x8b\x50\x1c\x8b\x75\x3c" },
		{ 0x124c98, 11, "\x8b\x6c\x24\x10\x83\xc3\x04\x3b\x5c\x24\x34" },
		{ 0x124cfc, 10, "\x8b\x0b\x8b\x11\x8b\x42\x1c\x8b\x75\x3c" },
		{ 0x124e76, 7, "\x83\xc3\x04\x3b\x5c\x24\x20" },
		{ 0x12494e, 11, "\x8b\x4f\x04\x85\xc9\x0f\x84\xec\x00\x00\x00" },
		{ 0x124959, 8, "\x8b\x11\x8b\x42\x1c\x8b\x73\x3c" },
		{ 0x124a45, 7, "\x8b\x4c\x24\x7c\x5e\x5d\x5b" },
		{ 0x1250b0, 12, "\x51\x55\x8b\x6c\x24\x0c\x56\x8b\x75\x00\xc6\x45" }, // a plate lets go
		{ 0xaafce, 9, "\x8d\x44\x24\x14\x8d\x77\x04\x50\x8d" },               // an object leaves the list
		{ 0x1ad57c, 7, "\x8b\x4a\x04\x80\x79\x15\x00" },                     // the search in that list
		{ 0x1ad588, 3, "\x39\x79\x0c" },
	};
	BYTE *b = (BYTE *)GetModuleHandleW(0); int i;
	if (!Known(code, sizeof(code) / sizeof(code[0]))) { Log("not the mars.exe we know, reflect shield left alone"); return; }
	p_ship = b + 0x124b58; p_shipSkip = b + 0x124c98; p_missile = b + 0x124d03; p_missileSkip = b + 0x124e76;
	p_plate = b + 0x124959; p_plateSkip = b + 0x124a45; p_letGo = b + 0x1250b0;
	i = PatchCode(b + 0x124b51, "\xe9", 1, ShieldShip, 7) && PatchCode(b + 0x124cfc, "\xe9", 1, ShieldMissile, 7)
		&& PatchCode(b + 0x12494e, "\xe9", 1, ShieldPlate, 5);
	Log(i ? "reflect shield only follows what's still there" : "COULD NOT CHANGE THE REFLECT SHIELD");
}

// ---- the Suul'ka teleport bubble ----
// Movement keeps a list of the ships in its bubble, by bare pointers too, and nothing takes a ship off it when
// it dies. The list is rebuilt while the power is held, but not after that, and the next use of a dead ship crashes.
// Three loops walk the list: clearing the bubble, fading the ships and moving them. Each skips what's gone.
static void *b_clear, *b_clearSkip, *b_fade, *b_fadeSkip, *b_move, *b_moveSkip;
static int g_bubbleGone;

static BOOL __cdecl InBubble(BYTE *owner, BYTE *ship)
{
	int lines = g_logLines;
	if (!ship) return FALSE;
	if (StillThere(*(BYTE **)(owner + 0x3c), ship)) return TRUE;
	if (g_bubbleGone++ < 10)
	{
		g_logLines = 0; // as above, even when the log is full
		Log("teleport bubble: skipped a ship that was gone");
		g_logLines = lines;
	}
	return FALSE;
}

static __declspec(naked) void BubbleClear(void)
{
	__asm {
		push dword ptr [edi]
		push dword ptr [ebp + 0xc]
		call InBubble
		add esp, 8
		test eax, eax
		jz gone
		mov eax, [edi]
		jmp dword ptr [b_clear]
	gone:
		jmp dword ptr [b_clearSkip]
	}
}

static __declspec(naked) void BubbleFade(void)
{
	__asm {
		push dword ptr [esi]
		push dword ptr [ebp + 0xc]
		call InBubble
		add esp, 8
		test eax, eax
		jz gone
		mov eax, [esi]
		jmp dword ptr [b_fade]
	gone:
		jmp dword ptr [b_fadeSkip]
	}
}

static __declspec(naked) void BubbleMove(void)
{
	__asm {
		push dword ptr [edi]
		push dword ptr [ebp + 0xc]
		call InBubble
		add esp, 8
		test eax, eax
		jz gone
		fldz
		mov ecx, [edi]
		fst dword ptr [esp + 0x90]
		jmp dword ptr [b_move]
	gone:
		jmp dword ptr [b_moveSkip]
	}
}

static void TeleportBubble(void)
{
	static const Code code[] = {
		{ 0x12cbcf, 6, "\x8b\xbb\xbc\x07\x00\x00" },                         // the list
		{ 0x12cce7, 13, "\x8b\x07\x85\xc0\x74\x22\xc6\x80\x02\x02\x00\x00\x00" },
		{ 0x12cd0f, 7, "\x83\xc7\x14\x89\x7c\x24\x10" },
		{ 0x12cf27, 11, "\x8b\x06\x85\xc0\x74\x0e\x80\x7c\x24\x12\x00" },
		{ 0x12cf56, 9, "\x83\xc6\x14\x3b\xb3\xc0\x07\x00\x00" },
		{ 0x12d030, 18, "\xd9\xee\x8b\x0f\xd9\x94\x24\x90\x00\x00\x00\xd9\x94\x24\x94\x00\x00\x00" },
		{ 0x12d248, 9, "\x83\xc7\x14\x3b\xbb\xc0\x07\x00\x00" },
		{ 0xaafce, 9, "\x8d\x44\x24\x14\x8d\x77\x04\x50\x8d" },               // for StillThere, as in the shield
		{ 0x1ad57c, 7, "\x8b\x4a\x04\x80\x79\x15\x00" },
		{ 0x1ad588, 3, "\x39\x79\x0c" },
	};
	BYTE *b = (BYTE *)GetModuleHandleW(0); int i;
	if (!Known(code, sizeof(code) / sizeof(code[0]))) { Log("not the mars.exe we know, teleport bubble left alone"); return; }
	b_clear = b + 0x12cced; b_clearSkip = b + 0x12cd0f; b_fade = b + 0x12cf2d; b_fadeSkip = b + 0x12cf56;
	b_move = b + 0x12d03b; b_moveSkip = b + 0x12d248;
	i = PatchCode(b + 0x12cce7, "\xe9", 1, BubbleClear, 6) && PatchCode(b + 0x12cf27, "\xe9", 1, BubbleFade, 6)
		&& PatchCode(b + 0x12d030, "\xe9", 1, BubbleMove, 11);
	Log(i ? "teleport bubble skips ships that are gone" : "COULD NOT CHANGE THE TELEPORT BUBBLE");
}

BOOL WINAPI DllMain(HINSTANCE inst, DWORD why, void *r)
{
	wchar_t p[MAX_PATH]; int n, ok, sharp;
	if (why != DLL_PROCESS_ATTACH) return TRUE;
	DisableThreadLibraryCalls(inst);
	n = (int)GetModuleFileNameW(inst, g_dir, MAX_PATH);
	while (n && g_dir[n - 1] != L'\\') n--;
	g_dir[n] = 0;
	if (n > MAX_PATH - 20) return TRUE;
	lstrcpyW(p, g_dir); lstrcatW(p, L"uiscale.ini");
	g_target = (int)GetPrivateProfileIntW(L"UI", L"Height", 1080, p);
	sharp = (int)GetPrivateProfileIntW(L"UI", L"SharpScaling", 1, p);
	g_smooth = GetPrivateProfileIntW(L"Picture", L"EdgeSmoothing", 1, p) != 0;
	g_occlude = GetPrivateProfileIntW(L"Picture", L"Occlusion", 1, p) != 0;
	g_shadows = GetPrivateProfileIntW(L"Picture", L"SoftShadows", 1, p) != 0;
	g_colors = GetPrivateProfileIntW(L"Picture", L"Colors", 1, p) != 0;
	lstrcpyW(p, g_dir); lstrcatW(p, L"uiscale.log");
	g_log = CreateFileW(p, GENERIC_WRITE, FILE_SHARE_READ, 0, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, 0);
	Log("SOS UI scaling, target height %d", g_target);
	if (sharp) SharpScaling(); else Log("sharp scaling off");
	EmptySlots();
	PathsBehind();
	ReflectShield();
	TeleportBubble();
	Log("edge smoothing %s, softer corners %s, soft shadows %s, colors %s", g_smooth ? "on" : "off", g_occlude ? "on" : "off", g_shadows ? "on" : "off", g_colors ? "on" : "off");
	if (g_target <= 0 && !g_smooth && !g_occlude && !g_shadows && !g_colors) return TRUE;
	ok = HookImport("d3d10.dll", "D3D10CreateDeviceAndSwapChain", h_Create, (void **)&o_Create);
	Log(ok ? "drawing hook on" : "DRAWING HOOK FAILED");
	if (g_target <= 0) return TRUE;
	ok = HookImport("USER32.dll", "RegisterClassExW", h_RegisterClassExW, (void **)&o_RegisterClassExW)
		&& HookImport("USER32.dll", "GetClientRect", h_GetClientRect, (void **)&o_GetClientRect)
		&& HookImport("USER32.dll", "ScreenToClient", h_ScreenToClient, (void **)&o_ScreenToClient);
	Log(ok ? "window hooks on" : "SOME WINDOW HOOKS FAILED");
	return TRUE;
}
