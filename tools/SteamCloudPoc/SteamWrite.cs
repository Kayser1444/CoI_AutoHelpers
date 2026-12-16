using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Steamworks;

namespace CoI.AutoHelpers.SteamCloudPoc;

// Test only. Poll the native result during the explicit console command so
// Unity cannot dispatch callbacks or run the other writer mid-transaction.
// No Steam initialization, shutdown or changes to the game's callback hooks.
internal static class SteamWrite
{
    const string Library = "steam_api64";
    const int RemoteStorageFileWriteAsyncComplete = 1331;

    internal static void Write(string name, byte[] bytes)
    {
        if (Environment.OSVersion.Platform != PlatformID.Win32NT || IntPtr.Size != 8)
            throw new PlatformNotSupportedException("Windows x64 only.");
        var utils = SteamAPI_SteamUtils_v010();
        ulong call = SteamAPI_ISteamRemoteStorage_FileWriteAsync(
            SteamAPI_SteamRemoteStorage_v016(), name, bytes, (uint)bytes.Length);
        if (call == 0) throw new InvalidOperationException("Steam rejected the async request.");
        var timer = Stopwatch.StartNew();
        while (!SteamAPI_ISteamUtils_IsAPICallCompleted(utils, call, out _))
        {
            if (timer.Elapsed > TimeSpan.FromSeconds(2)) throw new TimeoutException("Write result unknown.");
            System.Threading.Thread.Sleep(5);
        }
        if (!SteamAPI_ISteamUtils_GetAPICallResult(utils, call, out var result, sizeof(int),
                RemoteStorageFileWriteAsyncComplete, out var failed) || failed)
            throw new InvalidOperationException("Steam returned no usable write result.");
        if (result != Result.OK) throw new InvalidOperationException("Steam write failed: " + result);
    }

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern nint SteamAPI_SteamUtils_v010();
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern nint SteamAPI_SteamRemoteStorage_v016();
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern ulong SteamAPI_ISteamRemoteStorage_FileWriteAsync(nint storage,
        [MarshalAs(UnmanagedType.LPStr)] string name, byte[] data, uint length);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    static extern bool SteamAPI_ISteamUtils_IsAPICallCompleted(nint utils, ulong call,
        [MarshalAs(UnmanagedType.I1)] out bool failed);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    static extern bool SteamAPI_ISteamUtils_GetAPICallResult(nint utils, ulong call, out Result result,
        int size, int callbackId, [MarshalAs(UnmanagedType.I1)] out bool failed);
}
