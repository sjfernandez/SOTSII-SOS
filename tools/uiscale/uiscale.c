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
// Last, it gives empty station slots on the star map a picture of their own (see EmptySlots)
// and keeps fleet paths and node lines behind the icons and name plates (see PathsBehind).
//
// uiscale.ini beside the DLL: [UI] Height=1080 and SharpScaling=1. 0 turns either off. Delete the DLL
// to remove it.
#define COBJMACROS
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <d3d10.h>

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
	g_nvp = g_nsc = 0; g_big = FALSE;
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
	lstrcpyW(p, g_dir); lstrcatW(p, L"uiscale.log");
	g_log = CreateFileW(p, GENERIC_WRITE, FILE_SHARE_READ, 0, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, 0);
	Log("SOS UI scaling, target height %d", g_target);
	if (sharp) SharpScaling(); else Log("sharp scaling off");
	EmptySlots();
	PathsBehind();
	if (g_target <= 0) return TRUE;
	ok = HookImport("USER32.dll", "RegisterClassExW", h_RegisterClassExW, (void **)&o_RegisterClassExW)
		&& HookImport("USER32.dll", "GetClientRect", h_GetClientRect, (void **)&o_GetClientRect)
		&& HookImport("USER32.dll", "ScreenToClient", h_ScreenToClient, (void **)&o_ScreenToClient)
		&& HookImport("d3d10.dll", "D3D10CreateDeviceAndSwapChain", h_Create, (void **)&o_Create);
	Log(ok ? "window hooks on" : "SOME WINDOW HOOKS FAILED");
	return TRUE;
}
