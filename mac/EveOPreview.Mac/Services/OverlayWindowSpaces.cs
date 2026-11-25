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
    private const ulong CanJoinAllApplications = 1UL << 18;

    // CGWindowLevelKey.screenSaverWindow. The numeric level is looked up at run time
    // rather than hard-coded, because Apple does not guarantee the values.
    private const int ScreenSaverWindowLevelKey = 13;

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
            var wanted = (current & ~MoveToActiveSpace) | CanJoinAllSpaces | FullScreenAuxiliary | CanJoinAllApplications;
            if (wanted != current)
            {
                objc_msgSend_Void_ULong(handle.Handle, sel_registerName("setCollectionBehavior:"), wanted);
            }

            // A focused EVE client in full screen sits at the status-bar level (25), above
            // the floating level (3) that "Previews always on top" uses. Apple DTS
            // advises the screen-saver level for overlays that must stay above
            // full-screen content; status-bar level and below are covered by it.
            if (window.Topmost)
            {
                long screenSaverLevel = CGWindowLevelForKey(ScreenSaverWindowLevelKey);
                if (objc_msgSend_Long(handle.Handle, sel_registerName("level")) < screenSaverLevel)
                {
                    objc_msgSend_Void_Long(handle.Handle, sel_registerName("setLevel:"), screenSaverLevel);
                }
            }
        }
        catch
        {
            // Best effort: if the native window isn't reachable, thumbnails keep the
            // default behavior (visible on the desktop Space only).
        }
    }

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern int CGWindowLevelForKey(int key);

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr sel_registerName(string name);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern ulong objc_msgSend_ULong(IntPtr receiver, IntPtr selector);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_Void_ULong(IntPtr receiver, IntPtr selector, ulong value);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern long objc_msgSend_Long(IntPtr receiver, IntPtr selector);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_Void_Long(IntPtr receiver, IntPtr selector, long value);
}
