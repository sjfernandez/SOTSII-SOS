// UI scaling helper for Sword of the Stars II.
//
// The engine draws its interface one pixel per pixel, so it shrinks on big screens. This DLL sits
// beside mars.exe under the name of a small sound library that mars.exe loads (X3DAudio1_7.dll)
// and passes the sound calls on to the real one. It tells the engine the window is 1080 pixels
// high, then enlarges every screen sized image and drawing area behind its back. The window and
// the 3D stay at full resolution, mouse positions are converted, and mars.exe is never edited.
//
// uiscale.ini beside the DLL: [UI] Height=1080. 0 turns it off. Delete the DLL to remove it.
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
static ID3D10DeviceVtbl o_dev;
static IDXGISwapChainVtbl o_sc;
static ID3D10Texture2DVtbl o_tex;
static BOOL g_devDone, g_texDone;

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

static void STDMETHODCALLTYPE h_TexGetDesc(ID3D10Texture2D *t, D3D10_TEXTURE2D_DESC *d)
{
	o_tex.GetDesc(t, d);
	if (Scaling() && (int)d->Width == g_rw && (int)d->Height == g_rh && TargetLike(d)) { d->Width = g_vw; d->Height = g_vh; }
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
	o_dev.RSSetViewports(d, g_nvp, g_nvp ? v : 0);
}

static void ApplyScissors(ID3D10Device *d)
{
	D3D10_RECT r[16]; UINT i;
	for (i = 0; i < g_nsc; i++)
	{
		r[i] = g_sc[i];
		if (g_big) { r[i].left = UpX(r[i].left); r[i].top = UpY(r[i].top); r[i].right = UpX(r[i].right); r[i].bottom = UpY(r[i].bottom); }
	}
	o_dev.RSSetScissorRects(d, g_nsc, g_nsc ? r : 0);
}

static void STDMETHODCALLTYPE h_OMSetRenderTargets(ID3D10Device *d, UINT n, ID3D10RenderTargetView *const *rt, ID3D10DepthStencilView *ds)
{
	ID3D10Resource *r = 0; BOOL big;
	o_dev.OMSetRenderTargets(d, n, rt, ds);
	if (n && rt && rt[0]) ID3D10RenderTargetView_GetResource(rt[0], &r);
	else if (ds) ID3D10DepthStencilView_GetResource(ds, &r);
	if (!r) return;
	big = IsBig(r);
	ID3D10Resource_Release(r);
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
	o_dev.ClearState(d);
}

static HRESULT STDMETHODCALLTYPE h_CreateTexture2D(ID3D10Device *d, const D3D10_TEXTURE2D_DESC *c, const D3D10_SUBRESOURCE_DATA *init, ID3D10Texture2D **out)
{
	D3D10_TEXTURE2D_DESC n; HRESULT hr; BOOL big;
	if (!c) return o_dev.CreateTexture2D(d, c, init, out);
	n = *c;
	big = Scaling() && !init && (int)c->Width == g_vw && (int)c->Height == g_vh && TargetLike(c);
	if (big) { n.Width = g_rw; n.Height = g_rh; }
	hr = o_dev.CreateTexture2D(d, &n, init, out);
	if (TargetLike(c)) Log("target %ux%u format %u bind %x usage %u samples %u mips %u%s hr %x", c->Width, c->Height, c->Format, c->BindFlags, c->Usage, c->SampleDesc.Count, c->MipLevels, big ? " ENLARGED" : "", hr);
	if (SUCCEEDED(hr) && out) HookTexture(*out);
	return hr;
}

static HRESULT STDMETHODCALLTYPE h_CreateSamplerState(ID3D10Device *d, const D3D10_SAMPLER_DESC *s, ID3D10SamplerState **out)
{
	if (s) Log("sampler filter %x address %u", s->Filter, s->AddressU);
	return o_dev.CreateSamplerState(d, s, out);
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
	o_dev.CopySubresourceRegion(d, dst, ds, x, y, z, src, ss, b);
}

static HRESULT STDMETHODCALLTYPE h_ScGetDesc(IDXGISwapChain *s, DXGI_SWAP_CHAIN_DESC *d)
{
	HRESULT hr = o_sc.GetDesc(s, d);
	if (SUCCEEDED(hr) && Scaling() && (int)d->BufferDesc.Width == g_rw && (int)d->BufferDesc.Height == g_rh) { d->BufferDesc.Width = g_vw; d->BufferDesc.Height = g_vh; }
	return hr;
}
static HRESULT STDMETHODCALLTYPE h_ResizeBuffers(IDXGISwapChain *s, UINT n, UINT w, UINT h, DXGI_FORMAT f, UINT fl)
{
	HRESULT hr; UINT rw = w, rh = h;
	if (Scaling() && (int)w == g_vw && (int)h == g_vh) { rw = g_rw; rh = g_rh; }
	hr = o_sc.ResizeBuffers(s, n, rw, rh, f, fl);
	Log("screen buffer asked %ux%u, made %ux%u, hr %x", w, h, rw, rh, hr);
	return hr;
}
static HRESULT STDMETHODCALLTYPE h_ResizeTarget(IDXGISwapChain *s, const DXGI_MODE_DESC *m)
{
	DXGI_MODE_DESC n;
	if (!m) return o_sc.ResizeTarget(s, m);
	n = *m;
	if (Scaling() && (int)n.Width == g_vw && (int)n.Height == g_vh) { n.Width = g_rw; n.Height = g_rh; }
	return o_sc.ResizeTarget(s, &n);
}

typedef HRESULT (WINAPI *CreateFn)(IDXGIAdapter *, D3D10_DRIVER_TYPE, HMODULE, UINT, UINT, DXGI_SWAP_CHAIN_DESC *, IDXGISwapChain **, ID3D10Device **);
static CreateFn o_Create;
static HRESULT WINAPI h_Create(IDXGIAdapter *a, D3D10_DRIVER_TYPE t, HMODULE sw, UINT fl, UINT ver, DXGI_SWAP_CHAIN_DESC *d, IDXGISwapChain **sc, ID3D10Device **dev)
{
	DXGI_SWAP_CHAIN_DESC n; HRESULT hr; ID3D10DeviceVtbl *v; IDXGISwapChainVtbl *c; BOOL ok = TRUE;
	if (!d || !sc || !dev || !Scaling()) { Log("nothing to scale"); return o_Create(a, t, sw, fl, ver, d, sc, dev); }
	n = *d;
	if ((int)n.BufferDesc.Width == g_vw && (int)n.BufferDesc.Height == g_vh) { n.BufferDesc.Width = g_rw; n.BufferDesc.Height = g_rh; }
	hr = o_Create(a, t, sw, fl, ver, &n, sc, dev);
	Log("device driver %u windowed %u samples %u made %ux%u hr %x", t, n.Windowed, n.SampleDesc.Count, n.BufferDesc.Width, n.BufferDesc.Height, hr);
	if (FAILED(hr) || !*dev || !*sc || g_devDone) return hr;
	g_devDone = TRUE;
	v = (*dev)->lpVtbl; c = (*sc)->lpVtbl; o_dev = *v; o_sc = *c;
#define H(T, F, N) ok &= Patch((void **)&T->F, N)
	H(v, OMSetRenderTargets, h_OMSetRenderTargets); H(v, RSSetViewports, h_RSSetViewports); H(v, RSSetScissorRects, h_RSSetScissorRects);
	H(v, RSGetViewports, h_RSGetViewports); H(v, RSGetScissorRects, h_RSGetScissorRects); H(v, ClearState, h_ClearState);
	H(v, CreateTexture2D, h_CreateTexture2D); H(v, CopySubresourceRegion, h_CopySubresourceRegion); H(v, CreateSamplerState, h_CreateSamplerState);
	H(c, GetDesc, h_ScGetDesc); H(c, ResizeBuffers, h_ResizeBuffers); H(c, ResizeTarget, h_ResizeTarget);
	Log(ok ? "drawing hooks on" : "SOME DRAWING HOOKS FAILED");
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

BOOL WINAPI DllMain(HINSTANCE inst, DWORD why, void *r)
{
	wchar_t p[MAX_PATH]; int n, ok;
	if (why != DLL_PROCESS_ATTACH) return TRUE;
	DisableThreadLibraryCalls(inst);
	n = (int)GetModuleFileNameW(inst, g_dir, MAX_PATH);
	while (n && g_dir[n - 1] != L'\\') n--;
	g_dir[n] = 0;
	if (n > MAX_PATH - 20) return TRUE;
	lstrcpyW(p, g_dir); lstrcatW(p, L"uiscale.ini");
	g_target = (int)GetPrivateProfileIntW(L"UI", L"Height", 1080, p);
	lstrcpyW(p, g_dir); lstrcatW(p, L"uiscale.log");
	g_log = CreateFileW(p, GENERIC_WRITE, FILE_SHARE_READ, 0, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, 0);
	Log("UI scaling test, target height %d", g_target);
	if (g_target <= 0) return TRUE;
	ok = HookImport("USER32.dll", "RegisterClassExW", h_RegisterClassExW, (void **)&o_RegisterClassExW)
		&& HookImport("USER32.dll", "GetClientRect", h_GetClientRect, (void **)&o_GetClientRect)
		&& HookImport("USER32.dll", "ScreenToClient", h_ScreenToClient, (void **)&o_ScreenToClient)
		&& HookImport("d3d10.dll", "D3D10CreateDeviceAndSwapChain", h_Create, (void **)&o_Create);
	Log(ok ? "window hooks on" : "SOME WINDOW HOOKS FAILED");
	return TRUE;
}
