//=====================================================================
//--------------File - AEC429A_lib.h------------------
//
//-------Library for accessing the AEC429-CPCI/S1 card--
// 
//------Astro Explorer China InC.  http://www.aectech.cn--------
//
//-----  Author:lhjzm         DATE:2009-10-29       ---------------
// 
//=====================================================================

#ifndef _AEC429A_LIB_H_
#define _AEC429A_LIB_H_

#include <windows.h>

#ifdef __cplusplus
extern "C" {
#endif

#define DLL __declspec(dllimport)

#pragma comment(lib,"AEC429A.lib")


#define FIFOEMPTY      0x0001
#define FIFOFULL       0x0002
#define FIFOTriggered  0x0004


//Self structure definition

typedef struct
{
	BYTE RBaudSel;
	BYTE RWLSel;	
}RXCFGWORD_STRUCT, *pRXCFGWORD_STRUCT;

typedef struct
{
	BYTE TBaudSel;
	BYTE TWLSel;
	BOOL TParityEn;
	BYTE TParitySel;
	BOOL SelfTest;
}TXCFGWORD_STRUCT, *pTXCFGWORD_STRUCT;

typedef struct
{
	BYTE BusType;
	WORD CardType;
	BYTE RChannelNumber;
	BYTE TChannelNumber;
}CARDTYPE_STRUCT, *pCARDTYPE_STRUCT;

typedef struct
{
	HANDLE hCard;
	BYTE CardId;
}ST_DEVDSC, *HDEVICE;


//DLL Function Declaration

/***************
++ 打开/关闭板卡
****************/
DLL BOOL __stdcall AEC429A_Open (HDEVICE *phAEC429A, BYTE CardId);

DLL BOOL __stdcall AEC429A_Close (HDEVICE hAEC429A);

/***************
+++ 板卡初始化
****************/

//板卡复位
DLL BOOL __stdcall AEC429A_Reset (HDEVICE hAEC429A);

//设置中断屏蔽寄存器
DLL void __stdcall AEC429A_SetIntMaskReg (HDEVICE hAEC429A, BOOL IntEnable);

//设置中断触发事件
DLL BOOL __stdcall AEC429A_SetEvent (HDEVICE hAEC429A, HANDLE hEvent);

//设置接收配置字，配置字包含数据位长度、波特率
DLL BOOL __stdcall AEC429A_SetRxCfgWord (HDEVICE hAEC429A, BYTE ChanNo, pRXCFGWORD_STRUCT CfgWord);

//设置发送配置字，配置字包含数据位长度、波特率、奇偶校验设置
DLL BOOL __stdcall AEC429A_SetTxCfgWord (HDEVICE hAEC429A, BYTE ChanNo, pTXCFGWORD_STRUCT CfgWord);

//429数据字转换使能
DLL void __stdcall AEC429A_WordConvertEn (HDEVICE hAEC429A, BOOL Enable);

//设置接收触发深度寄存器
DLL BOOL __stdcall AEC429A_SetTriggerDepth (HDEVICE hAEC429A, BYTE ChanNo, WORD Depth);

//设置接收标号及SD过滤功能
DLL BOOL __stdcall AEC429A_SetLabelFilter (HDEVICE hAEC429A, BYTE ChanNo, BYTE FilterAry[4][256]);

DLL BOOL __stdcall AEC429A_StartLabelFilter (HDEVICE hAEC429A, BYTE ChanNo, BOOL Enable);

//设置接收时间标签功能
DLL BOOL __stdcall AEC429A_AddTimeTag (HDEVICE hAEC429A, BYTE ChanNo, BOOL Enable);

DLL void __stdcall AEC429A_StartTimeTag (HDEVICE hAEC429A, BOOL Enable, LPSYSTEMTIME CurSysTime);

//设置定时发送模式
DLL BOOL __stdcall AEC429A_EnableTimerMode (HDEVICE hAEC429A, BYTE ChanNo, BOOL Enable);

//内触发使能
DLL BOOL __stdcall AEC429A_InnerTriggerEnable (HDEVICE hAEC429A, BYTE ChanNo, BOOL Enable);

//设置内触发周期
DLL BOOL __stdcall AEC429A_SetInnerTriggerPeriod (HDEVICE hAEC429A, BYTE ChanNo, WORD Period);

//外触发使能
DLL BOOL __stdcall AEC429A_ExternalTriggerEnable (HDEVICE hAEC429A, BYTE ChanNo, BOOL Enable);

//设置内外触发延迟时间
DLL BOOL __stdcall AEC429A_SetDelayTime (HDEVICE hAEC429A, BYTE ChanNo, WORD Time);

//设置内外触发边沿选择
DLL BOOL __stdcall AEC429A_SetTriggerLevel (HDEVICE hAEC429A, BYTE ChanNo, BOOL FallEdge, BOOL RiseEdge);

//设置内外触发429字间间隔
DLL BOOL __stdcall AEC429A_SetWordInterval (HDEVICE hAEC429A, BYTE ChanNo, WORD WordInterval);

//设置内外触发数据发送次数
DLL BOOL __stdcall AEC429A_NumToSend (HDEVICE hAEC429A, BYTE ChanNo, WORD Num);

//设置内外触发时发送的数据量
DLL BOOL __stdcall AEC429A_TriggerCnt (HDEVICE hAEC429A, BYTE ChanNo, WORD Count);

/***************
+++ 接收数据
****************/

//读取接收FIFO的状态
DLL WORD __stdcall AEC429A_RxFIFOSTR (HDEVICE hAEC429A, BYTE ChanNo);

//读取接收FIFO里的数据量
DLL DWORD __stdcall AEC429A_RxLen (HDEVICE hAEC429A, BYTE ChanNo);

//数据的接收
DLL void __stdcall AEC429A_RxRead (HDEVICE hAEC429A, BYTE ChanNo, WORD RxLen, DWORD *RxBuf, WORD *nResult);

/***************
+++ 发送数据
****************/

//读取发送FIFO的状态
DLL WORD __stdcall AEC429A_TxFIFOSTR (HDEVICE hAEC429A, BYTE ChanNo);

//读取发送FIFO里的数据量
DLL DWORD __stdcall AEC429A_TxLen (HDEVICE hAEC429A, BYTE ChanNo);

//发送数据
DLL void __stdcall AEC429A_TxWrite (HDEVICE hAEC429A, BYTE ChanNo, WORD TxLen, DWORD *TxBuf, WORD *nResult);

//开始或停止发送
DLL BOOL __stdcall AEC429A_TxStart (HDEVICE hAEC429A, BYTE ChanNo, BOOL Enable);

//获取板卡型号
DLL void __stdcall AEC429A_GetCardType (HDEVICE hAEC429A, pCARDTYPE_STRUCT Type);

//获取板卡序列号
DLL DWORD __stdcall AEC429A_GetCardSN (HDEVICE hAEC429A);


#ifdef __cplusplus
}
#endif

#endif
