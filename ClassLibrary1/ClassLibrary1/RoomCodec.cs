using System;

namespace GameNetWork
{
    /// <summary>
    /// 房间模块的包体编解码。
    /// 房间号统一用 int(4 字节小端)，和 BattleCodec / TimeSyncCodec 的手写二进制协议保持一致。
    /// </summary>
    public static class RoomCodec
    {
        public const int EnterRoomSize = 4;/*进入房间请求的包体长度: 4字节房间号*/

        /* ===== 结果码 =====
           房间相关的请求(Creat/Enter/Exit)都要回一个结果码，客户端按它决定提示什么。 */
        public const byte ResultOk = 0;/*成功*/
        public const byte ResultNoRoom = 1;/*房间不存在*/
        public const byte ResultFull = 2;/*房间已满*/
        public const byte ResultAlreadyInRoom = 3;/*已经在房间里了*/

        public const int ResultSize = 1;/*只带结果码的响应: 1字节(EnterRoomRes / ExitRoomRes)*/
        public const int CreatRoomResSize = 5;/*创建房间响应: 1字节结果码 + 4字节房间号*/

        public static byte[] PackEnterRoom(int roomId)/*进入房间打包: 房间号 -> 4字节*/
        {
            byte[] body = new byte[EnterRoomSize];
            BitConverter.TryWriteBytes(new Span<byte>(body, 0, 4), roomId);
            return body;
        }

        public static bool UnpackEnterRoom(byte[] body, out int roomId)/*进入房间解包: 4字节 -> 房间号*/
        {
            roomId = -1;
            if (body == null || body.Length < EnterRoomSize) return false;/*长度不够，非法包*/
            roomId = BitConverter.ToInt32(body, 0);
            return true;
        }

        /* ===== 响应包 ===== */

        public static byte[] PackResult(byte result)/*只回结果码: 进入/退出房间都用它*/
        {
            byte[] body = new byte[ResultSize];
            body[0] = result;
            return body;
        }

        public static bool UnpackResult(byte[] body, out byte result)/*读结果码*/
        {
            result = 0;
            if (body == null || body.Length < ResultSize) return false;
            result = body[0];
            return true;
        }

        public static byte[] PackCreatRoomRes(byte result, int roomId)/*创建房间响应: 结果码 + 房间号*/
        {
            byte[] body = new byte[CreatRoomResSize];
            body[0] = result;
            if (result == ResultOk) BitConverter.TryWriteBytes(new Span<byte>(body, 1, 4), roomId);/*失败时房间号留空*/
            return body;
        }

        public static bool UnpackCreatRoomRes(byte[] body, out byte result, out int roomId)/*读创建房间结果 + 房间号*/
        {
            result = 0;
            roomId = -1;
            if (body == null || body.Length < CreatRoomResSize) return false;
            result = body[0];
            roomId = BitConverter.ToInt32(body, 1);
            return true;
        }
    }
}