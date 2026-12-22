using System;
using System.Collections.Generic;
using System.Text;

namespace GameNetWork
{
    public class BattleCodec /*战斗请求模块(客户端->服务器):*/
    {
        //位置模块的打包，解包处理
        public const int MoveSize = 9;/*位置包大小*/
        public static byte[] PackMove(float x, float y, bool facingRight)/*位置打包*/
        {
            byte[] b = new byte[MoveSize];
            BitConverter.TryWriteBytes(new Span<byte>(b, 0, 4), x);
            BitConverter.TryWriteBytes(new Span<byte>(b, 4, 4), y);
            b[8] = facingRight ? (byte)1 : (byte)0;/*布尔类型传输用0和1代表*/
            return b;
        }

        public static bool UnpackMove(byte[] body, out float x, out float y, out bool facingRight)/*位置解包*/
        {
            x = 0; y = 0; facingRight = true;
            if (body == null || body.Length < MoveSize) return false;
            x = BitConverter.ToSingle(body, 0);
            y = BitConverter.ToSingle(body, 4);
            facingRight = body[8] != 0;
            return true;
        }
    }
    public  class BattleSyncCodec/*战斗广播请求(服务器->客户端)*/
    {
        public const int PosSize = 13;
        /* entityId 是房间内唯一的实体号(角色和怪物共用一套号)，
           不能用 clientId —— 怪物没有 clientId，而且两边都从 1 开始会撞号。 */
        public static byte[] PackSyncPos(float x, float y, bool facingRight,int entityId)/*位置打包*/
        {
            byte[] b = new byte[PosSize];
            
            BitConverter.TryWriteBytes(new Span<byte>(b, 0, 4), x);
            BitConverter.TryWriteBytes(new Span<byte>(b, 4, 4), y);
            b[8] = facingRight ? (byte)1 : (byte)0;/*布尔类型传输用0和1代表*/
            BitConverter.TryWriteBytes(new Span<byte>(b, 9, 4), entityId);
            return b;
        }

        public static bool UnPackSyncPos(byte[] body,out float x, out float y, out bool facingRight,out int entityId)/*位置解包*/
        {
            x = 0; y = 0; facingRight = true;entityId = -1;
            if (body == null || body.Length < PosSize) return false;
            x = BitConverter.ToSingle(body, 0);
            y = BitConverter.ToSingle(body, 4);
            facingRight = body[8] != 0;
            entityId = BitConverter.ToInt32(body,9);
            return true;
        }
    }
}
