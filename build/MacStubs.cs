using System;
using System.Drawing;
using System.IO;
using Boku.Common;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace System.Windows.Forms
{
    public class Form
    {
        public static Form ActiveForm { get; } = new Form();
        public FormWindowState WindowState { get; set; } = FormWindowState.Normal;
        public IntPtr Handle { get; set; } = IntPtr.Zero;
        public string Text { get; set; } = "";
        public Point Location { get; set; } = Point.Empty;
        public Size Size { get; set; } = new Size(1280, 720);
        public Size ClientSize { get; set; } = new Size(1280, 720);
        public Size MaximumSize { get; set; } = new Size(2048, 2048);
        public bool TopMost { get; set; }
    }

    public enum FormWindowState
    {
        Normal,
        Minimized,
        Maximized,
    }

    public enum DialogResult
    {
        None,
        OK,
        Cancel,
        Yes,
        No,
    }

    public enum FormStartPosition
    {
        CenterParent,
        CenterScreen,
        WindowsDefaultLocation,
    }

    public enum ProgressBarStyle
    {
        Blocks,
        Marquee,
        Continuous,
    }

    public static class Cursor
    {
        public static void Show() { }
        public static void Hide() { }
    }

    public static class Application
    {
        private static volatile bool exitRequested;
        public static bool ExitRequested { get { return exitRequested; } }
        public static void Exit() { exitRequested = true; }
        public static void Run(Form form) { }
        public static void DoEvents() { }
    }

    public static class Clipboard
    {
        public static void SetText(string text) { }
        public static bool ContainsText() => false;
        public static string GetText() => "";
    }

    public static class SystemInformation
    {
        public static bool MouseButtonsSwapped => false;
    }

    public enum MessageBoxButtons
    {
        OK,
        OKCancel,
        YesNo,
        YesNoCancel,
    }

    public enum MessageBoxIcon
    {
        None,
        Error,
        Warning,
        Information,
        Question,
        Asterisk,
    }

    public enum MessageBoxDefaultButton
    {
        Button1,
        Button2,
        Button3,
    }

    public static class MessageBox
    {
        public static DialogResult Show(string text) => DialogResult.OK;
        public static DialogResult Show(string text, string caption) => DialogResult.OK;
        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons) => DialogResult.OK;
        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon) => DialogResult.OK;
        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton) => DialogResult.OK;
    }

    public class OpenFileDialog
    {
        public bool Multiselect { get; set; }
        public string DefaultExt { get; set; } = "";
        public string Filter { get; set; } = "";
        public string[] FileNames { get; set; } = Array.Empty<string>();
        public string[] SafeFileNames { get; set; } = Array.Empty<string>();
        public DialogResult ShowDialog() => DialogResult.Cancel;
    }

    public class SaveFileDialog : IDisposable
    {
        public string DefaultExt { get; set; } = "";
        public string Filter { get; set; } = "";
        public bool AddExtension { get; set; }
        public bool RestoreDirectory { get; set; }
        public string Title { get; set; } = "";
        public string InitialDirectory { get; set; } = "";
        public string FileName { get; set; } = "";
        public DialogResult ShowDialog() => DialogResult.Cancel;
        public void Dispose() { }
    }
}

namespace Boku
{
    public class XNAControl
    {
        public static XNAControl Instance;
        public static GraphicsDevice Device;
        public static ContentManager ContentManager;

        public bool Focused => true;
        public IntPtr Handle => IntPtr.Zero;
        public Rectangle ClientRectangle => new Rectangle(0, 0, Width, Height);
        public Size ClientSize => new Size(Width, Height);

        private static int Width => Device?.Viewport.Width ?? 1280;
        private static int Height => Device?.Viewport.Height ?? 720;
    }

    public class MainForm : System.Windows.Forms.Form
    {
        public static MainForm Instance { get; } = new MainForm();
    }

    public class WinKeyboard
    {
        public KeyboardInput.KeyboardCharEvent CharacterEntered;
        public KeyboardInput.KeyboardKeyEvent KeyPressed;
        public KeyboardInput.KeyboardKeyEvent KeyReleased;

        public WinKeyboard(MainForm form) { }
    }

    public static class StartupForm
    {
        public static System.Windows.Forms.Form ActiveForm { get; } = new System.Windows.Forms.Form();

        public static void Startup() { }
        public static void Shutdown() { }
        public static void SetStatusText(string text) { }
        public static void EnableCancelButton(bool enabled) { }
        public static void SetProgressStyle(System.Windows.Forms.ProgressBarStyle style) { }
    }

    public static class LevelPackage
    {
        public static string importsPath = "Imports";
        public static string ExportsPath => "Exports";
        public static void DebugPrint(string text) { }
        public static bool Initialize(BokuShared.CmdLine cmdLine) => true;
        public static bool ImportAllLevels(object levels) => true;

        public static void ExportLevel(
            System.Collections.Generic.List<string> levelFiles,
            System.Collections.Generic.List<string> stuffFiles,
            System.Collections.Generic.List<string> thumbnailFiles,
            System.Collections.Generic.List<string> screenshotFiles,
            System.Collections.Generic.List<string> terrainFiles,
            string fileName,
            Stream outStream) { }

        public static string CreateExportFilenameWithoutExtension(string levelTitle, string levelCreator) => levelTitle;
    }
}

namespace Boku.Programming
{
    public static class Print
    {
        public static void PrintProgramming() { }
        public static void PrintProgramming(Boku.Base.GameActor actor) { }
        public static void PrintActorProgramming(TextWriter tw, Boku.Base.GameActor actor) { }
        public static void SerializeActorProgramming(TextWriter tw, Boku.Base.GameActor actor) { }
    }
}

namespace MicrobitNeedDriverDlg
{
    public class MicrobitNeedDriverDlgForm
    {
        public System.Windows.Forms.FormStartPosition StartPosition { get; set; }

        public System.Windows.Forms.DialogResult ShowModal(
            string title,
            string message,
            string linkLabel,
            string cancelLabel,
            string installLabel,
            System.Windows.Forms.Form parent)
        {
            return System.Windows.Forms.DialogResult.Cancel;
        }
    }
}

namespace TouchHook { }

namespace Boku.Common
{
    public class Touch
    {
        public int fingerId;
        public Microsoft.Xna.Framework.Vector2 position;
        public Microsoft.Xna.Framework.Vector2 deltaPosition;
        public float deltaTime;
        public TouchPhase phase;
    }

    public enum TouchPhase
    {
        Began,
        Moved,
        Stationary,
        Ended,
    }

    public static class Input
    {
        public static Touch[] touches = Array.Empty<Touch>();
        public static void Init() { }
        public static void Update() { }
        public static void ClearEvents() { }
    }
}
