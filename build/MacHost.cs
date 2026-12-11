using System;
using System.IO;
using System.Runtime.InteropServices;
using Boku.Common;
using BokuShared;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Boku
{
    public class MacContentManager : ContentManager
    {
        public MacContentManager(IServiceProvider services, string rootDirectory)
            : base(services, rootDirectory)
        {
        }

        protected override Stream OpenStream(string assetName)
        {
            assetName = assetName.Replace('\\', '/');

            // Windows and macOS file systems are case insensitive by default,
            // so Kodu's content paths mix case freely.  Resolve that here.
            string[] candidates =
            {
                Path.Combine(RootDirectory, assetName + ".xnb"),
                Path.Combine(RootDirectory, "Content", assetName + ".xnb"),
            };

            foreach (string candidate in candidates)
            {
                string hit = ResolveIgnoreCase(candidate);
                if (hit != null)
                {
                    return File.OpenRead(hit);
                }
            }

            return base.OpenStream(assetName);
        }

        static string ResolveIgnoreCase(string fullPath)
        {
            if (File.Exists(fullPath))
            {
                return fullPath;
            }

            string root = Path.GetPathRoot(fullPath);
            string[] parts = fullPath.Substring(root.Length).Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);

            string current = root;
            foreach (string part in parts)
            {
                if (!Directory.Exists(current))
                {
                    return null;
                }

                string next = Path.Combine(current, part);
                if (Directory.Exists(next) || File.Exists(next))
                {
                    current = next;
                    continue;
                }

                string match = null;
                foreach (string entry in Directory.EnumerateFileSystemEntries(current))
                {
                    if (string.Equals(Path.GetFileName(entry), part, StringComparison.OrdinalIgnoreCase))
                    {
                        match = entry;
                        break;
                    }
                }

                if (match == null)
                {
                    return null;
                }
                current = match;
            }

            return File.Exists(current) ? current : null;
        }
    }

    internal static class MacDockIcon
    {
        private const string ObjC = "/usr/lib/libobjc.A.dylib";

        [DllImport(ObjC)] private static extern IntPtr objc_getClass(string name);
        [DllImport(ObjC)] private static extern IntPtr sel_registerName(string name);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr MsgSend(IntPtr receiver, IntPtr selector);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr MsgSendPtr(IntPtr receiver, IntPtr selector, IntPtr arg);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern void MsgSendVoid(IntPtr receiver, IntPtr selector, IntPtr arg);
        [DllImport(ObjC, EntryPoint = "objc_msgSend", CharSet = CharSet.Ansi)] private static extern IntPtr MsgSendStr(IntPtr receiver, IntPtr selector, string arg);

        /// <summary>
        /// Set NSApp.applicationIconImage from an .icns file so the running
        /// process keeps the Boku Dock icon instead of the generic app icon.
        /// </summary>
        public static void Set(string iconPath)
        {
            try
            {
                IntPtr app = MsgSend(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
                IntPtr nsString = MsgSendStr(objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), iconPath);
                IntPtr image = MsgSendPtr(
                    MsgSend(objc_getClass("NSImage"), sel_registerName("alloc")),
                    sel_registerName("initWithContentsOfFile:"),
                    nsString);
                if (app != IntPtr.Zero && image != IntPtr.Zero)
                {
                    MsgSendVoid(app, sel_registerName("setApplicationIconImage:"), image);
                }
            }
            catch
            {
                // Not fatal; the bundle icon is still used if this fails.
            }
        }
    }

    public class MacGame : Game
    {
        private readonly GraphicsDeviceManager graphics;
        private BokuGame game;

        public MacGame()
        {
            graphics = new GraphicsDeviceManager(this)
            {
                PreferredBackBufferWidth = 1280,
                PreferredBackBufferHeight = 720,
            };
            Content.RootDirectory = AppContext.BaseDirectory;
            IsMouseVisible = true;
            Window.AllowUserResizing = true;
            Window.Title = "Kodu";
        }

        protected override void Initialize()
        {
            XNAControl.Instance = new XNAControl();
            XNAControl.Device = GraphicsDevice;
            XNAControl.ContentManager = new MacContentManager(Services, AppContext.BaseDirectory);
            base.Initialize();

            string iconPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Resources", "AppIcon.icns"));
            if (File.Exists(iconPath))
            {
                MacDockIcon.Set(iconPath);
            }

            game = new BokuGame();
            game.Initialize();
            game.LoadContent();
            game.BeginRun();

            // The Windows input layer gets printable characters from WM_CHAR.
            // MonoGame delivers them through GameWindow.TextInput instead, so
            // forward them to the same handler the dialogs already use.
            Window.TextInput += OnTextInput;
        }

        private void OnTextInput(object sender, TextInputEventArgs e)
        {
            if (game != null && game.winKeyboard != null && game.winKeyboard.CharacterEntered != null)
            {
                game.winKeyboard.CharacterEntered(e.Character);
            }
        }

        protected override void Update(GameTime gameTime)
        {
            game?.Update();
            if (System.Windows.Forms.Application.ExitRequested)
            {
                Exit();
            }
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            game?.Draw();
            base.Draw(gameTime);
        }
    }

    public static class MacProgram
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Program2.CmdLine = new CmdLine(args);
            Program2.ThisVersion = typeof(MacProgram).Assembly.GetName().Version ?? new Version(1, 6, 18, 0);
            Program2.SiteOptions = SiteOptions.CreateDefault();
            Storage4.StartupDir = AppContext.BaseDirectory;
            Storage4.Init();
            Unicode.Init();

            using (var game = new MacGame())
            {
                game.Run();
            }

            // Some game subsystems leave foreground threads alive; the CLR would
            // otherwise wait forever in ThreadStore::WaitForOtherThreads() after
            // the window closes.  Terminate the process once the game loop ends.
            Environment.Exit(0);
        }
    }
}
