// AppCacheDll.cpp - freestanding 32-bit (x86) native cache DLL for LabVIEW 2018.
// Built with the bare VC10 compiler and /NODEFAULTLIB (this machine has no CRT
// headers/libs for VC10): only kernel32 + odbc32 are imported.
//
// Strings are system ANSI bytes (GBK on Chinese Windows), matching LabVIEW
// legacy strings.  Exports are stdcall and mapped to undecorated names in
// src/AppCacheDll.def.

// ---------------------------------------------------------------------------
// minimal Windows / ODBC declarations (no headers)

typedef unsigned char      BYTE;
typedef unsigned short     WORD;
typedef unsigned long      DWORD;
typedef long               LONG;
typedef int                INT;
typedef unsigned int       UINT;
typedef void*              HANDLE;
typedef void*              HINSTANCE;
typedef void*              LPVOID;
typedef const void*        LPCVOID;
typedef const char*        LPCSTR;
typedef char*              LPSTR;
typedef const unsigned short* LPCWSTR;
typedef unsigned short*    LPWSTR;
typedef int                BOOL;
typedef unsigned long      SIZE_T;
typedef unsigned short     SQLWCHAR;
typedef signed short       SQLSMALLINT;
typedef unsigned short     SQLUSMALLINT;
typedef long               SQLINTEGER;
typedef long               SQLLEN;
typedef short              SQLRETURN;
typedef void*              SQLHANDLE;
typedef SQLHANDLE          SQLHENV;
typedef SQLHANDLE          SQLHDBC;
typedef SQLHANDLE          SQLHSTMT;

#define WINAPI   __stdcall
#define DLLIMPORT __declspec(dllimport)

extern "C" {
DLLIMPORT HANDLE WINAPI GetProcessHeap(void);
DLLIMPORT LPVOID WINAPI HeapAlloc(HANDLE, DWORD, SIZE_T);
DLLIMPORT LPVOID WINAPI HeapReAlloc(HANDLE, DWORD, LPVOID, SIZE_T);
DLLIMPORT BOOL   WINAPI HeapFree(HANDLE, DWORD, LPVOID);

DLLIMPORT HANDLE WINAPI CreateFileA(LPCSTR, DWORD, DWORD, LPVOID, DWORD, DWORD, HANDLE);
DLLIMPORT DWORD  WINAPI GetFileSize(HANDLE, DWORD*);
DLLIMPORT BOOL   WINAPI ReadFile(HANDLE, LPVOID, DWORD, DWORD*, LPVOID);
DLLIMPORT BOOL   WINAPI CloseHandle(HANDLE);

DLLIMPORT int WINAPI MultiByteToWideChar(UINT, DWORD, LPCSTR, int, LPWSTR, int);
DLLIMPORT int WINAPI WideCharToMultiByte(UINT, DWORD, LPCWSTR, int, LPSTR, int, LPCSTR, BOOL*);

#define CP_ACP 0
#define INVALID_HANDLE_VALUE ((HANDLE)(LONG)-1)
#define GENERIC_READ 0x80000000UL
#define FILE_SHARE_READ 1
#define FILE_SHARE_WRITE 2
#define OPEN_EXISTING 3
#define FILE_ATTRIBUTE_NORMAL 0x80

// ODBC
DLLIMPORT SQLRETURN WINAPI SQLAllocHandle(SQLSMALLINT, SQLHANDLE, SQLHANDLE*);
DLLIMPORT SQLRETURN WINAPI SQLSetEnvAttr(SQLHENV, SQLINTEGER, LPVOID, SQLINTEGER);
DLLIMPORT SQLRETURN WINAPI SQLFreeHandle(SQLSMALLINT, SQLHANDLE);
DLLIMPORT SQLRETURN WINAPI SQLDriverConnectW(SQLHDBC, LPVOID, SQLWCHAR*, SQLSMALLINT, SQLWCHAR*, SQLSMALLINT, SQLSMALLINT*, SQLUSMALLINT);
DLLIMPORT SQLRETURN WINAPI SQLExecDirectW(SQLHSTMT, SQLWCHAR*, SQLINTEGER);
DLLIMPORT SQLRETURN WINAPI SQLFetch(SQLHSTMT);
DLLIMPORT SQLRETURN WINAPI SQLGetData(SQLHSTMT, SQLUSMALLINT, SQLSMALLINT, LPVOID, SQLLEN, SQLLEN*);
DLLIMPORT SQLRETURN WINAPI SQLNumResultCols(SQLHSTMT, SQLSMALLINT*);
DLLIMPORT SQLRETURN WINAPI SQLTablesW(SQLHSTMT, SQLWCHAR*, SQLSMALLINT, SQLWCHAR*, SQLSMALLINT, SQLWCHAR*, SQLSMALLINT, SQLWCHAR*, SQLSMALLINT);
DLLIMPORT SQLRETURN WINAPI SQLFreeStmt(SQLHSTMT, SQLUSMALLINT);
DLLIMPORT SQLRETURN WINAPI SQLDisconnect(SQLHDBC);
DLLIMPORT SQLRETURN WINAPI SQLGetDiagRecW(SQLSMALLINT, SQLHANDLE, SQLSMALLINT, SQLWCHAR*, SQLINTEGER*, SQLWCHAR*, SQLSMALLINT, SQLSMALLINT*);
}

#define SQL_HANDLE_ENV 1
#define SQL_HANDLE_DBC 2
#define SQL_HANDLE_STMT 3
#define SQL_ATTR_ODBC_VERSION 200
#define SQL_OV_ODBC3 3
#define SQL_NTS (-3)
#define SQL_SUCCESS 0
#define SQL_SUCCESS_WITH_INFO 1
#define SQL_NO_DATA 100
#define SQL_NULL_DATA (-1)
#define SQL_C_WCHAR (-8)
#define SQL_DRIVER_NOPROMPT 0
#define SQL_CLOSE 0
#define SQL_NULL_HANDLE 0

#define SQL_SUCCEEDED(rc) (((rc) == SQL_SUCCESS) || ((rc) == SQL_SUCCESS_WITH_INFO))

// ---------------------------------------------------------------------------
// compiler support (no CRT)

extern "C" void* __cdecl memcpy(void* d, const void* s, unsigned int n)
{
    unsigned char* dd = (unsigned char*)d;
    const unsigned char* ss = (const unsigned char*)s;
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
    unsigned char* dd = (unsigned char*)d;
    const unsigned char* ss = (const unsigned char*)s;
    if (dd < ss) { while (n--) *dd++ = *ss++; }
    else { dd += n; ss += n; while (n--) *--dd = *--ss; }
    return d;
}

extern "C" int _fltused = 0;

static void zmemset(void* d, int c, unsigned int n)
{
    unsigned char* dd = (unsigned char*)d;
    while (n--) *dd++ = (unsigned char)c;
}

// ---------------------------------------------------------------------------
// heap helpers

static HANDLE g_heap = 0;

static void* xalloc(SIZE_T n)
{
    if (!g_heap) g_heap = GetProcessHeap();
    return HeapAlloc(g_heap, 0, n ? n : 1);
}

static void* xrealloc(void* p, SIZE_T n)
{
    if (!g_heap) g_heap = GetProcessHeap();
    if (!p) return HeapAlloc(g_heap, 0, n ? n : 1);
    return HeapReAlloc(g_heap, 0, p, n ? n : 1);
}

static void xfree(void* p)
{
    if (p && g_heap) HeapFree(g_heap, 0, p);
}

// ---------------------------------------------------------------------------
// string helpers

static int slen(const char* s)
{
    int n = 0;
    if (!s) return 0;
    while (s[n]) ++n;
    return n;
}

static char* sdup_n(const char* s, int n)
{
    if (n < 0) n = 0;
    char* p = (char*)xalloc((SIZE_T)n + 1);
    if (!p) return 0;
    for (int i = 0; i < n; ++i) p[i] = s[i];
    p[n] = 0;
    return p;
}

static char* sdup(const char* s)
{
    return sdup_n(s, slen(s));
}

static int seq(const char* a, const char* b)
{
    if (!a || !b) return 1;
    while (*a && *a == *b) { ++a; ++b; }
    return (int)(unsigned char)*a - (int)(unsigned char)*b;
}

static int wlen(const SQLWCHAR* w)
{
    int n = 0;
    while (w && w[n]) ++n;
    return n;
}

static char* wide_to_ansi_n(const SQLWCHAR* w, int wn)
{
    if (!w || wn <= 0) return sdup("");
    int n = WideCharToMultiByte(CP_ACP, 0, (LPCWSTR)w, wn, 0, 0, 0, 0);
    if (n <= 0) return sdup("");
    char* out = (char*)xalloc((SIZE_T)n + 1);
    if (!out) return 0;
    WideCharToMultiByte(CP_ACP, 0, (LPCWSTR)w, wn, out, n, 0, 0);
    out[n] = 0;
    return out;
}

static SQLWCHAR* ansi_to_wide_n(const char* s, int sn)
{
    int n = (s && sn > 0) ? MultiByteToWideChar(CP_ACP, 0, s, sn, 0, 0) : 0;
    SQLWCHAR* out = (SQLWCHAR*)xalloc(((SIZE_T)n + 1) * sizeof(SQLWCHAR));
    if (!out) return 0;
    if (n > 0) MultiByteToWideChar(CP_ACP, 0, s, sn, (LPWSTR)out, n);
    out[n] = 0;
    return out;
}

static int wstarts(const SQLWCHAR* s, const wchar_t* prefix)
{
    int i = 0;
    while (prefix[i]) {
        if (!s || s[i] != (SQLWCHAR)prefix[i]) return 0;
        ++i;
    }
    return 1;
}

static int wcmp(const SQLWCHAR* a, const SQLWCHAR* b)
{
    while (*a && *a == *b) { ++a; ++b; }
    return (int)*a - (int)*b;
}

// ---------------------------------------------------------------------------
// string builder (ANSI)

struct SB {
    char* buf;
    int len;
    int cap;
    void init();
    void clear();
    void grow(int need);
    void add(const char* s, int n);
    void add(const char* s);
    void addc(char c);
    void addint(int v);
    void set(const char* s);
};

void SB::init() { buf = 0; len = 0; cap = 0; }

void SB::clear()
{
    len = 0;
    if (buf) buf[0] = 0;
}

void SB::grow(int need)
{
    if (len + need + 1 <= cap) return;
    int nc = cap ? cap * 2 : 64;
    while (nc < len + need + 1) nc *= 2;
    char* nb = (char*)xrealloc(buf, (SIZE_T)nc);
    if (!nb) return;
    buf = nb;
    cap = nc;
}

void SB::add(const char* s, int n)
{
    if (!s || n <= 0) return;
    grow(n);
    if (!buf) return;
    for (int i = 0; i < n; ++i) buf[len + i] = s[i];
    len += n;
    buf[len] = 0;
}

void SB::add(const char* s) { add(s, slen(s)); }

void SB::addc(char c)
{
    grow(1);
    if (!buf) return;
    buf[len++] = c;
    buf[len] = 0;
}

void SB::addint(int v)
{
    char tmp[16];
    int n = 0;
    unsigned int u;
    if (v < 0) { addc('-'); u = (unsigned int)(-v); } else u = (unsigned int)v;
    if (u == 0) { addc('0'); return; }
    while (u > 0) { tmp[n++] = (char)('0' + (u % 10)); u /= 10; }
    while (n > 0) addc(tmp[--n]);
}

void SB::set(const char* s)
{
    clear();
    add(s);
}

// ---------------------------------------------------------------------------
// wide string builder (for ODBC wide columns)

struct WSB {
    SQLWCHAR* buf;
    int len;
    int cap;
    void init() { buf = 0; len = 0; cap = 0; }
    void clear() { len = 0; }
    void add(const SQLWCHAR* s, int n)
    {
        if (!s || n <= 0) return;
        if (len + n + 2 > cap) {
            int nc = cap ? cap * 2 : 128;
            while (nc < len + n + 2) nc *= 2;
            SQLWCHAR* nb = (SQLWCHAR*)xrealloc(buf, (SIZE_T)nc * sizeof(SQLWCHAR));
            if (!nb) return;
            buf = nb;
            cap = nc;
        }
        for (int i = 0; i < n; ++i) buf[len + i] = s[i];
        len += n;
        buf[len] = 0;
    }
};

// ---------------------------------------------------------------------------
// cache storage

struct IniEntry {
    char* section;
    char* key;
    char* value;
};

struct Table {
    char* name;
    int rows;
    int cols;
    int cell_count;
    int cell_cap;
    char** cells;
};

static IniEntry* g_ini = 0;
static int g_ini_count = 0;
static int g_ini_cap = 0;

static Table* g_tables = 0;
static int g_table_count = 0;
static int g_table_cap = 0;

static SB g_err;
static SB g_ret;
static SB g_text;
static int g_sb_ready = 0;
static const char kEmpty[] = "";

static void ensure_sb()
{
    if (!g_sb_ready) {
        g_sb_ready = 1;
        g_err.init();
        g_ret.init();
        g_text.init();
    }
}

static void clear_cache()
{
    for (int i = 0; i < g_ini_count; ++i) {
        xfree(g_ini[i].section);
        xfree(g_ini[i].key);
        xfree(g_ini[i].value);
    }
    g_ini_count = 0;
    for (int i = 0; i < g_table_count; ++i) {
        Table& t = g_tables[i];
        xfree(t.name);
        for (int c = 0; c < t.cell_count; ++c) xfree(t.cells[c]);
        xfree(t.cells);
    }
    g_table_count = 0;
    g_err.clear();
    g_ret.clear();
    g_text.clear();
}

static void push_ini(const char* section, int sn, const char* key, int kn, const char* value, int vn)
{
    if (g_ini_count == g_ini_cap) {
        int nc = g_ini_cap ? g_ini_cap * 2 : 64;
        IniEntry* np = (IniEntry*)xrealloc(g_ini, (SIZE_T)nc * sizeof(IniEntry));
        if (!np) return;
        g_ini = np;
        g_ini_cap = nc;
    }
    IniEntry& e = g_ini[g_ini_count++];
    e.section = sdup_n(section, sn);
    e.key = sdup_n(key, kn);
    e.value = sdup_n(value, vn);
}

static Table* push_table(const char* name)
{
    if (g_table_count == g_table_cap) {
        int nc = g_table_cap ? g_table_cap * 2 : 16;
        Table* np = (Table*)xrealloc(g_tables, (SIZE_T)nc * sizeof(Table));
        if (!np) return 0;
        g_tables = np;
        g_table_cap = nc;
    }
    Table* t = &g_tables[g_table_count++];
    t->name = sdup(name);
    t->rows = 0;
    t->cols = 0;
    t->cell_count = 0;
    t->cell_cap = 0;
    t->cells = 0;
    return t;
}

static void push_cell(Table* t, char* cell)
{
    if (t->cell_count == t->cell_cap) {
        int nc = t->cell_cap ? t->cell_cap * 2 : 64;
        char** np = (char**)xrealloc(t->cells, (SIZE_T)nc * sizeof(char*));
        if (!np) { xfree(cell); return; }
        t->cells = np;
        t->cell_cap = nc;
    }
    t->cells[t->cell_count++] = cell;
}

static int is_trim(char c) { return c == ' ' || c == '\t' || c == '\r' || c == '\n'; }

// ---------------------------------------------------------------------------
// INI loader

static int load_ini(const char* path)
{
    HANDLE h = CreateFileA(path, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, 0, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, 0);
    if (h == INVALID_HANDLE_VALUE) {
        g_err.set("cannot open INI file: ");
        g_err.add(path);
        return -2;
    }
    DWORD size = GetFileSize(h, 0);
    if (size == 0xFFFFFFFFUL) { CloseHandle(h); g_err.set("cannot get INI size"); return -2; }
    char* data = (char*)xalloc((SIZE_T)size + 1);
    if (!data) { CloseHandle(h); g_err.set("out of memory"); return -2; }
    DWORD got = 0;
    if (!ReadFile(h, data, size, &got, 0)) { CloseHandle(h); xfree(data); g_err.set("cannot read INI file"); return -2; }
    CloseHandle(h);
    data[got] = 0;
    int n = (int)got;

    if (n >= 2 && (unsigned char)data[0] == 0xFF && (unsigned char)data[1] == 0xFE) {
        char* conv = wide_to_ansi_n((const SQLWCHAR*)(data + 2), (n - 2) / 2);
        xfree(data);
        if (!conv) { g_err.set("out of memory"); return -2; }
        data = conv;
        n = slen(data);
    } else if (n >= 3 && (unsigned char)data[0] == 0xEF && (unsigned char)data[1] == 0xBB && (unsigned char)data[2] == 0xBF) {
        memmove(data, data + 3, (unsigned int)(n - 3));
        n -= 3;
        data[n] = 0;
    }

    char* section = sdup("");
    int section_len = 0;
    int pos = 0;
    while (pos < n) {
        int q = pos;
        while (q < n && data[q] != '\n') ++q;
        int end = q;
        if (end > pos && data[end - 1] == '\r') --end;
        int i = pos;
        while (i < end && (data[i] == ' ' || data[i] == '\t')) ++i;
        if (i < end && data[i] != ';' && data[i] != '#') {
            if (data[i] == '[') {
                int rb = i + 1;
                while (rb < end && data[rb] != ']') ++rb;
                if (rb < end) {
                    int a = i + 1, b = rb;
                    while (a < b && is_trim(data[a])) ++a;
                    while (b > a && is_trim(data[b - 1])) --b;
                    xfree(section);
                    section = sdup_n(data + a, b - a);
                    section_len = b - a;
                }
            } else {
                int eq = i;
                while (eq < end && data[eq] != '=') ++eq;
                if (eq < end) {
                    int ka = i, kb = eq;
                    while (kb > ka && is_trim(data[kb - 1])) --kb;
                    int va = eq + 1, vb = end;
                    while (va < vb && is_trim(data[va])) ++va;
                    while (vb > va && is_trim(data[vb - 1])) --vb;
                    if (vb - va >= 2 && data[va] == '"' && data[vb - 1] == '"') { ++va; --vb; }
                    if (kb > ka) push_ini(section, section_len, data + ka, kb - ka, data + va, vb - va);
                }
            }
        }
        pos = (q < n) ? q + 1 : n;
    }
    xfree(section);
    xfree(data);
    if (g_ini_count == 0) { g_err.set("INI has no entries"); return -2; }
    return 0;
}

// ---------------------------------------------------------------------------
// ODBC helpers

static void err_add_odbc(const char* stage, const char* table, SQLSMALLINT type, SQLHANDLE handle)
{
    g_err.set(stage);
    if (table && table[0]) { g_err.add(" ["); g_err.add(table); g_err.add("]"); }
    SQLWCHAR state[8];
    SQLWCHAR msg[512];
    SQLINTEGER native = 0;
    SQLSMALLINT mlen = 0;
    zmemset(state, 0, sizeof(state));
    zmemset(msg, 0, sizeof(msg));
    SQLRETURN r = SQLGetDiagRecW(type, handle, 1, state, &native, msg, 512, &mlen);
    if (SQL_SUCCEEDED(r)) {
        char* st = wide_to_ansi_n(state, wlen(state));
        char* mt = wide_to_ansi_n(msg, (int)mlen);
        g_err.add(" ODBC ");
        if (st) { g_err.add(st); xfree(st); }
        g_err.add(" code=");
        g_err.addint((int)native);
        g_err.add(" ");
        if (mt) { g_err.add(mt); xfree(mt); }
    }
}

static SQLWCHAR* wcat3(const wchar_t* a, const SQLWCHAR* b, const wchar_t* c)
{
    int an = 0, bn = wlen(b), cn = 0;
    while (a[an]) ++an;
    while (c[cn]) ++cn;
    SQLWCHAR* out = (SQLWCHAR*)xalloc((SIZE_T)(an + bn + cn + 1) * sizeof(SQLWCHAR));
    if (!out) return 0;
    int p = 0;
    for (int i = 0; i < an; ++i) out[p++] = (SQLWCHAR)a[i];
    for (int i = 0; i < bn; ++i) out[p++] = b[i];
    for (int i = 0; i < cn; ++i) out[p++] = (SQLWCHAR)c[i];
    out[p] = 0;
    return out;
}

// read one cell as wide text (in chunks), sanitise tab/CR/LF, return ANSI string
static char* read_cell(SQLHSTMT hstmt, SQLUSMALLINT col, int* ok)
{
    *ok = 1;
    WSB cell;
    cell.init();
    SQLWCHAR buf[256];
    for (;;) {
        SQLLEN ind = 0;
        SQLRETURN r = SQLGetData(hstmt, col, SQL_C_WCHAR, (LPVOID)buf, (SQLLEN)sizeof(buf), &ind);
        if (r == SQL_NO_DATA) break;
        if (!SQL_SUCCEEDED(r)) { *ok = 0; break; }
        if (ind == SQL_NULL_DATA) break;
        int maxw = (int)(sizeof(buf) / sizeof(SQLWCHAR)) - 1;
        int n = 0;
        while (n < maxw && buf[n]) ++n;
        cell.add(buf, n);
        if (r == SQL_SUCCESS) break;
    }
    if (!*ok) { xfree(cell.buf); return sdup(""); }
    for (int i = 0; i < cell.len; ++i) {
        SQLWCHAR ch = cell.buf[i];
        if (ch == (SQLWCHAR)'\t' || ch == (SQLWCHAR)'\r' || ch == (SQLWCHAR)'\n') cell.buf[i] = (SQLWCHAR)' ';
    }
    char* out = wide_to_ansi_n(cell.buf, cell.len);
    xfree(cell.buf);
    return out ? out : sdup("");
}

struct NameList {
    SQLWCHAR** items;
    int count;
    int cap;
};

static SQLWCHAR* sdup_wide(const SQLWCHAR* s, int n);

static void names_push(NameList* nl, const SQLWCHAR* n)
{
    if (nl->count == nl->cap) {
        int nc = nl->cap ? nl->cap * 2 : 32;
        SQLWCHAR** np = (SQLWCHAR**)xrealloc(nl->items, (SIZE_T)nc * sizeof(SQLWCHAR*));
        if (!np) return;
        nl->items = np;
        nl->cap = nc;
    }
    nl->items[nl->count++] = (SQLWCHAR*)sdup_wide(n, wlen(n));
}

static SQLWCHAR* sdup_wide(const SQLWCHAR* s, int n)
{
    SQLWCHAR* p = (SQLWCHAR*)xalloc(((SIZE_T)n + 1) * sizeof(SQLWCHAR));
    if (!p) return 0;
    for (int i = 0; i < n; ++i) p[i] = s[i];
    p[n] = 0;
    return p;
}

static SQLWCHAR* read_table_name(SQLHSTMT hstmt)
{
    WSB name;
    name.init();
    SQLWCHAR buf[256];
    for (;;) {
        SQLLEN ind = 0;
        SQLRETURN r = SQLGetData(hstmt, 3, SQL_C_WCHAR, (LPVOID)buf, (SQLLEN)sizeof(buf), &ind);
        if (r == SQL_NO_DATA) break;
        if (!SQL_SUCCEEDED(r)) { xfree(name.buf); return 0; }
        if (ind == SQL_NULL_DATA) break;
        int maxw = (int)(sizeof(buf) / sizeof(SQLWCHAR)) - 1;
        int n = 0;
        while (n < maxw && buf[n]) ++n;
        name.add(buf, n);
        if (r == SQL_SUCCESS) break;
    }
    if (name.len == 0) { xfree(name.buf); return 0; }
    SQLWCHAR* out = sdup_wide(name.buf, name.len);
    xfree(name.buf);
    return out;
}

static int load_db(const char* dbPath)
{
    if (!dbPath || !*dbPath) { g_err.set("dbPath empty"); return -3; }

    SQLHENV henv = SQL_NULL_HANDLE;
    SQLHDBC hdbc = SQL_NULL_HANDLE;
    SQLHSTMT hstmt = SQL_NULL_HANDLE;
    NameList names;
    names.items = 0;
    names.count = 0;
    names.cap = 0;
    int rc = 0;

    if (!SQL_SUCCEEDED(SQLAllocHandle(SQL_HANDLE_ENV, SQL_NULL_HANDLE, &henv))) {
        g_err.set("SQLAllocHandle(ENV) failed");
        return -4;
    }
    SQLSetEnvAttr(henv, SQL_ATTR_ODBC_VERSION, (LPVOID)SQL_OV_ODBC3, 0);
    if (!SQL_SUCCEEDED(SQLAllocHandle(SQL_HANDLE_DBC, henv, &hdbc))) {
        g_err.set("SQLAllocHandle(DBC) failed");
        SQLFreeHandle(SQL_HANDLE_ENV, henv);
        return -4;
    }

    SQLWCHAR* wdb = ansi_to_wide_n(dbPath, slen(dbPath));
    SQLWCHAR* conn = wcat3(L"Driver={Microsoft Access Driver (*.mdb, *.accdb)};DBQ=", wdb, L";");
    xfree(wdb);
    if (!conn) { g_err.set("out of memory"); rc = -4; goto done; }

    SQLWCHAR connOut[512];
    SQLSMALLINT connOutLen = 0;
    SQLRETURN r = SQLDriverConnectW(hdbc, 0, conn, SQL_NTS, connOut, 511, &connOutLen, SQL_DRIVER_NOPROMPT);
    xfree(conn);
    if (!SQL_SUCCEEDED(r)) {
        err_add_odbc("ODBC connect", "", SQL_HANDLE_DBC, hdbc);
        rc = -5;
        goto done;
    }

    if (!SQL_SUCCEEDED(SQLAllocHandle(SQL_HANDLE_STMT, hdbc, &hstmt))) {
        g_err.set("SQLAllocHandle(STMT) failed");
        rc = -4;
        goto done;
    }

    r = SQLTablesW(hstmt, 0, 0, 0, 0, 0, 0, (SQLWCHAR*)L"TABLE", SQL_NTS);
    if (SQL_SUCCEEDED(r)) {
        for (;;) {
            r = SQLFetch(hstmt);
            if (r == SQL_NO_DATA) break;
            if (!SQL_SUCCEEDED(r)) break;
            SQLWCHAR* nm = read_table_name(hstmt);
            if (nm) {
                if (!wstarts(nm, L"~TMPCLP") && !wstarts(nm, L"MSys")) names_push(&names, nm);
                xfree(nm);
            }
        }
        SQLFreeStmt(hstmt, SQL_CLOSE);
    }
    if (names.count == 0) {
        err_add_odbc("SQLTables", "", SQL_HANDLE_STMT, hstmt);
        if (g_err.len == 0) g_err.set("SQLTables returned no tables");
        rc = -6;
        goto done;
    }

    // insertion sort by name
    for (int i = 1; i < names.count; ++i) {
        SQLWCHAR* key = names.items[i];
        int j = i - 1;
        while (j >= 0 && wcmp(names.items[j], key) > 0) {
            names.items[j + 1] = names.items[j];
            --j;
        }
        names.items[j + 1] = key;
    }

    for (int ti = 0; ti < names.count; ++ti) {
        char* aname = wide_to_ansi_n(names.items[ti], wlen(names.items[ti]));
        Table* t = push_table(aname ? aname : "");
        xfree(aname);
        if (!t) { g_err.set("out of memory"); rc = -4; goto done; }

        SQLWCHAR* sql = wcat3(L"SELECT * FROM [", names.items[ti], L"]");
        if (!sql) { g_err.set("out of memory"); rc = -4; goto done; }
        r = SQLExecDirectW(hstmt, sql, SQL_NTS);
        xfree(sql);
        if (!SQL_SUCCEEDED(r)) {
            err_add_odbc("SELECT", t->name, SQL_HANDLE_STMT, hstmt);
            rc = -7;
            goto done;
        }
        SQLSMALLINT ncols = 0;
        SQLNumResultCols(hstmt, &ncols);
        t->cols = (int)ncols;
        for (;;) {
            r = SQLFetch(hstmt);
            if (r == SQL_NO_DATA) break;
            if (!SQL_SUCCEEDED(r)) {
                err_add_odbc("FETCH", t->name, SQL_HANDLE_STMT, hstmt);
                rc = -8;
                goto done;
            }
            for (SQLUSMALLINT c = 1; c <= (SQLUSMALLINT)ncols; ++c) {
                int ok = 1;
                char* cell = read_cell(hstmt, c, &ok);
                if (!ok) {
                    xfree(cell);
                    err_add_odbc("SQLGetData", t->name, SQL_HANDLE_STMT, hstmt);
                    rc = -9;
                    goto done;
                }
                push_cell(t, cell);
            }
            t->rows++;
        }
        SQLFreeStmt(hstmt, SQL_CLOSE);
    }

done:
    if (hstmt != SQL_NULL_HANDLE) SQLFreeHandle(SQL_HANDLE_STMT, hstmt);
    if (hdbc != SQL_NULL_HANDLE) {
        if (rc == 0) SQLDisconnect(hdbc);
        SQLFreeHandle(SQL_HANDLE_DBC, hdbc);
    }
    SQLFreeHandle(SQL_HANDLE_ENV, henv);
    for (int i = 0; i < names.count; ++i) xfree(names.items[i]);
    xfree(names.items);
    return rc;
}

// ---------------------------------------------------------------------------
// exported API (stdcall, names mapped in AppCacheDll.def)

extern "C" {

int __stdcall appcache_init(const char* iniPath, const char* dbPath)
{
    ensure_sb();
    clear_cache();
    if (!iniPath || !*iniPath) { g_err.set("iniPath empty"); return -1; }
    if (!dbPath || !*dbPath) { g_err.set("dbPath empty"); return -1; }
    int rc = load_ini(iniPath);
    if (rc == 0) rc = load_db(dbPath);
    if (rc != 0) {
        char* msg = sdup(g_err.buf ? g_err.buf : "init failed");
        clear_cache();
        g_err.set(msg ? msg : "init failed");
        xfree(msg);
        return rc;
    }
    return 0;
}

void __stdcall appcache_free(void)
{
    ensure_sb();
    clear_cache();
}

const char* __stdcall appcache_last_error(void)
{
    ensure_sb();
    g_ret.set(g_err.buf ? g_err.buf : "");
    return g_ret.buf ? g_ret.buf : kEmpty;
}

int __stdcall appcache_ini_count(void)
{
    ensure_sb();
    return g_ini_count;
}

int __stdcall appcache_table_count(void)
{
    ensure_sb();
    return g_table_count;
}

const char* __stdcall appcache_table_name(int index)
{
    ensure_sb();
    g_ret.clear();
    if (index < 0 || index >= g_table_count) return kEmpty;
    g_ret.set(g_tables[index].name ? g_tables[index].name : "");
    return g_ret.buf ? g_ret.buf : kEmpty;
}

const char* __stdcall appcache_get_ini(const char* section, const char* key)
{
    ensure_sb();
    g_ret.clear();
    if (!section || !key) return kEmpty;
    for (int i = 0; i < g_ini_count; ++i) {
        if (seq(g_ini[i].section, section) == 0 && seq(g_ini[i].key, key) == 0) {
            g_ret.set(g_ini[i].value ? g_ini[i].value : "");
            break;
        }
    }
    return g_ret.buf ? g_ret.buf : kEmpty;
}

// Whole table as TSV: cells separated by TAB, rows by LF.  *rows = -1 if the
// table is not in the cache.  Pointer is valid until the next call into the DLL.
const char* __stdcall appcache_get_table_text(const char* tableName, int* rows, int* cols)
{
    ensure_sb();
    if (rows) *rows = -1;
    if (cols) *cols = 0;
    g_text.clear();
    if (!tableName) return kEmpty;
    for (int i = 0; i < g_table_count; ++i) {
        Table& t = g_tables[i];
        if (seq(t.name, tableName) != 0) continue;
        if (rows) *rows = t.rows;
        if (cols) *cols = t.cols;
        int p = 0;
        for (int r = 0; r < t.rows; ++r) {
            for (int c = 0; c < t.cols; ++c) {
                g_text.add(t.cells[p] ? t.cells[p] : "");
                ++p;
                if (c + 1 < t.cols) g_text.addc('\t');
            }
            if (r + 1 < t.rows) g_text.addc('\n');
        }
        return g_text.buf ? g_text.buf : kEmpty;
    }
    return kEmpty;
}

} // extern "C"

BOOL WINAPI DllMain(HINSTANCE h, DWORD reason, LPVOID reserved)
{
    (void)h; (void)reason; (void)reserved;
    return 1;
}
