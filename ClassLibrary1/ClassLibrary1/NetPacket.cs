using System;

namespace GameNetWork
{
    /* 协议号按模块分段，方便一眼看出这个包属于哪个系统：
       1000-1999 账号   2000-2099 战斗   2100-2199 战斗同步   9000-9999 系统

       !! 注意：这次重排改动了已有编号（SyncPos 2002->2101，SyncHP 3001->2102），
          客户端和 GameNetWork.dll 必须一起更新，否则两边对不上。 */
    public enum Opcode : ushort
    {
        None = 0,

        /* ===== 系统 9000-9999：立即处理，不进队列 ===== */
        Ping = 9001,            // 心跳请求
        Pong = 9002,            // 心跳响应
        Disconnect = 9003,      // 主动断开通知

        /* ----- 时间同步 9500-9599：同样是系统级，必须立即回应，不能进队列 ----- */
        TimeSimpleReq = 9501,   // 简单时间访问：客户端连发5个，服务器算完平均间隔回一个包
        TimeSimpleRes = 9502,   // 简单时间响应：[8]服务器当前时间 + [8]相邻包平均间隔
        TimePreciseReq = 9503,  // 复杂精准访问：[8]客户端T1
        TimePreciseRes = 9504,  // 精准访问响应：[8]服务器T2 + [8]服务器T3

        /* ===== 账号模块 1000-1999：低频，走 80ms 队列 ===== */
        LoginReq = 1001,        // 登录请求
        LoginRes = 1002,        // 登录响应
        RegisterReq = 1003,     // 注册请求
        RegisterRes = 1004,     // 注册响应
        LogoutReq = 1005,       // 注销请求
        LogoutRes = 1006,       // 注销响应
        CreatRoomReq =1007,        //创建房间请求
        CreatRoomRes = 1008,        //创建房间响应
        ExitRoomReq =1009,          //退出房间请求
        ExitRoomRes = 1010,          //退出房间响应
        EnterRoomReq=1011,               //进入房间请求
        EnterRoomRes=1012,               //进入房间响应
        /* ===== 战斗模块 2000-2099：实时交互，走 20ms 队列 ===== */
        MoveReq = 2001,         // 移动位置请求
        MoveRes = 2002,         // 移动结果响应
        AttackReq = 2003,       // 攻击请求
        AttackRes = 2004,       // 攻击结果响应
        SkillReq = 2005,        // 技能释放请求
        SkillRes = 2006,        // 技能释放结果响应
        EnterGameReq = 2090,   // 角色进入游戏：服务器创建 CharacterState
        EnterGameRes = 2091,    //创建完成响应
        /* ===== 战斗同步 2100-2199：广播用，走 40ms 队列 ===== */
        SyncPos = 2101,         // 同步坐标
        SyncHP = 2102,          // 同步血量
    }

    // 网络数据包结构；网络传输结构(4:长度+2:协议号+长度:数据包),接受读取结构:(协议号+数据包)
    public class NetPacket
    {
        public Opcode opcode;
        public byte[] Body; // 存放 JSON 或者具体数据的二进制

        public NetPacket(Opcode opcode, byte[] body)
        {
            this.opcode = opcode;//必须写 this. 否则是参数赋值给自己，字段永远是 None
            Body = body;
        }

    }
}