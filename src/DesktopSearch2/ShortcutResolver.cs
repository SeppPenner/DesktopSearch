// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ShortcutResolver.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to read the target path of a Windows shortcut file.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace DesktopSearch2;

/// <summary>
/// A class to read the target path of a Windows shortcut file (*.lnk).
/// </summary>
/// <remarks>
/// This uses the shell link COM interfaces directly instead of a COM reference to the Windows Script Host
/// object model. A COM reference would require the ResolveComReference MSBuild task, which is only available
/// in the .NET Framework version of MSBuild and therefore breaks dotnet build and dotnet publish.
/// </remarks>
public static class ShortcutResolver
{
    /// <summary>
    /// The maximum path length used for the target path buffer.
    /// </summary>
    private const int MaxPath = 260;

    /// <summary>
    /// The storage mode used to open the shortcut file for reading (STGM_READ).
    /// </summary>
    private const int StgmRead = 0x00000000;

    /// <summary>
    /// The flags used to retrieve the shortcut target path, zero means the resolved long path.
    /// </summary>
    private const uint SlgpDefault = 0x00000000;

    /// <summary>
    /// Gets the target path of the given shortcut file.
    /// </summary>
    /// <param name="shortcutPath">The path of the shortcut file.</param>
    /// <returns>The target path of the shortcut or an empty string if it could not be determined.</returns>
    public static string GetTargetPath(string? shortcutPath)
    {
        if (string.IsNullOrWhiteSpace(shortcutPath))
        {
            return string.Empty;
        }

        object? shellLink = null;

        try
        {
            shellLink = new ShellLink();
            ((IPersistFile)shellLink).Load(shortcutPath, StgmRead);
            var targetPath = new StringBuilder(MaxPath);
            ((IShellLinkW)shellLink).GetPath(targetPath, targetPath.Capacity, out _, SlgpDefault);
            return targetPath.ToString();
        }
        catch (COMException)
        {
            return string.Empty;
        }
        catch (IOException)
        {
            // The shortcut file itself is missing or cannot be opened, the marshaller maps this to an IO exception.
            return string.Empty;
        }
        catch (UnauthorizedAccessException)
        {
            return string.Empty;
        }
        finally
        {
            if (shellLink is not null)
            {
                Marshal.FinalReleaseComObject(shellLink);
            }
        }
    }

    /// <summary>
    /// The shell link class (CLSID_ShellLink).
    /// </summary>
    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    [ClassInterface(ClassInterfaceType.None)]
    private class ShellLink
    {
    }

    /// <summary>
    /// The Unicode shell link interface (IShellLinkW). All members need to be declared to keep the virtual
    /// method table layout intact, even though only <see cref="GetPath"/> is used.
    /// </summary>
    [ComImport]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        /// <summary>
        /// Gets the path of the shortcut target.
        /// </summary>
        /// <param name="file">The buffer that receives the target path.</param>
        /// <param name="maxPath">The size of the buffer in characters.</param>
        /// <param name="findData">The file information of the shortcut target.</param>
        /// <param name="flags">The flags that control the returned path.</param>
        void GetPath([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int maxPath, out Win32FindDataW findData, uint flags);

        /// <summary>
        /// Gets the item identifier list of the shortcut target.
        /// </summary>
        /// <param name="idList">The item identifier list.</param>
        void GetIdList(out nint idList);

        /// <summary>
        /// Sets the item identifier list of the shortcut target.
        /// </summary>
        /// <param name="idList">The item identifier list.</param>
        void SetIdList(nint idList);

        /// <summary>
        /// Gets the description of the shortcut.
        /// </summary>
        /// <param name="name">The buffer that receives the description.</param>
        /// <param name="maxName">The size of the buffer in characters.</param>
        void GetDescription([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int maxName);

        /// <summary>
        /// Sets the description of the shortcut.
        /// </summary>
        /// <param name="name">The description.</param>
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);

        /// <summary>
        /// Gets the working directory of the shortcut.
        /// </summary>
        /// <param name="directory">The buffer that receives the working directory.</param>
        /// <param name="maxPath">The size of the buffer in characters.</param>
        void GetWorkingDirectory([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder directory, int maxPath);

        /// <summary>
        /// Sets the working directory of the shortcut.
        /// </summary>
        /// <param name="directory">The working directory.</param>
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string directory);

        /// <summary>
        /// Gets the command line arguments of the shortcut.
        /// </summary>
        /// <param name="arguments">The buffer that receives the arguments.</param>
        /// <param name="maxArguments">The size of the buffer in characters.</param>
        void GetArguments([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder arguments, int maxArguments);

        /// <summary>
        /// Sets the command line arguments of the shortcut.
        /// </summary>
        /// <param name="arguments">The arguments.</param>
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);

        /// <summary>
        /// Gets the hot key of the shortcut.
        /// </summary>
        /// <param name="hotkey">The hot key.</param>
        void GetHotkey(out short hotkey);

        /// <summary>
        /// Sets the hot key of the shortcut.
        /// </summary>
        /// <param name="hotkey">The hot key.</param>
        void SetHotkey(short hotkey);

        /// <summary>
        /// Gets the show command of the shortcut.
        /// </summary>
        /// <param name="showCommand">The show command.</param>
        void GetShowCmd(out int showCommand);

        /// <summary>
        /// Sets the show command of the shortcut.
        /// </summary>
        /// <param name="showCommand">The show command.</param>
        void SetShowCmd(int showCommand);

        /// <summary>
        /// Gets the icon location of the shortcut.
        /// </summary>
        /// <param name="iconPath">The buffer that receives the icon path.</param>
        /// <param name="maxPath">The size of the buffer in characters.</param>
        /// <param name="iconIndex">The index of the icon.</param>
        void GetIconLocation([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder iconPath, int maxPath, out int iconIndex);

        /// <summary>
        /// Sets the icon location of the shortcut.
        /// </summary>
        /// <param name="iconPath">The icon path.</param>
        /// <param name="iconIndex">The index of the icon.</param>
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string iconPath, int iconIndex);

        /// <summary>
        /// Sets the relative path of the shortcut target.
        /// </summary>
        /// <param name="relativePath">The relative path.</param>
        /// <param name="reserved">A reserved value, must be zero.</param>
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string relativePath, uint reserved);

        /// <summary>
        /// Resolves the shortcut target, searching for it if needed.
        /// </summary>
        /// <param name="windowHandle">The handle of the window used for any user interface.</param>
        /// <param name="flags">The flags that control the resolution.</param>
        void Resolve(nint windowHandle, uint flags);

        /// <summary>
        /// Sets the path of the shortcut target.
        /// </summary>
        /// <param name="file">The target path.</param>
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }

    /// <summary>
    /// The file information returned by <see cref="IShellLinkW.GetPath"/> (WIN32_FIND_DATAW).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Win32FindDataW
    {
        /// <summary>
        /// The file attributes.
        /// </summary>
        public uint FileAttributes;

        /// <summary>
        /// The creation time.
        /// </summary>
        public FILETIME CreationTime;

        /// <summary>
        /// The last access time.
        /// </summary>
        public FILETIME LastAccessTime;

        /// <summary>
        /// The last write time.
        /// </summary>
        public FILETIME LastWriteTime;

        /// <summary>
        /// The high order part of the file size.
        /// </summary>
        public uint FileSizeHigh;

        /// <summary>
        /// The low order part of the file size.
        /// </summary>
        public uint FileSizeLow;

        /// <summary>
        /// The first reserved value.
        /// </summary>
        public uint Reserved0;

        /// <summary>
        /// The second reserved value.
        /// </summary>
        public uint Reserved1;

        /// <summary>
        /// The file name.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxPath)]
        public string FileName;

        /// <summary>
        /// The alternate file name in the 8.3 format.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)]
        public string AlternateFileName;
    }
}
