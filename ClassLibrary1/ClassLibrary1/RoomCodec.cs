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
    }
}