// 断开连接时 ReceiveNetPacket 会返回 null，属于设计的一部分。
// 这里关掉可空引用分析，避免往上抛 CS8603，也避免把 ? 注解带到 Unity 侧。
#nullable disable

using System;
using System.Buffers;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace GameNetWork
{
    public static class PacketHelper/*网络包模块:关于网络包的发送,接收处理,发送包含打包处理*/
    {
        public static async Task SendPacketAsync(NetworkStream stream, Opcode opcode, byte[] bytebody)//发送包异步模式
        {
            if (bytebody == null)
            {
                bytebody = new byte[0];
            }
            int length = 2 + bytebody.Length;//记录数据包NetPacket长度,协议号+数据
            byte[] Netbytebody = ArrayPool<byte>.Shared.Rent(4 + length);//租用池里大小为4+length的变量；组成一个传输主体
            try
            {


                BitConverter.TryWriteBytes(new Span<byte>(Netbytebody, 0, 4), length);/*Span<T>(T 变量,引用起始地址,长度),引用类型;
                                                                                   TryWriteBytes(Span<T>,基础类型变量)*/
                /*当前写到此处*/
                BitConverter.TryWriteBytes(new Span<byte>(Netbytebody, 4, 2), (ushort)opcode);

                Buffer.BlockCopy(bytebody, 0, Netbytebody, 6, bytebody.Length);/*数组转数组*/

                await stream.WriteAsync(Netbytebody, 0, 4 + length);/*传输完成后返回这个共享的空间,如果对方突然掉线报出异常*/
            }
            finally/*内部不做catch获取异常，由调用者获取*/
            {
                ArrayPool<byte>.Shared.Return(Netbytebody);//释放租用空间
            }



        }
        public static async Task<NetPacket> ReceiveNetPacket(NetworkStream stream)//接受包异步模式
        {
            byte[] lengthbyte = ArrayPool<byte>.Shared.Rent(4);
            try
            {
                int read = await ReadExactAsync(stream, lengthbyte, 4);//循环读取满了位置
                if (read == 0) return null;  //客户端已断开,还掉地址池

                int Length = BitConverter.ToInt32(lengthbyte, 0);/*因为是int类型，不在堆上不处理*/
                if (Length < 2) return null;//没有协议号,非法数据

                byte[] contentbyte = ArrayPool<byte>.Shared.Rent(Length);
                try
                {
                    int countread = await ReadExactAsync(stream, contentbyte, Length);//这里用异步的原因是后续逻辑需要我在函数里接收完包后才能往下处理;如果不用awit等待
                    if (countread == 0) return null;//没有包内容,对方已断开连接

                    ushort opcodeValue = BitConverter.ToUInt16(contentbyte, 0);//读取前两个字符作为协议号
                    Opcode opcode = (Opcode)opcodeValue;//强制类型转换

                    Length -= 2;//减去两个长度
                    byte[] bodydata = new byte[Length];/*数据要传输具体处理*/
                    if (Length > 0)
                    {
                        Buffer.BlockCopy(contentbyte, 2, bodydata, 0, Length);
                    }

                    return new NetPacket(opcode, bodydata);//返回
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(contentbyte);//释放租用地址
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(lengthbyte);//释放租用地址
            }
        }
        private static async Task<int> ReadExactAsync(NetworkStream stream, byte[] contentbyte, int length)//直到读取到了完整的包才返回
        {
            int count = 0;//记录当前已经读取的长度
            while (count < length)
            {
                int read = await stream.ReadAsync(contentbyte, count, length - count);
                if (read == 0) return 0;
                count += read;
            }
            return count;
        }

    }
}
