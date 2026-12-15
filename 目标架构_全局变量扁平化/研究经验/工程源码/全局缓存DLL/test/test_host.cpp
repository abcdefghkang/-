// Freestanding 32-bit test host for x86\AppCacheDll.dll (no CRT: /NODEFAULTLIB).
// Run from the project folder:  test\test_host.exe
// Reads C:\temp\prod.accdb and C:\temp\appcache_test.ini, writes test\result.txt.

typedef unsigned long DWORD;
typedef unsigned int UINT;
typedef int BOOL;
typedef void* HANDLE;
typedef void* HMODULE;
typedef const char* LPCSTR;
typedef char* LPSTR;
typedef const unsigned short* LPCWSTR;
typedef unsigned short* LPWSTR;
typedef unsigned long SIZE_T;
typedef unsigned short SQLWCHAR;

#define WINAPI __stdcall
#define DLLIMPORT __declspec(dllimport)
#define CP_ACP 0
#define INVALID_HANDLE_VALUE ((HANDLE)(long)-1)
#define GENERIC_WRITE 0x40000000UL
#define CREATE_ALWAYS 2
#define FILE_ATTRIBUTE_NORMAL 0x80

extern "C" {
DLLIMPORT HMODULE WINAPI LoadLibraryA(LPCSTR);
DLLIMPORT void* WINAPI GetProcAddress(HMODULE, LPCSTR);
DLLIMPORT HANDLE WINAPI CreateFileA(LPCSTR, DWORD, DWORD, void*, DWORD, DWORD, HANDLE);
DLLIMPORT BOOL WINAPI WriteFile(HANDLE, const void*, DWORD, DWORD*, void*);
DLLIMPORT BOOL WINAPI CloseHandle(HANDLE);
DLLIMPORT int WINAPI WideCharToMultiByte(UINT, DWORD, LPCWSTR, int, LPSTR, int, LPCSTR, BOOL*);
DLLIMPORT void WINAPI ExitProcess(UINT);
}

extern "C" void* __cdecl memcpy(void* d, const void* s, unsigned int n)
{
    unsigned char* dd = (unsigned char*)d; const unsigned char* ss = (const unsigned char*)s;
    while (n--) *dd++ = *ss++;
    return d;
}
extern "C" void* __cdecl memset(void* d, int c, unsigned int n)
{
    unsigned char* dd = (unsigned char*)d;
    while (n--) *dd++ = (unsigned char)c;
    return d;
}
extern "C" void* __cdecl memmove(void* d, const void* s, unsigned int n)
{
    unsigned char* dd = (unsigned char*)d; const unsigned char* ss = (const unsigned char*)s;
    if (dd < ss) { while (n--) *dd++ = *ss++; }
    else { dd += n; ss += n; while (n--) *--dd = *--ss; }
    return d;
}
extern "C" int _fltused = 0;

typedef int (__stdcall *InitFn)(const char*, const char*);
typedef void (__stdcall *FreeFn)(void);
typedef const char* (__stdcall *LastErrFn)(void);
typedef int (__stdcall *CountFn)(void);
typedef const char* (__stdcall *TableNameFn)(int);
typedef const char* (__stdcall *GetIniFn)(const char*, const char*);
typedef const char* (__stdcall *GetTableFn)(const char*, int*, int*);

static char g_log[131072];
static int g_len = 0;

static void log_str(const char* s)
{
    if (!s) return;
    while (*s && g_len < (int)sizeof(g_log) - 2) g_log[g_len++] = *s++;
    g_log[g_len] = 0;
}
static void log_int(int v)
{
    char tmp[16]; int n = 0; unsigned int u;
    if (v < 0) { log_str("-"); u = (unsigned int)(-v); } else u = (unsigned int)v;
    if (u == 0) { log_str("0"); return; }
    while (u > 0) { tmp[n++] = (char)('0' + (u % 10)); u /= 10; }
    while (n > 0) { char c[2]; c[0] = tmp[--n]; c[1] = 0; log_str(c); }
}

static int g_fail = 0;
static void check(int ok, const char* name)
{
    log_str(ok ? "PASS " : "FAIL ");
    log_str(name);
    log_str("\n");
    if (!ok) g_fail++;
}

static int slen(const char* s) { int n = 0; while (s && s[n]) ++n; return n; }
static int memcmp_tmp(const char* a, const char* b)
{
    while (*a && *a == *b) { ++a; ++b; }
    return (int)(unsigned char)*a - (int)(unsigned char)*b;
}
static int seq(const char* a, const char* b) { return a && b && slen(a) == slen(b) && memcmp_tmp(a, b) == 0; }

static char* gbk(const wchar_t* w)
{
    // 4 rotating static buffers, enough for the few calls per check
    static char bufs[4][256];
    static int idx = 0;
    char* out = bufs[idx++ & 3];
    int n = WideCharToMultiByte(CP_ACP, 0, (LPCWSTR)w, -1, out, 250, 0, 0);
    if (n <= 0) out[0] = 0;
    out[n > 0 ? n - 1 : 0] = 0;
    return out;
}

static int count_char(const char* s, char ch)
{
    int n = 0;
    while (s && *s) { if (*s == ch) ++n; ++s; }
    return n;
}

extern "C" void __cdecl Entry(void)
{
    HMODULE h = LoadLibraryA("x86\\AppCacheDll.dll");
    if (!h) { log_str("FAIL LoadLibrary x86\\AppCacheDll.dll\n"); goto write_out; }

    InitFn pInit = (InitFn)GetProcAddress(h, "appcache_init");
    FreeFn pFree = (FreeFn)GetProcAddress(h, "appcache_free");
    LastErrFn pLastErr = (LastErrFn)GetProcAddress(h, "appcache_last_error");
    CountFn pIniCount = (CountFn)GetProcAddress(h, "appcache_ini_count");
    CountFn pTableCount = (CountFn)GetProcAddress(h, "appcache_table_count");
    TableNameFn pTableName = (TableNameFn)GetProcAddress(h, "appcache_table_name");
    GetIniFn pGetIni = (GetIniFn)GetProcAddress(h, "appcache_get_ini");
    GetTableFn pGetTable = (GetTableFn)GetProcAddress(h, "appcache_get_table_text");
    check(pInit && pFree && pLastErr && pIniCount && pTableCount && pTableName && pGetIni && pGetTable,
          "exports resolved by undecorated names");
    if (g_fail) goto write_out;

    int rc = pInit("C:\\temp\\appcache_test.ini", "C:\\temp\\prod.accdb");
    if (rc != 0) {
        log_str("FAIL init rc="); log_int(rc); log_str(" err="); log_str(pLastErr()); log_str("\n");
        g_fail++;
        goto write_out;
    }
    log_str("PASS init rc=0\n");
    check(pIniCount() == 39, "ini_count == 39");
    check(pTableCount() == 28, "table_count == 28");
    log_str("INI_COUNT "); log_int(pIniCount()); log_str(" TABLE_COUNT "); log_int(pTableCount()); log_str("\n");

    const char* v = pGetIni(gbk(L"\u7cfb\u7edf\u4fe1\u606f"), gbk(L"\u66f4\u65b0\u65e5\u671f"));
    check(seq(v, "2021.11.16"), "ini [sysinfo][update-date] == 2021.11.16");
    v = pGetIni("The PC", gbk(L"\u5bbf\u4e3b\u673aIP"));
    check(seq(v, "192.168.0.200"), "ini [The PC][host-ip] == 192.168.0.200");
    v = pGetIni("The PXI", "System Tag");
    check(seq(v, "3"), "ini [The PXI]System Tag == 3");
    v = pGetIni("NoSuchSection", "NoSuchKey");
    check(v && v[0] == 0, "missing ini key -> empty");

    int rows = 0, cols = 0;
    const char* t1 = pGetTable(gbk(L"01_\u7528\u6237\u7ba1\u7406"), &rows, &cols);
    check(rows == 2 && cols == 6, "table 01_user-admin 2 x 6");
    check(count_char(t1, '\t') == rows * (cols - 1) && count_char(t1, '\n') == rows - 1, "table 01_user-admin TSV shape");

    rows = 0; cols = 0;
    const char* t2 = pGetTable(gbk(L"00 \u4fe1\u53f7\u603b\u8868"), &rows, &cols);
    check(rows == 140 && cols == 14, "table 00_signal-all 140 x 14");
    if (rows == 140 && cols == 14) {
        check(count_char(t2, '\t') == 140 * 13, "00_signal-all tab count");
        check(count_char(t2, '\n') == 139, "00_signal-all newline count");
        log_str("FIRST_ROW ");
        for (int i = 0; i < 120 && t2[i] && t2[i] != '\n'; ++i) { char c[2]; c[0] = t2[i]; c[1] = 0; log_str(c); }
        log_str("\n");
    }

    rows = 0; cols = 0;
    pGetTable(gbk(L"\u677f\u5361\u7c7b\u522b"), &rows, &cols);
    check(rows == 6 && cols == 3, "table board-kind 6 x 3");

    rows = 0; cols = 0;
    pGetTable("NoSuchTable", &rows, &cols);
    check(rows == -1, "missing table -> rows == -1");

    log_str("TABLE_NAMES");
    for (int i = 0; i < pTableCount(); ++i) { log_str(" ["); log_str(pTableName(i)); log_str("]"); }
    log_str("\n");

    pFree();
    check(pTableCount() == 0 && pIniCount() == 0, "free clears cache");

write_out:
    log_str(g_fail ? "RESULT FAILED " : "RESULT ALLPASS ");
    log_int(g_fail);
    log_str("\n");
    {
        HANDLE f = CreateFileA("test\\result.txt", GENERIC_WRITE, 0, 0, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, 0);
        if (f != INVALID_HANDLE_VALUE) {
            DWORD wr = 0;
            WriteFile(f, g_log, (DWORD)g_len, &wr, 0);
            CloseHandle(f);
        }
    }
    ExitProcess((UINT)(g_fail ? 1 : 0));
}
