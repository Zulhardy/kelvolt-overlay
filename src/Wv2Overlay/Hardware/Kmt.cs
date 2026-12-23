using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>Asks Windows itself about graphics adapters (gdi32.dll, documented in d3dkmthk.h). Needs no administrator rights and works for every brand.</summary>
    internal static class Kmt
    {
        [StructLayout(LayoutKind.Sequential)] private struct AdapterInfo { public uint Handle, LuidLow; public int LuidHigh; public uint Sources; public int Flag; }
        [StructLayout(LayoutKind.Sequential)] private struct EnumAdapters { public uint Count; public IntPtr Adapters; }
        [StructLayout(LayoutKind.Sequential)] private struct OpenFromLuid { public uint LuidLow; public int LuidHigh; public uint Handle; }
        [StructLayout(LayoutKind.Sequential)] private struct QueryInfo { public uint Handle; public int Type; public IntPtr Data; public uint Size; }

        [DllImport("gdi32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int D3DKMTEnumAdapters2(ref EnumAdapters args);
        [DllImport("gdi32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int D3DKMTOpenAdapterFromLuid(ref OpenFromLuid args);
        [DllImport("gdi32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int D3DKMTQueryAdapterInfo(ref QueryInfo args);
        [DllImport("gdi32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int D3DKMTCloseAdapter(ref uint handle);

        /// <summary>The adapters' ids (LUIDs), which stay the same until the graphics driver restarts.</summary>
        public static IReadOnlyList<long> Adapters()
        {
            var found = new List<long>();
            var args = new EnumAdapters();
            if (D3DKMTEnumAdapters2(ref args) != 0 || args.Count == 0) return found;
            int size = Marshal.SizeOf<AdapterInfo>();
            args.Adapters = Marshal.AllocHGlobal(size * (int)args.Count);
            try
            {
                if (D3DKMTEnumAdapters2(ref args) != 0) return found;
                for (int i = 0; i < args.Count; i++)
                {
                    var a = Marshal.PtrToStructure<AdapterInfo>(args.Adapters + i * size);
                    found.Add((long)a.LuidHigh << 32 | a.LuidLow);
                    D3DKMTCloseAdapter(ref a.Handle);
                }
                return found;
            }
            finally { Marshal.FreeHGlobal(args.Adapters); }
        }

        /// <summary>Fills <paramref name="data"/> with one kind of information; what it holds going in is passed along. False when the adapter is gone or does not know.</summary>
        public static bool Query(long luid, int type, byte[] data)
        {
            var open = new OpenFromLuid { LuidLow = (uint)luid, LuidHigh = (int)(luid >> 32) };
            if (D3DKMTOpenAdapterFromLuid(ref open) != 0) return false;
            var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                var query = new QueryInfo { Handle = open.Handle, Type = type, Data = pinned.AddrOfPinnedObject(), Size = (uint)data.Length };
                return D3DKMTQueryAdapterInfo(ref query) == 0;
            }
            finally
            {
                pinned.Free();
                D3DKMTCloseAdapter(ref open.Handle);
            }
        }
    }
}
