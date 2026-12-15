// AppCacheDll.h - prototypes of x86\AppCacheDll.dll (32-bit, stdcall).
// Strings are system ANSI bytes (GBK on Chinese Windows), matching LabVIEW strings.
#ifndef APPCACHE_DLL_H
#define APPCACHE_DLL_H

#ifdef __cplusplus
extern "C" {
#endif

// Load INI (all sections/keys) and all database tables once.  Returns 0 on
// success; non-zero error code otherwise (message from appcache_last_error).
int  __stdcall appcache_init(const char* iniPath, const char* dbPath);

// Release all cached memory (counts go back to 0).  Safe to call before init.
void __stdcall appcache_free(void);

// Last error message, "" when none.  Valid until the next call into the DLL.
const char* __stdcall appcache_last_error(void);

int __stdcall appcache_ini_count(void);
int __stdcall appcache_table_count(void);

// Name of table i (0-based), "" when out of range.
const char* __stdcall appcache_table_name(int index);

// Value of [section] key; "" when not found.
const char* __stdcall appcache_get_ini(const char* section, const char* key);

// Whole table as TSV: cells separated by TAB, rows by LF.  *rows = -1 when the
// table is not found; otherwise *rows/*cols are the dimensions.  The pointer is
// valid until the next call into the DLL.
const char* __stdcall appcache_get_table_text(const char* tableName, int* rows, int* cols);

#ifdef __cplusplus
}
#endif

#endif // APPCACHE_DLL_H
