using System;

namespace GameNetWork
{
    /// <summary>
    /// 进入游戏（角色创建）模块的包体编解码。
    /// 客户端本地角色建好后发一次 EnterGameReq（包体为空），
    /// 服务器在房间里建好 CharacterState 并分配 EntityId，再用 EnterGameRes 把 EntityId 回给客户端。
    /// 客户端后面收到 SyncPos / SyncHP 广播时，就是靠这个 EntityId 区分"哪个是自己"。
    /// 编法和 RoomCodec / BattleCodec 一致：int 用 4 字节小端。
    /// </summary>
    public static class EnterGameCodec
    {
        public const int EnterGameResSize = 4;/*进入游戏响应: 4字节实体号*/

        public static byte[] PackEnterGameRes(int entityId)/*进游戏成功: 打包服务器分配的实体号*/
        {
            byte[] body = new byte[EnterGameResSize];
            BitConverter.TryWriteBytes(new Span<byte>(body, 0, 4), entityId);
            return body;
        }

        public static bool UnpackEnterGameRes(byte[] body, out int entityId)/*客户端读实体号*/
        {
            entityId = -1;
            if (body == null || body.Length < EnterGameResSize) return false;/*长度不够，非法包*/
            entityId = BitConverter.ToInt32(body, 0);
            return true;
        }
    }
}