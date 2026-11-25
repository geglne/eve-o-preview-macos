using System;
using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace EveOPreview.Mac.Services;

// Lets a thumbnail window appear on every Space, including over EVE clients in
// macOS full screen. Without this, thumbnails only exist on the desktop Space they
// were opened on and vanish when a full-screen client is brought forward.
internal static class OverlayWindowSpaces
{
    private const ulong CanJoinAllSpaces = 1UL << 0;
    private const ulong MoveToActiveSpace = 1UL << 1;
    private const ulong FullScreenAuxiliary = 1UL << 8;

    public static void JoinAllSpaces(Window window)
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }

        try
        {
            var handle = window.TryGetPlatformHandle();
            if (handle is null || handle.Handle == IntPtr.Zero
                || !string.Equals(handle.HandleDescriptor, "NSWindow", StringComparison.Ordinal))
            {
                return;
            }

            var behaviorSelector = sel_registerName("collectionBehavior");
            var current = objc_msgSend_ULong(handle.Handle, behaviorSelector);
            // CanJoinAllSpaces and MoveToActiveSpace are mutually exclusive.
            var wanted = (current & ~MoveToActiveSpace) | CanJoinAllSpaces | FullScreenAuxiliary;
            if (wanted != current)
            {
                objc_msgSend_Void_ULong(handle.Handle, sel_registerName("setCollectionBehavior:"), wanted);
            }
        }
        catch
        {
            // Best effort: if the native window isn't reachable, thumbnails keep the
            // default behavior (visible on the desktop Space only).
        }
    }

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr sel_registerName(string name);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern ulong objc_msgSend_ULong(IntPtr receiver, IntPtr selector);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_Void_ULong(IntPtr receiver, IntPtr selector, ulong value);
}
