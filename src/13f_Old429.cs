using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ProductCtrl
{
    // ============================================================
    // 老版 429-88 协议数据表与组字/解析（逐条对照原工程 上位机程序\429通信\）
    //   429 GenNumber.vi：数据标签号 U8(bit1-8) + SSD(bit9-10) + 11-29(19 位)
    //                     + SSM(bit30-31) + 奇校验位(bit32)，全部低位在前
    //   429 DataSender.vi：10 个发送标号 48/49/51/52/55/56/57/58/59/60，每轮组 10 个字
    //   429 DataHander.vi：接收标号 72~97 模拟量（bit14-29 无符号 16 位 ÷ 缩放比，1 位小数）、
    //                     144~148/184~191 状态字逐位 0/1、224/225~227 ASCII 版本/序列号
    //   429 ParseASCII.vi：每字 2 个 ASCII 字符（bit14-21、bit22-29）累加成字符串
    //   DateToBoolArray.vi：日期/时间拆位打散成 19 位（原 VI 位序见 Time19/Date19 注释）
    // ============================================================

    public sealed class Old429Def
    {
        public int Row;          // 表内行号（1 起；接收表行序即原「接收」列表行序）
        public int Label;        // 标号（十进制）
        public string Name;      // 信号名称
        public int Scale;        // 缩放比
        public string Unit;      // 单位
        public int Kind;         // 0=模拟量 1=状态位 2=ASCII(长度 7) 3=ASCII(长度 10)
        public int WordBit;      // 状态位：字内 1 起位号
    }

    public static class Old429
    {
        public const int KindAnalog = 0;
        public const int KindBit = 1;
        public const int KindAscii7 = 2;
        public const int KindAscii10 = 3;
        public const string ProtoName = "429-88";

        // 当前是否走老版 429-88 链路：普通版（老软件完整版）恒为真；
        // 2019/2034 分版仅在选回老协议（未激活新协议）时为真，新协议激活时走 ProtocolRepo 信号表。
        public static bool IsActive
        {
            get { return !App.NewProtoEnabled || !ProtocolState.IsNew; }
        }

        // 发送标号表（原 429 DataSender.vi 启用框图常量 4167：标号 / 信号名称 / 缩放比 / 单位）
        public static readonly Old429Def[] TxDefs = new Old429Def[]
        {
            new Old429Def { Row = 1,  Label = 48, Name = "环控引气需求",            Scale = 1,    Unit = "kg/h" },
            new Old429Def { Row = 2,  Label = 49, Name = "环控引气流量",            Scale = 1,    Unit = "kg/h" },
            new Old429Def { Row = 3,  Label = 51, Name = "格林威治时间",            Scale = 1,    Unit = "-" },
            new Old429Def { Row = 4,  Label = 52, Name = "飞机状态与APUC故障字",    Scale = 1,    Unit = "-" },
            new Old429Def { Row = 5,  Label = 55, Name = "备份5APUSP5-日期",        Scale = 1,    Unit = "-" },
            new Old429Def { Row = 6,  Label = 56, Name = "飞机操作命令字1APUCMD",   Scale = 1,    Unit = "-" },
            new Old429Def { Row = 7,  Label = 57, Name = "大气总温",                Scale = 10,   Unit = "℃" },
            new Old429Def { Row = 8,  Label = 58, Name = "气压高度",                Scale = 1,    Unit = "m" },
            new Old429Def { Row = 9,  Label = 59, Name = "马赫数",                  Scale = 1000, Unit = "-" },
            new Old429Def { Row = 10, Label = 60, Name = "校准空速",                Scale = 10,   Unit = "-" }
        };

        // 接收标号表（原 429 DataHander.vi 表常量 3557/3888，共 182 行）
        // 每行：标号 \t 信号名称 \t 缩放比 \t 单位 \t 类型(0 模拟量/1 状态位/2 ASCII7/3 ASCII10) \t 字内位号
        private static readonly string[] RxRaw = new string[]
        {
            "72\tAPU转速APUN\t10\t%\t0\t0",
            "73\tAPU排气温度APUEgt\t10\t℃\t0\t0",
            "74\tAPU进气温度APUT2\t10\t℃\t0\t0",
            "75\tAPU进气压力APUP2\t10\tkPa\t0\t0",
            "76\tAPUC电源APUPwrV1\t10\tV\t0\t0",
            "77\tAPUC电机驱动模块APUPwrV2\t10\tV\t0\t0",
            "78\tAPU起动电机电压APUSmtPwrV\t10\tV\t0\t0",
            "79\tAPU起动电机电流APUSmtPwrCr\t10\tA\t0\t0",
            "80\t进气风门位置需求InltPsReq\t10\t%\t0\t0",
            "81\t进气风门位置InltPs\t10\t%\t0\t0",
            "82\tAPU引气出口压力APUBldP\t10\tkPa\t0\t0",
            "83\tAPU引气调节阀需求角度APUBldVPsReq\t10\t%\t0\t0",
            "84\tAPU引气调节阀角度APUBldVPs\t10\t%\t0\t0",
            "85\tAPU燃油进口压力APUfuelP\t10\tkPa\t0\t0",
            "86\tAPU滑油压力APUOilP\t10\tkPa\t0\t0",
            "87\tAPU滑油温度APUOilT\t10\t℃\t0\t0",
            "88\tAPU齿轮箱滑油温度APUGxOilT\t10\t℃\t0\t0",
            "89\tAPU热电偶冷端补偿温度APUEgtCd\t10\t℃\t0\t0",
            "90\tAPU振动APUG\t10\tg\t0\t0",
            "91\tAPU振动APUNReq\t10\t%\t0\t0",
            "92\tAPU燃油流量需求APUFuelReq\t10\tkg/h\t0\t0",
            "93\tAPU电动燃油泵转速需求APUFpNReq\t1\tr/min\t0\t0",
            "94\tAPU电动燃油泵转速APUFpN\t1\tr/min\t0\t0",
            "95\tEGT限制值APUEGTLmt\t1\t℃\t0\t0",
            "96\tAPU运转时间APURunTm\t1\th\t0\t0",
            "97\tAPU起动次数APUCyN\t1\t次\t0\t0",
            "144\tAPU状态字1APUSTWD1-进气门未标定\t1\t-\t1\t11",
            "144\tAPU状态字1APUSTWD1-引气调节阀未标定\t1\t-\t1\t12",
            "144\tAPU状态字1APUSTWD1-进气门位置超范围\t1\t-\t1\t14",
            "144\tAPU状态字1APUSTWD1-滑油压力低\t1\t-\t1\t16",
            "144\tAPU状态字1APUSTWD1-滑油温度高\t1\t-\t1\t17",
            "144\tAPU状态字1APUSTWD1-齿轮箱滑油油量低\t1\t-\t1\t18",
            "144\tAPU状态字1APUSTWD1-齿轮箱滑油油量高\t1\t-\t1\t19",
            "144\tAPU状态字1APUSTWD1-滑油油滤堵塞\t1\t-\t1\t20",
            "144\tAPU状态字1APUSTWD1-回油油滤堵塞\t1\t-\t1\t21",
            "144\tAPU状态字1APUSTWD1-齿轮箱振动过大\t1\t-\t1\t22",
            "144\tAPU状态字1APUSTWD1-APU燃油压力过低\t1\t-\t1\t23",
            "145\tAPU状态字2APUSTWD2-上电自检中\t1\t-\t1\t11",
            "145\tAPU状态字2APUSTWD2-待机\t1\t-\t1\t12",
            "145\tAPU状态字2APUSTWD2-冷运转\t1\t-\t1\t13",
            "145\tAPU状态字2APUSTWD2-假起动\t1\t-\t1\t14",
            "145\tAPU状态字2APUSTWD2-起动\t1\t-\t1\t15",
            "145\tAPU状态字2APUSTWD2-稳态\t1\t-\t1\t16",
            "145\tAPU状态字2APUSTWD2-停车\t1\t-\t1\t17",
            "145\tAPU状态字2APUSTWD2-进气门打开\t1\t-\t1\t18",
            "145\tAPU状态字2APUSTWD2-进气门关闭\t1\t-\t1\t19",
            "145\tAPU状态字2APUSTWD2-进气门作动中\t1\t-\t1\t20",
            "145\tAPU状态字2APUSTWD2-0-地面|1-空中\t1\t-\t1\t21",
            "145\tAPU状态字2APUSTWD2-引气调节阀-0关闭|1打开\t1\t-\t1\t22",
            "145\tAPU状态字2APUSTWD2-进气门维护中\t1\t-\t1\t23",
            "145\tAPU状态字2APUSTWD2-燃油泵电机维护中\t1\t-\t1\t24",
            "145\tAPU状态字2APUSTWD2-引气调节阀维护中\t1\t-\t1\t25",
            "145\tAPU状态字2APUSTWD2-维护中\t1\t-\t1\t26",
            "146\t飞机操作命令字1APUCMD-引气调节阀-0关闭|1打开\t1\t-\t1\t22",
            "146\t飞机操作命令字1APUCMD-紧急停车\t1\t-\t1\t25",
            "147\tAPUC输入离散字1APUCDISCIN1-起动信号\t1\t-\t1\t11",
            "147\tAPUC输入离散字1APUCDISCIN1-停车信号\t1\t-\t1\t12",
            "147\tAPUC输入离散字1APUCDISCIN1-紧急停车信号\t1\t-\t1\t13",
            "147\tAPUC输入离散字1APUCDISCIN1-冷运转档信号\t1\t-\t1\t14",
            "147\tAPUC输入离散字1APUCDISCIN1-假起动档信号\t1\t-\t1\t15",
            "147\tAPUC输入离散字1APUCDISCIN1-起动档信号\t1\t-\t1\t16",
            "147\tAPUC输入离散字1APUCDISCIN1-滑油滤堵塞信号\t1\t-\t1\t19",
            "147\tAPUC输入离散字1APUCDISCIN1-回油滤堵塞信号\t1\t-\t1\t20",
            "147\tAPUC输入离散字1APUCDISCIN1-燃油滤堵塞信号\t1\t-\t1\t21",
            "147\tAPUC输入离散字1APUCDISCIN1-数据记录装置自检故障信号\t1\t-\t1\t25",
            "147\tAPUC输入离散字1APUCDISCIN1-风门过流指示信号\t1\t-\t1\t26",
            "148\tAPUC输出离散字1APUCDISCOUT-点火装置供电\t1\t-\t1\t11",
            "148\tAPUC输出离散字1APUCDISCOUT-主燃油电磁阀供电\t1\t-\t1\t12",
            "148\tAPUC输出离散字1APUCDISCOUT-起动燃油电磁阀供电\t1\t-\t1\t13",
            "148\tAPUC输出离散字1APUCDISCOUT-起动燃油排泄阀供电\t1\t-\t1\t14",
            "148\tAPUC输出离散字1APUCDISCOUT-除油电磁阀供电\t1\t-\t1\t15",
            "148\tAPUC输出离散字1APUCDISCOUT-防喘阀供电\t1\t-\t1\t16",
            "148\tAPUC输出离散字1APUCDISCOUT-起动电机控制电源\t1\t-\t1\t17",
            "148\tAPUC输出离散字1APUCDISCOUT-起动电机接触器控制\t1\t-\t1\t18",
            "148\tAPUC输出离散字1APUCDISCOUT-数据记录装置电源\t1\t-\t1\t19",
            "148\tAPUC输出离散字1APUCDISCOUT-APU上电指示\t1\t-\t1\t20",
            "148\tAPUC输出离散字1APUCDISCOUT-APU故障指示\t1\t-\t1\t21",
            "148\tAPUC输出离散字1APUCDISCOUT-APU起动指示\t1\t-\t1\t22",
            "148\tAPUC输出离散字1APUCDISCOUT-APU可加载指示\t1\t-\t1\t23",
            "148\tAPUC输出离散字1APUCDISCOUT-风门打开指令\t1\t-\t1\t24",
            "148\tAPUC输出离散字1APUCDISCOUT-风门关闭指令\t1\t-\t1\t25",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵控制失效\t1\t-\t1\t11",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵电机霍尔A故障\t1\t-\t1\t12",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵电机霍尔B故障\t1\t-\t1\t13",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵电机霍尔C故障\t1\t-\t1\t14",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵电机堵转\t1\t-\t1\t15",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵电机故障\t1\t-\t1\t16",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵电机控制命令出错\t1\t-\t1\t17",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵电机转速偏差故障\t1\t-\t1\t18",
            "184\tAPU附件故障字1APUPTFLD1-预留\t1\t-\t1\t19",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵霍尔传感器反馈故障\t1\t-\t1\t20",
            "184\tAPU附件故障字1APUPTFLD1-电机控制供电电源故障 \t1\t-\t1\t21",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵电机过流故障\t1\t-\t1\t22",
            "184\tAPU附件故障字1APUPTFLD1-燃油泵故障\t1\t-\t1\t23",
            "184\tAPU附件故障字1APUPTFLD1-电机通讯指令令失联\t1\t-\t1\t24",
            "184\tAPU附件故障字1APUPTFLD1-起动电机供电电源故障\t1\t-\t1\t25",
            "184\tAPU附件故障字1APUPTFLD1-起动电机供电电源过流故障\t1\t-\t1\t26",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀控制故障\t1\t-\t1\t11",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀电机堵转\t1\t-\t1\t13",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀电机故障\t1\t-\t1\t14",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀电机控制命令出错\t1\t-\t1\t15",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀位置传感器故障\t1\t-\t1\t16",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀旋变传感器故障\t1\t-\t1\t17",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀位置偏差故障\t1\t-\t1\t18",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀归零故障\t1\t-\t1\t19",
            "185\tAPU附件故障字2APUPTFLD2-引气调节电机过流故障\t1\t-\t1\t20",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀故障\t1\t-\t1\t21",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀不能打开\t1\t-\t1\t22",
            "185\tAPU附件故障字2APUPTFLD2-引气调节阀不能关闭\t1\t-\t1\t23",
            "185\tAPU附件故障字2APUPTFLD2-数据记录装置数据不匹配故障\t1\t-\t1\t25",
            "185\tAPU附件故障字2APUPTFLD2-数据记录装置故障\t1\t-\t1\t26",
            "186\tAPU附件故障字3APUPTFLD3-燃油进口压力传感器故障\t1\t-\t1\t11",
            "186\tAPU附件故障字3APUPTFLD3-滑油压力传感器故障\t1\t-\t1\t12",
            "186\tAPU附件故障字3APUPTFLD3-油温度传感器故障\t1\t-\t1\t13",
            "186\tAPU附件故障字3APUPTFLD3-齿轮箱滑油温度传感器故障\t1\t-\t1\t14",
            "186\tAPU附件故障字3APUPTFLD3-滑油位传感器故障\t1\t-\t1\t15",
            "186\tAPU附件故障字3APUPTFLD3-振动传感器故障\t1\t-\t1\t16",
            "186\tAPU附件故障字3APUPTFLD3-进气温度传感器故障\t1\t-\t1\t17",
            "186\tAPU附件故障字3APUPTFLD3-进气压力传感器故障\t1\t-\t1\t18",
            "186\tAPU附件故障字3APUPTFLD3-转速传感器1故障\t1\t-\t1\t19",
            "186\tAPU附件故障字3APUPTFLD3-转速传感器2故障\t1\t-\t1\t20",
            "186\tAPU附件故障字3APUPTFLD3-排气温度1采集故障\t1\t-\t1\t21",
            "186\tAPU附件故障字3APUPTFLD3-排气温度2采集故障\t1\t-\t1\t22",
            "186\tAPU附件故障字3APUPTFLD3-热电偶冷端补偿温度采集故障\t1\t-\t1\t23",
            "186\tAPU附件故障字3APUPTFLD3-引气压力采集故障\t1\t-\t1\t24",
            "186\tAPU附件故障字3APUPTFLD3-双余度转速传感器故障\t1\t-\t1\t25",
            "186\tAPU附件故障字3APUPTFLD3-双余度排气温度传感器故障\t1\t-\t1\t26",
            "187\tAPUC内部故障字1APUCINTFLD1-滑油压力传感器激励故障\t1\t-\t1\t11",
            "187\tAPUC内部故障字1APUCINTFLD1-进气压力传感器激励故障\t1\t-\t1\t12",
            "187\tAPUC内部故障字1APUCINTFLD1-引气出口压力传感器激励故障\t1\t-\t1\t13",
            "187\tAPUC内部故障字1APUCINTFLD1-燃油压力传感器激励故障\t1\t-\t1\t14",
            "187\tAPUC内部故障字1APUCINTFLD1-引气调节阀位置RVDT激励故障\t1\t-\t1\t15",
            "187\tAPUC内部故障字1APUCINTFLD1-引气调节阀旋变激励故障\t1\t-\t1\t16",
            "187\tAPUC内部故障字1APUCINTFLD1-燃油泵/引气调节阀控制模块失联\t1\t-\t1\t17",
            "187\tAPUC内部故障字1APUCINTFLD1-燃油泵霍尔传感器激励故障\t1\t-\t1\t18",
            "187\tAPUC内部故障字1APUCINTFLD1-APUC严重故障\t1\t-\t1\t25",
            "187\tAPUC内部故障字1APUCINTFLD1-APUC一般故障\t1\t-\t1\t26",
            "188\tAPUC内部故障字2APUCINTFLD2-硬件超转模块转速1故障\t1\t-\t1\t11",
            "188\tAPUC内部故障字2APUCINTFLD2-硬件超转模块转速2故障\t1\t-\t1\t12",
            "188\tAPUC内部故障字2APUCINTFLD2-硬件超转模块故障\t1\t-\t1\t13",
            "189\tAPUC输入故障字APUCINFLD-进气门位置反馈故障\t1\t-\t1\t11",
            "189\tAPUC输入故障字APUCINFLD-APU模式选择开关设置故障\t1\t-\t1\t12",
            "189\tAPUC输入故障字APUCINFLD-起动电机电压采集故障\t1\t-\t1\t13",
            "189\tAPUC输入故障字APUCINFLD-起动电机电流采集故障\t1\t-\t1\t14",
            "189\tAPUC输入故障字APUCINFLD-供电欠压电源故障\t1\t-\t1\t16",
            "189\tAPUC输入故障字APUCINFLD-ARINC429-A通讯故障\t1\t-\t1\t24",
            "189\tAPUC输入故障字APUCINFLD-ARINC429-B通讯故障\t1\t-\t1\t25",
            "189\tAPUC输入故障字APUCINFLD-ARINC429通讯故障\t1\t-\t1\t26",
            "190\tAPUC输入故障字APUCINFLD-点火装置供电故障\t1\t-\t1\t11",
            "190\tAPUC输入故障字APUCINFLD-主燃油电磁阀供电故障\t1\t-\t1\t12",
            "190\tAPUC输入故障字APUCINFLD-起动燃油电磁阀供电故障\t1\t-\t1\t13",
            "190\tAPUC输入故障字APUCINFLD-起动燃油排泄阀供电故障\t1\t-\t1\t14",
            "190\tAPUC输入故障字APUCINFLD-除油电磁阀供电故障\t1\t-\t1\t15",
            "190\tAPUC输入故障字APUCINFLD-防喘阀供电故障\t1\t-\t1\t16",
            "190\tAPUC输入故障字APUCINFLD-起动电机控制电源故障\t1\t-\t1\t17",
            "190\tAPUC输入故障字APUCINFLD-起动电机接触器控制故障\t1\t-\t1\t18",
            "190\tAPUC输入故障字APUCINFLD-数据记录装置电源故障\t1\t-\t1\t19",
            "190\tAPUC输入故障字APUCINFLD-APU上电指示故障\t1\t-\t1\t20",
            "190\tAPUC输入故障字APUCINFLD-APU故障指示故障\t1\t-\t1\t21",
            "190\tAPUC输入故障字APUCINFLD-APU起动指示故障\t1\t-\t1\t22",
            "190\tAPUC输入故障字APUCINFLD-APU可加载指示故障\t1\t-\t1\t23",
            "190\tAPUC输入故障字APUCINFLD-风门打开指令故障\t1\t-\t1\t24",
            "190\tAPUC输入故障字APUCINFLD-风门关闭指令故障\t1\t-\t1\t25",
            "191\tAPU及飞附故障字APUAPFLD-进气门无法打开\t1\t-\t1\t11",
            "191\tAPU及飞附故障字APUAPFLD-进气门无法关闭\t1\t-\t1\t12",
            "191\tAPU及飞附故障字APUAPFLD-进气门标定失败\t1\t-\t1\t13",
            "191\tAPU及飞附故障字APUAPFLD-风门驱动机构过流故障\t1\t-\t1\t14",
            "191\tAPU及飞附故障字APUAPFLD-地面APU保护性停车\t1\t-\t1\t16",
            "191\tAPU及飞附故障字APUAPFLD-控制APU保护性停车\t1\t-\t1\t17",
            "191\tAPU及飞附故障字APUAPFLD-APU超温\t1\t-\t1\t18",
            "191\tAPU及飞附故障字APUAPFLD-APU超转\t1\t-\t1\t19",
            "191\tAPU及飞附故障字APUAPFLD-APU转速低\t1\t-\t1\t20",
            "191\tAPU及飞附故障字APUAPFLD-APU加速失败\t1\t-\t1\t21",
            "191\tAPU及飞附故障字APUAPFLD-APU点火失败\t1\t-\t1\t22",
            "191\tAPU及飞附故障字APUAPFLD-APU起动故障\t1\t-\t1\t23",
            "191\tAPU及飞附故障字APUAPFLD-APU停车故障\t1\t-\t1\t24",
            "191\tAPU及飞附故障字APUAPFLD-APU关键故障\t1\t-\t1\t25",
            "191\tAPU及飞附故障字APUAPFLD-APU降级故障\t1\t-\t1\t26",
            "224\tAPUC软件版本号APUCSwV\t1\t-\t2\t0",
            "225\tAPUC序列号APUCSN\t1\t-\t3\t0",
            "226\tAPU数据记录装置序列号APUDMMSN\t1\t-\t3\t0",
            "227\tAPU序列号APUSN\t1\t-\t3\t0",
        };

        public static readonly Old429Def[] RxDefs = BuildRxDefs();

        // 原 429 DataHander.vi 各状态字 CaseFrame 的位索引常量（1 起；Decrement 后取字位数组下标）
        // 行序与各位索引一一对应（自检据此核对接收表）
        public static readonly Dictionary<int, int[]> StatusWordBits = new Dictionary<int, int[]>
        {
            { 144, new int[] { 11, 12, 14, 16, 17, 18, 19, 20, 21, 22, 23 } },
            { 145, new int[] { 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26 } },
            { 146, new int[] { 22, 25 } },
            { 147, new int[] { 11, 12, 13, 14, 15, 16, 19, 20, 21, 25, 26 } },
            { 148, new int[] { 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 } },
            { 184, new int[] { 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26 } },
            { 185, new int[] { 11, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 25, 26 } },
            { 186, new int[] { 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26 } },
            { 187, new int[] { 11, 12, 13, 14, 15, 16, 17, 18, 25, 26 } },
            { 188, new int[] { 11, 12, 13 } },
            { 189, new int[] { 11, 12, 13, 14, 16, 24, 25, 26 } },
            { 190, new int[] { 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 } },
            { 191, new int[] { 11, 12, 13, 14, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26 } }
        };

        private static Old429Def[] BuildRxDefs()
        {
            List<Old429Def> list = new List<Old429Def>();
            for (int i = 0; i < RxRaw.Length; i++)
            {
                string[] p = RxRaw[i].Split('\t');
                Old429Def d = new Old429Def();
                d.Row = i + 1;
                d.Label = int.Parse(p[0], CultureInfo.InvariantCulture);
                d.Name = p[1];
                d.Scale = int.Parse(p[2], CultureInfo.InvariantCulture);
                d.Unit = p[3];
                d.Kind = int.Parse(p[4], CultureInfo.InvariantCulture);
                d.WordBit = int.Parse(p[5], CultureInfo.InvariantCulture);
                list.Add(d);
            }
            return list.ToArray();
        }

        public static string SsdText(int ssd) { return ssd == 1 ? "ARINC429B" : "ARINC429A"; }

        // 原 429 DataHander.vi Case 392 / 429 DataSender.vi 882：0 故障 1 无效 2 测试 3 正常
        public static string SsmText(int ssm)
        {
            switch (ssm & 3)
            {
                case 0: return "故障";
                case 1: return "无效";
                case 2: return "测试";
                default: return "正常";
            }
        }

        // Number To Fractional String precision=1
        public static string Fmt1(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

        // 429 GenNumber.vi：数据标签号 U8 / SSD / 11-29（19 位）/ SSM / 奇校验位 → 32 位字。
        // bool 数组低位在前：bit1-8 标号，bit9-10 SSD，bit11-29 数据，bit30-31 SSM，bit32 校验位。
        public static uint PackWord(int label, int ssd, bool[] data19, int ssm, int parity)
        {
            uint w = (uint)(label & 0xFF);
            w |= (uint)(ssd & 3) << 8;
            if (data19 != null)
                for (int i = 0; i < 19 && i < data19.Length; i++)
                    if (data19[i]) w |= 1u << (10 + i);
            w |= (uint)(ssm & 3) << 29;
            if ((parity & 1) != 0) w |= 0x80000000u;
            return w;
        }

        // GenNumber 数值分支：x = int16(值 × 缩放比) → Split Number 高/低字节
        // → 19 位 = [false,false,false] + 低字节 8 位 + 高字节 8 位（bit11-13 恒 0，bit14-29 为 16 位）
        public static bool[] Numeric19(int value, int scale)
        {
            int x = (short)(value * scale);
            bool[] d = new bool[19];
            for (int i = 0; i < 16; i++) d[3 + i] = ((x >> i) & 1) != 0;
            return d;
        }

        public static uint NumericWord(int label, int ssd, int value, int scale, int ssm, int parity)
        {
            return PackWord(label, ssd, Numeric19(value, scale), ssm, parity);
        }

        // DataHander 模拟量：bit14-29 无符号 16 位（Array Subset index 13 len 16）
        public static int RawOf(uint word) { return (int)((word >> 13) & 0xFFFF); }
        public static double DecodeAnalog(uint word, int scale) { return RawOf(word) / (double)scale; }

        private static void PutDigit(bool[] d, ref int pos, int digit, int bits)
        {
            int v = Math.Abs(digit);
            for (int i = 0; i < bits; i++) d[pos + i] = ((v >> i) & 1) != 0;
            pos += bits;
        }

        // 429 DataSender.vi 分支 51 / DateToBoolArray.vi 时间分支：
        // 19 位 = [秒-十位 4][分-个位 4][分-十位 4][时-个位 3][时-十位 4]（原 VI 未接秒个位）
        public static bool[] Time19(int hour, int minute, int second)
        {
            bool[] d = new bool[19];
            int pos = 0;
            PutDigit(d, ref pos, second / 10, 4);
            PutDigit(d, ref pos, minute % 10, 4);
            PutDigit(d, ref pos, minute / 10, 4);
            PutDigit(d, ref pos, hour % 10, 3);
            PutDigit(d, ref pos, hour / 10, 4);
            return d;
        }

        // 429 DataSender.vi 分支 55 / DateToBoolArray.vi 日期分支：
        // 19 位 = [年-个位 4][年-十位 4][月-个位 4][月-十位 1][日-个位 4][日-十位 2]（年取后两位）
        public static bool[] Date19(int year, int month, int day)
        {
            bool[] d = new bool[19];
            int pos = 0;
            int y = Math.Abs(year) % 100;
            PutDigit(d, ref pos, y % 10, 4);
            PutDigit(d, ref pos, y / 10, 4);
            PutDigit(d, ref pos, month % 10, 4);
            PutDigit(d, ref pos, month / 10, 1);
            PutDigit(d, ref pos, day % 10, 4);
            PutDigit(d, ref pos, day / 10, 2);
            return d;
        }

        // 429 DataSender.vi 分支 52：19 位全 false 后替换 0←地面、13←ARINC429A通讯丢失、
        // 14←ARINC429B通讯丢失、15←ARINC429通讯丢失（原 0c064.vi 同）
        public static bool[] Status19(bool ground, bool lost429, bool lost429A, bool lost429B)
        {
            bool[] d = new bool[19];
            d[0] = ground;
            d[13] = lost429A;
            d[14] = lost429B;
            d[15] = lost429;
            return d;
        }

        // 429 DataSender.vi 分支 56：19 位全 false 后替换 11←引气调节阀、14←紧急停车
        public static bool[] Cmd19(bool valve, bool estop)
        {
            bool[] d = new bool[19];
            d[11] = valve;
            d[14] = estop;
            return d;
        }

        public static uint TimeWord(int hour, int minute, int second, int ssd, int ssm, int parity)
        {
            return PackWord(51, ssd, Time19(hour, minute, second), ssm, parity);
        }

        public static uint DateWord(int year, int month, int day, int ssd, int ssm, int parity)
        {
            return PackWord(55, ssd, Date19(year, month, day), ssm, parity);
        }

        public static uint StatusWord(bool ground, bool lost429, bool lost429A, bool lost429B, int ssd, int ssm, int parity)
        {
            return PackWord(52, ssd, Status19(ground, lost429, lost429A, lost429B), ssm, parity);
        }

        public static uint CmdWord(bool valve, bool estop, int ssd, int ssm, int parity)
        {
            return PackWord(56, ssd, Cmd19(valve, estop), ssm, parity);
        }

        // 直接拼字（仿真/自检用）：标号 | SSD | bit14-29 原始 16 位 | SSM | 校验位
        public static uint RawWord(int label, int ssd, int raw16, int ssm, int parity)
        {
            uint w = (uint)(label & 0xFF) | ((uint)(ssd & 3) << 8) | ((uint)(raw16 & 0xFFFF) << 13) | ((uint)(ssm & 3) << 29);
            if ((parity & 1) != 0) w |= 0x80000000u;
            return w;
        }

        // 状态字/离散字：按字内 1 起位号置 1
        public static uint BitWord(int label, int ssd, int[] oneBits, int ssm, int parity)
        {
            uint w = (uint)(label & 0xFF) | ((uint)(ssd & 3) << 8) | ((uint)(ssm & 3) << 29);
            if (oneBits != null)
                for (int i = 0; i < oneBits.Length; i++)
                {
                    int b = oneBits[i];
                    if (b >= 1 && b <= 32) w |= 1u << (b - 1);
                }
            if ((parity & 1) != 0) w |= 0x80000000u;
            return w;
        }

        // ASCII 版本/序列号字：bit14-21 第 1 个字符，bit22-29 第 2 个字符
        public static uint AsciiWord(int label, char c1, char c2, int ssm)
        {
            return (uint)(label & 0xFF) | ((uint)((byte)c1 & 0xFF) << 13) | ((uint)((byte)c2 & 0xFF) << 21) | ((uint)(ssm & 3) << 29);
        }

        // 原 429 ParseASCII.vi：每字 2 个 ASCII 字符（bit14-21、bit22-29）经 Byte Array To String 得 chunk；
        // Match Pattern 正则 ^\"（双引号开头）→ 重新起头，否则拼到全局缓冲 APUCSwV 之后（\0 只用于判非空）；
        // 版本号 = 当前累计串；累计长度 >= 版本号长度（224→7，225~227→10）时判完成并清空全局缓冲。
        public static void ParseAscii(ref string acc, byte b1, byte b2, int targetLen, out string shown, out bool done)
        {
            char[] cs = new char[2];
            cs[0] = (char)b1;
            cs[1] = (char)b2;
            string chunk = new string(cs);
            bool startsQuote = chunk.Length > 0 && chunk[0] == '"';
            string before = startsQuote ? "" : chunk;
            string after = startsQuote ? chunk.Substring(1) : "";
            string cleaned = after.Replace("\0", "");
            bool start = before.Length == 0 && cleaned.Length > 0;
            string accumulated = start ? chunk : acc + chunk;
            shown = accumulated;
            done = accumulated.Length >= targetLen;
            acc = done ? "" : accumulated;
        }

        private static void SetBits(ArincSignal s, int from, int to, string name)
        {
            for (int b = from; b <= to; b++) s.Bits[b] = name;
        }

        private static string CommonPrefix(Old429Def[] sameLabel)
        {
            if (sameLabel == null || sameLabel.Length == 0) return "";
            string p = sameLabel[0].Name ?? "";
            for (int i = 1; i < sameLabel.Length; i++)
            {
                string n = sameLabel[i].Name ?? "";
                int k = 0;
                while (k < p.Length && k < n.Length && p[k] == n[k]) k++;
                p = p.Substring(0, k);
            }
            return p;
        }

        // 展示用信号（复用面板的列表/位解析/日志）：老表标号按十进制显示，参数值走 DataHander 字符串
        public static ArincSignal NewSignal(Old429Def d, string dir, Old429Def[] sameLabel)
        {
            ArincSignal s = new ArincSignal();
            s.Protocol = ProtoName;
            s.Direction = dir;
            s.Label = d.Label;
            s.Name = d.Name;
            s.Unit = d.Unit;
            s.OldTable = true;
            s.SsdText = "ARINC429A";
            s.SSM = 3;
            s.ValueText = "";
            SetBits(s, 1, 8, "标号");
            SetBits(s, 9, 10, "SSD");
            SetBits(s, 30, 31, "SSM");
            s.Bits[32] = "校验位";
            for (int b = 11; b <= 29; b++) s.Bits[b] = "备用";
            if (dir == "RX")
            {
                if (d.Kind == KindAnalog) { SetBits(s, 14, 29, "数据位"); return s; }
                if (d.Kind == KindAscii7 || d.Kind == KindAscii10)
                {
                    SetBits(s, 14, 21, "ASCII码1");
                    SetBits(s, 22, 29, "ASCII码2");
                    return s;
                }
                string prefix = CommonPrefix(sameLabel);
                if (sameLabel != null)
                    for (int i = 0; i < sameLabel.Length; i++)
                    {
                        Old429Def x = sameLabel[i];
                        if (x.Kind != KindBit || x.WordBit < 11 || x.WordBit > 29) continue;
                        string nm = x.Name.Length > prefix.Length ? x.Name.Substring(prefix.Length) : x.Name;
                        nm = nm.TrimStart('-', ' ');
                        s.Bits[x.WordBit] = nm.Length > 0 ? nm : x.Name;
                    }
                return s;
            }
            switch (d.Label)
            {
                case 51:
                    SetBits(s, 11, 14, "秒-十位"); SetBits(s, 15, 18, "分-个位"); SetBits(s, 19, 22, "分-十位");
                    SetBits(s, 23, 25, "时-个位"); SetBits(s, 26, 29, "时-十位"); break;
                case 55:
                    SetBits(s, 11, 14, "年-个位"); SetBits(s, 15, 18, "年-十位"); SetBits(s, 19, 22, "月-个位");
                    s.Bits[23] = "月-十位"; SetBits(s, 24, 27, "日-个位"); SetBits(s, 28, 29, "日-十位"); break;
                case 52:
                    s.Bits[11] = "空中|地面"; s.Bits[24] = "ARINC429A通讯丢失";
                    s.Bits[25] = "ARINC429B通讯丢失"; s.Bits[26] = "ARINC429通讯丢失"; break;
                case 56:
                    s.Bits[22] = "引气调节阀"; s.Bits[25] = "紧急停车"; break;
                default:
                    SetBits(s, 14, 29, "数据位"); break;
            }
            return s;
        }

        // ---------------- 自检（--selftest 输出；离线可验证，不依赖硬件） ----------------
        private static void Chk(StringBuilder sb, ref int total, ref int pass, string name, bool ok)
        {
            total++;
            if (ok) pass++;
            sb.AppendLine("  [" + (ok ? "OK" : "FAIL") + "] " + name);
        }

        public static string SelfCheck()
        {
            StringBuilder sb = new StringBuilder();
            int total = 0, pass = 0;
            sb.AppendLine("老版 429-88（429_88_Main / DataSender / GenNumber / DataHander / ParseASCII）自检：");

            // 1) 表
            int nAnalog = 0, nBit = 0, nAscii = 0;
            bool bitOk = true;
            Dictionary<int, int> bitSeen = new Dictionary<int, int>();
            for (int i = 0; i < RxDefs.Length; i++)
            {
                Old429Def d = RxDefs[i];
                if (d.Kind == KindAnalog) nAnalog++;
                else if (d.Kind == KindBit)
                {
                    nBit++;
                    int[] arr;
                    if (!StatusWordBits.TryGetValue(d.Label, out arr)) { bitOk = false; continue; }
                    int k = 0; bitSeen.TryGetValue(d.Label, out k);
                    if (k >= arr.Length || arr[k] != d.WordBit) bitOk = false;
                    bitSeen[d.Label] = k + 1;
                }
                else nAscii++;
            }
            foreach (KeyValuePair<int, int[]> kv in StatusWordBits)
            {
                int k = 0; bitSeen.TryGetValue(kv.Key, out k);
                if (k != kv.Value.Length) bitOk = false;
            }
            StringBuilder tl = new StringBuilder();
            for (int i = 0; i < TxDefs.Length; i++) { if (i > 0) tl.Append(','); tl.Append(TxDefs[i].Label); }
            Chk(sb, ref total, ref pass, "接收表 182 行（模拟量 26 / 状态位 152 / ASCII 4）", RxDefs.Length == 182 && nAnalog == 26 && nBit == 152 && nAscii == 4);
            Chk(sb, ref total, ref pass, "发送表 10 行 标号=" + tl, TxDefs.Length == 10 && tl.ToString() == "48,49,51,52,55,56,57,58,59,60");
            Chk(sb, ref total, ref pass, "状态字位序与原 DataHander 位索引一致（144~148/184~191）", bitOk);

            // 2) GenNumber 打包
            uint w = NumericWord(48, 1, 1234, 1, 2, 1);
            Chk(sb, ref total, ref pass, "GenNumber 标号/SSD/SSM/校验位 位域（48/1/2/1）",
                (w & 0xFF) == 48 && ((w >> 8) & 3) == 1 && ((w >> 29) & 3) == 2 && ((w >> 31) & 1) == 1);
            Chk(sb, ref total, ref pass, "GenNumber 数值位 bit11-13=0、bit14-29=16 位补码",
                ((w >> 10) & 7) == 0 && RawOf(w) == 1234 && RawOf(NumericWord(57, 0, -25, 10, 3, 0)) == unchecked((ushort)(short)(-250)));

            // 3) 数值发送/接收往返（6 个数值发送标号）
            int[] txLabels = { 48, 49, 57, 58, 59, 60 };
            int[] txVals = { 1200, 900, 35, 3000, 1, 250 };
            bool rt = true;
            for (int i = 0; i < txLabels.Length; i++)
            {
                Old429Def d = null;
                for (int k = 0; k < TxDefs.Length; k++) if (TxDefs[k].Label == txLabels[i]) d = TxDefs[k];
                if (d == null) { rt = false; continue; }
                uint tw = NumericWord(d.Label, 0, txVals[i], d.Scale, 3, 0);
                if ((tw & 0xFF) != d.Label || ((tw >> 29) & 3) != 3) rt = false;
                if (RawOf(tw) != txVals[i] * d.Scale) rt = false;
                if (Fmt1(DecodeAnalog(tw, d.Scale)) != txVals[i] + ".0") rt = false;
            }
            Chk(sb, ref total, ref pass, "数值发送组字→DataHander 解码往返（48/49/57/58/59/60，1 位小数）", rt);

            // 4) 时间 19 位：[秒十位4][分个位4][分十位4][时个位3][时十位4]
            uint tw2 = TimeWord(14, 25, 36, 0, 3, 0);
            Chk(sb, ref total, ref pass, "格林威治时间 14:25:36 位序（51）",
                (tw2 & 0xFF) == 51 && ((tw2 >> 10) & 0xF) == 3 && ((tw2 >> 14) & 0xF) == 5 &&
                ((tw2 >> 18) & 0xF) == 2 && ((tw2 >> 22) & 0x7) == 4 && ((tw2 >> 25) & 0xF) == 1 && ((tw2 >> 29) & 3) == 3);

            // 5) 日期 19 位：[年个位4][年十位4][月个位4][月十位1][日个位4][日十位2]
            uint dw = DateWord(2026, 12, 18, 0, 3, 0);
            Chk(sb, ref total, ref pass, "年月日 2026-12-18 位序（55）",
                (dw & 0xFF) == 55 && ((dw >> 10) & 0xF) == 6 && ((dw >> 14) & 0xF) == 2 && ((dw >> 18) & 0xF) == 2 &&
                ((dw >> 22) & 1) == 1 && ((dw >> 23) & 0xF) == 8 && ((dw >> 27) & 3) == 1);

            // 6) 状态字：0 地面 / 13(A丢失) / 14(B丢失) / 15(429丢失) → 字位 11 / 24 / 25 / 26
            uint sw = StatusWord(true, true, true, false, 0, 3, 1);
            Chk(sb, ref total, ref pass, "飞机状态与APUC故障字位映射（0→bit11, 13→bit24, 14→bit25, 15→bit26）",
                (sw & 0xFF) == 52 && ((sw >> 10) & 1) == 1 && ((sw >> 23) & 1) == 1 && ((sw >> 24) & 1) == 0 &&
                ((sw >> 25) & 1) == 1 && ((sw >> 31) & 1) == 1 && ((sw >> 29) & 3) == 3);

            // 7) 命令字：11 引气调节阀(bit22) / 14 紧急停车(bit25)
            uint cw = CmdWord(true, false, 1, 3, 0);
            Chk(sb, ref total, ref pass, "飞机操作命令字1APUCMD 位映射（11→bit22, 14→bit25）",
                (cw & 0xFF) == 56 && ((cw >> 8) & 3) == 1 && ((cw >> 21) & 1) == 1 && ((cw >> 24) & 1) == 0 && ((cw >> 29) & 3) == 3);

            // 8) ParseASCII：2 字符/字累加，长度 7 完成清空；双引号开头重新起头
            string acc = ""; string shown; bool done;
            ParseAscii(ref acc, (byte)'V', (byte)'2', 7, out shown, out done);
            bool pa = !done && shown == "V2" && acc == "V2";
            ParseAscii(ref acc, (byte)'.', (byte)'0', 7, out shown, out done);
            ParseAscii(ref acc, (byte)'1', (byte)'2', 7, out shown, out done);
            pa = pa && !done && shown == "V2.012" && acc == "V2.012";
            ParseAscii(ref acc, (byte)'3', (byte)'A', 7, out shown, out done);
            pa = pa && done && shown == "V2.0123A" && acc == "";
            acc = "OLD";
            ParseAscii(ref acc, (byte)'"', (byte)'X', 7, out shown, out done);
            pa = pa && !done && shown == "\"X" && acc == "\"X";
            acc = "A";
            ParseAscii(ref acc, (byte)'"', (byte)0, 7, out shown, out done);
            pa = pa && !done && acc.Length == 3;
            Chk(sb, ref total, ref pass, "429 ParseASCII 累加/完成清空/引号重起", pa);

            // 9) 端到端：APU 回传模拟 → 接收表填值；DataSender 组 10 字 → 发送表填字
            Old429State.Simulate(4);
            bool rxOk = false, txOk = Old429State.TxRows.Count == 10;
            for (int i = 0; i < Old429State.RxRows.Count; i++)
            {
                ArincSignal s = Old429State.RxRows[i].Sig;
                if (s.Label == 72 && s.Version > 0 && s.Value > 0) rxOk = true;
                if (s.Label == 224 && string.IsNullOrEmpty(s.ValueText)) rxOk = false;
            }
            for (int i = 0; i < Old429State.TxRows.Count; i++)
                if (Old429State.TxRows[i].Sig.RawWord == 0 || (Old429State.TxRows[i].Sig.RawWord & 0xFF) != Old429State.TxRows[i].Def.Label) txOk = false;
            Chk(sb, ref total, ref pass, "端到端：回传模拟→DataHander 填 182 行（72 转速>0、224 版本号非空）", rxOk);
            Chk(sb, ref total, ref pass, "端到端：DataSender 组 10 字→发送表（标号与字一致）", txOk);

            sb.AppendLine("老版 429-88 合计 " + pass + "/" + total + " 项通过");
            return sb.ToString();
        }
    }

    // 老 429-88 发送侧人工/自动输入（对应 429_88_Main 前面板各控件默认值）
    public sealed class Old429Inputs
    {
        public int BleedDemand;      // 环控引气需求 kg/h
        public int BleedFlow;        // 环控引气流量 kg/h
        public int Tat;              // 大气总温 ℃
        public int Alt;              // 气压高度 m
        public int Mach;             // 马赫数
        public int Cas;              // 校准空速
        public int Ssd;              // 0=ARINC429A 1=ARINC429B
        public int Ssm = 3;          // 0 故障 1 无效 2 测试 3 正常（默认 3）
        public int Parity;           // 校验位（写入 bit32，默认 0）
        public bool Ground;          // false=空中 true=地面
        public bool Lost429;         // ARINC429通讯丢失
        public bool Lost429A;        // ARINC429A通讯丢失
        public bool Lost429B;        // ARINC429B通讯丢失
        public bool Valve;           // 引气调节阀
        public bool EStop;           // 紧急停车
        public int Year, Month, Day;
        public int Hour, Minute, Second;
        public int TxChannel;        // 发送通道（0 起）
        public int RxChannel;        // 接受通道（0 起）
        public int CardId;
    }

    public sealed class Old429Row
    {
        public Old429Def Def;
        public ArincSignal Sig;
    }

    // 老 429-88 运行态：接收表/发送表的当前值与最近原始字（供面板列表、32 位解析、日志、VarBus）
    public static class Old429State
    {
        private static readonly object Sync = new object();
        public static readonly Old429Inputs Inputs = new Old429Inputs();
        public static readonly List<Old429Row> RxRows = new List<Old429Row>();
        public static readonly List<Old429Row> TxRows = new List<Old429Row>();
        public static readonly List<ArincSignal> AllSignals = new List<ArincSignal>();
        private static readonly Dictionary<int, List<Old429Row>> RxByLabel = new Dictionary<int, List<Old429Row>>();
        private static readonly Dictionary<ArincSignal, Old429Row> RowOfSig = new Dictionary<ArincSignal, Old429Row>();

        public static uint CardSN;
        public static bool WorkStatus;           // 工作状态（Reset 非 0，或数据模拟模式）
        public static bool LinkSimulated = true;
        public static long RxBatches, RxWordCount, TxBatches, TxWordCount;
        public static long FlowAppliedVersion;   // 共享变量「引气流量」覆盖标号 49 的次数
        private static long lastFlowVer;
        public static string LastError = "";

        static Old429State()
        {
            Dictionary<int, List<Old429Def>> byLabel = new Dictionary<int, List<Old429Def>>();
            for (int i = 0; i < Old429.RxDefs.Length; i++)
            {
                Old429Def d = Old429.RxDefs[i];
                List<Old429Def> l;
                if (!byLabel.TryGetValue(d.Label, out l)) { l = new List<Old429Def>(); byLabel[d.Label] = l; }
                l.Add(d);
            }
            for (int i = 0; i < Old429.RxDefs.Length; i++)
            {
                Old429Def d = Old429.RxDefs[i];
                Old429Row r = new Old429Row();
                r.Def = d;
                r.Sig = Old429.NewSignal(d, "RX", byLabel[d.Label].ToArray());
                if (d.Kind == Old429.KindAnalog) r.Sig.ValueText = "0.0";
                else if (d.Kind == Old429.KindBit) r.Sig.ValueText = "0";
                RxRows.Add(r);
                AllSignals.Add(r.Sig);
                RowOfSig[r.Sig] = r;
                List<Old429Row> rl;
                if (!RxByLabel.TryGetValue(d.Label, out rl)) { rl = new List<Old429Row>(); RxByLabel[d.Label] = rl; }
                rl.Add(r);
            }
            for (int i = 0; i < Old429.TxDefs.Length; i++)
            {
                Old429Def d = Old429.TxDefs[i];
                Old429Row r = new Old429Row();
                r.Def = d;
                r.Sig = Old429.NewSignal(d, "TX", null);
                TxRows.Add(r);
                AllSignals.Add(r.Sig);
                RowOfSig[r.Sig] = r;
            }
            BuildTxWords();   // 初始发送字（默认输入：全 0 / 00:00:00 / 0000-00-00 / 正常）
        }

        public static Old429Row RowOf(ArincSignal s)
        {
            Old429Row r;
            if (s != null && RowOfSig.TryGetValue(s, out r)) return r;
            return null;
        }

        // 采集转发：共享变量通道写入 VarBus「引气流量」后，标号 49（环控引气流量）自动取该值；
        // 无共享值时用界面输入值（原 429 DataSender 启用框图分支 49 用 环控引气流量 簇成员）
        private static void ApplySharedFlow(Old429Inputs i)
        {
            long fv = VarBus.Version("引气流量");
            if (fv > 0 && fv != lastFlowVer)
            {
                double v;
                if (VarBus.TryGetDouble("引气流量", out v))
                {
                    lastFlowVer = fv;
                    int nv = (int)Math.Round(v);
                    if (nv != i.BleedFlow) FlowAppliedVersion++;
                    i.BleedFlow = nv;
                }
            }
        }

        private static void ApplyRow(Old429Row r, uint w, string ssdText, string ssmText, int ssm, double val, string text, ref bool changed)
        {
            ArincSignal s = r.Sig;
            bool ch = s.Version == 0 || s.RawWord != w || (s.ValueText ?? "") != text || (s.SsdText ?? "") != ssdText || s.SSM != ssm;
            s.RawWord = w;
            s.SSM = ssm;
            s.SsdText = ssdText;
            s.ValueText = text;
            s.Value = val;
            s.ParityOk = ((w >> 31) & 1) != 0;
            s.UpdateTime = DateTime.Now;
            if (ch) { s.Version++; changed = true; }
        }

        // 429 DataHander.vi 的 C# 等价：一批接收字 → 更新接收表对应行（同标号多行=状态字各位）
        public static void DecodeBatch(uint[] words)
        {
            if (words == null || words.Length == 0) return;
            lock (Sync)
            {
                string acc = "";   // 原 429GV.vi 全局 APUCSwV：DataHander 每次调用末尾清空，批内逐字共享
                bool changed = false;
                for (int wi = 0; wi < words.Length; wi++)
                {
                    uint w = words[wi];
                    int label = (int)(w & 0xFF);
                    int ssd = (int)((w >> 8) & 3);
                    int ssm = (int)((w >> 29) & 3);
                    string ssdText = Old429.SsdText(ssd);
                    string ssmText = Old429.SsmText(ssm);
                    List<Old429Row> rows;
                    if (!RxByLabel.TryGetValue(label, out rows)) continue;
                    if (label >= 224)
                    {
                        int target = label == 224 ? 7 : 10;
                        byte b1 = (byte)((w >> 13) & 0xFF);
                        byte b2 = (byte)((w >> 21) & 0xFF);
                        string shown; bool done;
                        Old429.ParseAscii(ref acc, b1, b2, target, out shown, out done);
                        for (int i = 0; i < rows.Count; i++)
                            ApplyRow(rows[i], w, ssdText, ssmText, ssm, 0, shown, ref changed);
                    }
                    else if (label <= 97)
                    {
                        int raw = Old429.RawOf(w);
                        for (int i = 0; i < rows.Count; i++)
                        {
                            double val = raw / (double)rows[i].Def.Scale;
                            ApplyRow(rows[i], w, ssdText, ssmText, ssm, val, Old429.Fmt1(val), ref changed);
                        }
                        VarBus.Set("429RX_" + label, raw / (double)rows[0].Def.Scale, rows[0].Def.Unit, "429-88");
                    }
                    else
                    {
                        for (int i = 0; i < rows.Count; i++)
                        {
                            int b = rows[i].Def.WordBit;
                            int bit = (b >= 1 && b <= 32) ? (int)((w >> (b - 1)) & 1) : 0;
                            ApplyRow(rows[i], w, ssdText, ssmText, ssm, bit, bit.ToString(CultureInfo.InvariantCulture), ref changed);
                        }
                    }
                }
                RxBatches++;
                RxWordCount += words.Length;
                VarBus.Set("429_88.RxBatch", RxBatches, null, "429-88");
            }
        }

        // 429 DataSender.vi：按当前输入组 10 个发送字（48/49/51/52/55/56/57/58/59/60），并刷新发送表
        public static uint[] BuildTxWords()
        {
            lock (Sync)
            {
                Old429Inputs i = Inputs;
                ApplySharedFlow(i);
                int ssd = i.Ssd & 1;
                int ssm = i.Ssm & 3;
                int par = i.Parity & 1;
                string ssdText = Old429.SsdText(ssd);
                string ssmText = Old429.SsmText(ssm);
                uint[] words = new uint[Old429.TxDefs.Length];
                bool dummy = false;
                for (int k = 0; k < Old429.TxDefs.Length; k++)
                {
                    Old429Def d = Old429.TxDefs[k];
                    uint w = 0;
                    string text = "";
                    double val = 0;
                    switch (d.Label)
                    {
                        case 48: w = Old429.NumericWord(48, ssd, i.BleedDemand, d.Scale, ssm, par); text = i.BleedDemand.ToString(CultureInfo.InvariantCulture); val = i.BleedDemand; break;
                        case 49: w = Old429.NumericWord(49, ssd, i.BleedFlow, d.Scale, ssm, par); text = i.BleedFlow.ToString(CultureInfo.InvariantCulture); val = i.BleedFlow; break;
                        case 51:
                            w = Old429.TimeWord(i.Hour, i.Minute, i.Second, ssd, ssm, par);
                            text = i.Hour.ToString("00", CultureInfo.InvariantCulture) + ":" + i.Minute.ToString("00", CultureInfo.InvariantCulture) + ":" + i.Second.ToString("00", CultureInfo.InvariantCulture);
                            break;
                        case 52:
                            w = Old429.StatusWord(i.Ground, i.Lost429, i.Lost429A, i.Lost429B, ssd, ssm, par);
                            text = i.Ground ? "地面" : "空中";
                            break;
                        case 55:
                            w = Old429.DateWord(i.Year, i.Month, i.Day, ssd, ssm, par);
                            text = i.Year.ToString("0000", CultureInfo.InvariantCulture) + "-" + i.Month.ToString("00", CultureInfo.InvariantCulture) + "-" + i.Day.ToString("00", CultureInfo.InvariantCulture);
                            break;
                        case 56:
                            w = Old429.CmdWord(i.Valve, i.EStop, ssd, ssm, par);
                            text = (i.Valve ? "引气调节阀开" : "引气调节阀关") + "/" + (i.EStop ? "紧急停车" : "正常");
                            break;
                        case 57: w = Old429.NumericWord(57, ssd, i.Tat, d.Scale, ssm, par); text = i.Tat.ToString(CultureInfo.InvariantCulture); val = i.Tat; break;
                        case 58: w = Old429.NumericWord(58, ssd, i.Alt, d.Scale, ssm, par); text = i.Alt.ToString(CultureInfo.InvariantCulture); val = i.Alt; break;
                        case 59: w = Old429.NumericWord(59, ssd, i.Mach, d.Scale, ssm, par); text = i.Mach.ToString(CultureInfo.InvariantCulture); val = i.Mach; break;
                        case 60: w = Old429.NumericWord(60, ssd, i.Cas, d.Scale, ssm, par); text = i.Cas.ToString(CultureInfo.InvariantCulture); val = i.Cas; break;
                    }
                    words[k] = w;
                    Old429Row r = TxRows[k];
                    ApplyRow(r, w, ssdText, ssmText, ssm, val, text, ref dummy);
                    // 发送表每次都按当前输入刷新显示串（字没变时 ApplyRow 不改 Version，日志不重复刷）
                    r.Sig.ValueText = text;
                }
                TxBatches++;
                TxWordCount += words.Length;
                VarBus.Set("429_88.TxBatch", TxBatches, null, "429-88");
                return words;
            }
        }

        // 数据模拟：造 APU 回传字（标号 72~97 模拟量 + 状态字若干位 + 224~227 版本/序列号）+ 组发送字
        public static void Simulate(int tick)
        {
            WorkStatus = true;
            LinkSimulated = true;
            List<uint> list = new List<uint>();
            int[] baseRaw = { 650, 4200, 350, 1800, 280, 275, 280, 1200, 700, 680, 2200, 450, 440, 3500, 2800, 850, 800, 250, 35, 45, 1500, 6000, 5950, 650, 120, 15 };
            for (int k = 0; k < baseRaw.Length; k++)
            {
                int label = 72 + k;
                int raw = baseRaw[k];
                if (label <= 92) raw += (int)Math.Round(6 * Math.Sin((tick + k * 7) / 6.0));
                list.Add(Old429.RawWord(label, 0, raw & 0xFFFF, 3, 0));
            }
            list.Add(Old429.BitWord(144, 0, new int[0], 3, 0));
            list.Add(Old429.BitWord(145, 0, new int[] { 16, 18, 22 }, 3, 0));
            list.Add(Old429.BitWord(146, 0, new int[] { 22 }, 3, 0));
            list.Add(Old429.BitWord(147, 0, new int[] { 11 }, 3, 0));
            list.Add(Old429.BitWord(148, 0, new int[] { 11, 12, 14 }, 3, 0));
            list.Add(Old429.BitWord(184, 0, new int[0], 3, 0));
            list.Add(Old429.BitWord(185, 0, new int[0], 3, 0));
            list.Add(Old429.BitWord(186, 0, new int[0], 3, 0));
            list.Add(Old429.BitWord(187, 0, new int[0], 3, 0));
            list.Add(Old429.BitWord(188, 0, new int[0], 3, 0));
            list.Add(Old429.BitWord(189, 0, new int[0], 3, 0));
            list.Add(Old429.BitWord(190, 0, new int[0], 3, 0));
            list.Add(Old429.BitWord(191, 0, new int[0], 3, 0));
            SimAscii(list, 224, "V2", ".0", "12", "3A");
            SimAscii(list, 225, "C1", "10", "10", "01", "A0");
            SimAscii(list, 226, "DM", "00", "00", "00", "1A");
            SimAscii(list, 227, "AP", "U0", "00", "00", "16");
            DecodeBatch(list.ToArray());
            if ((tick & 1) == 0) BuildTxWords();
        }

        private static void SimAscii(List<uint> list, int label, params string[] chunks)
        {
            for (int i = 0; i < chunks.Length; i++)
            {
                string c = chunks[i];
                char c1 = c.Length > 0 ? c[0] : '\0';
                char c2 = c.Length > 1 ? c[1] : ' ';
                list.Add(Old429.AsciiWord(label, c1, c2, 3));
            }
        }

        // 通道打开后回填板卡信息（SN / 工作状态）
        public static void BindCard(uint sn, bool simulated, bool allowSim)
        {
            CardSN = sn;
            LinkSimulated = simulated;
            WorkStatus = !simulated || allowSim;
        }
    }
}
