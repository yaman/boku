using System;
using System.IO;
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

            game = new BokuGame();
            game.Initialize();
            game.LoadContent();
            game.BeginRun();
        }

        protected override void Update(GameTime gameTime)
        {
            game?.Update();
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
        }
    }
}
