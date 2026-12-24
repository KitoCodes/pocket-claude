using System;
using System.Runtime.InteropServices;

namespace PocketClaude;

/// The folder picker that File Explorer uses. .NET Framework only has the old, tiny one.
static class FolderDialog
{
    public static string? Choose(string? now)
    {
        var dialog = (IFileOpenDialog)new FileOpenDialog();
        try
        {
            const uint foldersOnly = 0x20, realFoldersOnly = 0x40;
            dialog.GetOptions(out var options);
            dialog.SetOptions(options | foldersOnly | realFoldersOnly);
            dialog.SetTitle("Choose the folder Claude works in when you use it from your phone");
            dialog.SetOkButtonLabel("Use Folder");
            var kind = typeof(IShellItem).GUID;
            if (now != null && SHCreateItemFromParsingName(now, IntPtr.Zero, ref kind, out var item) == 0) dialog.SetFolder(item);
            if (dialog.Show(GetActiveWindow()) != 0) return null;
            const uint path = 0x80058000; // SIGDN_FILESYSPATH
            dialog.GetResult(out var chosen);
            chosen.GetDisplayName(path, out var name);
            return name;
        }
        finally { Marshal.ReleaseComObject(dialog); }
    }

    [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHCreateItemFromParsingName(string path, IntPtr context, ref Guid kind, out IShellItem item);

    [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")] private class FileOpenDialog { }

    [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOpenDialog
    {
        [PreserveSig] int Show(IntPtr owner);
        void SetFileTypes(uint count, IntPtr types);
        void SetFileTypeIndex(uint index);
        void GetFileTypeIndex(out uint index);
        void Advise(IntPtr events, out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder(IShellItem item);
        void SetFolder(IShellItem item);
        void GetFolder(out IShellItem item);
        void GetCurrentSelection(out IShellItem item);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        void GetResult(out IShellItem item);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr context, ref Guid handler, ref Guid kind, out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
    }
}
