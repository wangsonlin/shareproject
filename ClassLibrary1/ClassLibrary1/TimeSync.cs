using System;

namespace GameNetWork
{
    /// <summary>
    /// 单调微秒时钟。基于 Stopwatch 高精度计数器，不受系统时间调整影响。
    /// 服务器和客户端各用各的，两边只能比"时长"，不能直接比绝对值——
    /// 这正是时间同步要解决的事。
    /// </summary>
    public static class MicroClock
    {
        private static readonly long Frequency = System.Diagnostics.Stopwatch.Frequency;/*Stopwatch代表每秒Tick多少次*/
        private const long Million = 1_000_000L;

        public static long NowUs()/*Stopwatch.GetTimestamp():从起点到目前走了多少Tick;该函数:获取从起点到当前时间所经过的微妙;*/
        {
            return System.Diagnostics.Stopwatch.GetTimestamp() * Million / Frequency;
        }
    }

    /// <summary>
    /// 时间同步包的编解码。统一用小端 long(微秒)，和手写二进制协议一致，不引第三方序列化。
    /// <para>简单时间访问 TimeSimpleRes：[0..7]服务器当前时间 [8..15]相邻包平均间隔</para>
    /// <para>复杂精准访问 TimePreciseReq：[0..7]客户端T1</para>
    /// <para>　　　　　　　TimePreciseRes：[0..7]服务器T2 [8..15]服务器T3</para>
    /// </summary>
    public static class TimeSyncCodec
    {
        public const int SimpleResSize = 16;/*简单访问时间的网络数据包主体(body)的长度(由服务器->客户端),前8个字节放服务器当前时间S1，后8个字节放网络时间延迟(时间差)c*/
        public const int PreciseReqSize = 8;/*复杂时间访问的网络数据包主体(body)的长度(客户端->服务器),放客户端当前时间T1*/
        public const int PreciseResSize = 16;/*复杂时间访问的网络数据包主体(body)的长度(服务器->客户端),前8个字节放服务器接收的时间T2，后8个字节放服务器发送的时间T3*/
        /*本人网络对准思路注解:1.客户端向服务发送简单时间访问请求(连续发5次包请求),服务器接收第一次包请求后记录时间，同时在第5个包接收时,计算与第一次接收时间间隔时间获得总网络延迟all S,进行
         处理all S/(包数量-1)得到单向发送网络延迟s,最后向客户端发送服务器时间T和网络延迟s,客户端接收后获得通过延迟计算获得时间初始基准(T+s);2.*/
        public static byte[] PackSimpleRes(long serverTimeUs, long meanIntervalUs)
            /*服务器端将时间打包处理:(当前服务器时间,时间差值)*/
        {
            byte[] body = new byte[SimpleResSize];/*服务器后续可以改成租用地址用完即还，节省地址*/
            BitConverter.TryWriteBytes(new Span<byte>(body, 0, 8), serverTimeUs);
            BitConverter.TryWriteBytes(new Span<byte>(body, 8, 8), meanIntervalUs);
            return body;
        }

        public static bool UnpackSimpleRes(byte[] body, out long serverTimeUs, out long meanIntervalUs)
            /*客户端接收(接收的数据包主体长度(L==16),服务器时间,网络延迟差值)*/
        {
            serverTimeUs = 0;
            meanIntervalUs = 0;
            if (body == null || body.Length < SimpleResSize) return false;
            serverTimeUs = BitConverter.ToInt64(body, 0);
            meanIntervalUs = BitConverter.ToInt64(body, 8);
            return true;
        }

        public static byte[] PackPreciseReq(long t1)
         /*将本地时间T1打包给服务器(T1在当前流程不做处理，但为后续检查客户端时间是否异常做处理)*/
        {
            byte[] body = new byte[PreciseReqSize];
            BitConverter.TryWriteBytes(new Span<byte>(body, 0, 8), t1);
            return body;
        }

        public static bool UnpackPreciseReq(byte[] body, out long t1)
         /*接收客户端发来的本地时间t1*/
        {
            t1 = 0;
            if (body == null || body.Length < PreciseReqSize) return false;
            t1 = BitConverter.ToInt64(body, 0);
            return true;
        }

        public static byte[] PackPreciseRes(long t2, long t3)
         /*服务器发往客户端,将服务器接收时间t2和服务器处理时间t3打包处理发给客户端*/
        {
            byte[] body = new byte[PreciseResSize];/*后续可改为租用地址*/
            BitConverter.TryWriteBytes(new Span<byte>(body, 0, 8), t2);
            BitConverter.TryWriteBytes(new Span<byte>(body, 8, 8), t3);
            return body;
        }

        public static bool UnpackPreciseRes(byte[] body, out long t2, out long t3)
            /*客户端端接收服务器发的时间T2和T3*/
        {
            t2 = 0;
            t3 = 0;
            if (body == null || body.Length < PreciseResSize) return false;
            t2 = BitConverter.ToInt64(body, 0);
            t3 = BitConverter.ToInt64(body, 8);
            return true;
        }
    }

    /// <summary>
    /// 一次精准探测的原始数据。两端算完都往这里塞，方便统一做剔除和取均值。
    /// </summary>
    public struct TimeProbe
    {
        public long T1;      // 客户端发送时刻(客户端服务器时间)
        public long T2;      // 服务器收到时刻(服务器时间)
        public long T3;      // 服务器回复时刻(服务器时间)
        public long T4;      // 客户端收到时刻(客户端服务器时间)
        public long RttUs;   // 往返耗时，已扣掉服务器处理时间
        public long OffsetUs;// 客户端时间需要加的修正量

        /// <summary>
        /// 用 T1..T4 算 RTT 和 Offset。
        /// <para>RTT    = (T4-T1) - (T3-T2)：客户端看到的总耗时减去服务器自己的处理时间</para>
        /// <para>Offset = ((T2-T1) + (T3-T4)) / 2：标准 NTP 单向延迟对消公式</para>
        /// </summary>
        public static TimeProbe Compute(long t1, long t2, long t3, long t4)
        {
            TimeProbe p = new TimeProbe();
            p.T1 = t1;
            p.T2 = t2;
            p.T3 = t3;
            p.T4 = t4;
            p.RttUs = (t4 - t1) - (t3 - t2);/*网络延迟:从A客户的发送端发送请求q到服务器B的接收端，再从服务器B端的发送端到A客户的接收端。这一个往返为网络延迟(不包含服务器处理请求的时间)*/
            p.OffsetUs = ((t2 - t1) + (t3 - t4)) / 2;/*时间偏差值,偏差值=实际偏差值+(d1-d2)/2;当d2-d1接近0代表网络通道延迟会相对稳定,时间越精准*/
            return p;
        }
        public override string ToString()
        {
            return "RTT=" + RttUs + "us Offset=" + OffsetUs + "us";
        }
    }
}
