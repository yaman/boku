// Copyright (c) Microsoft Corporation.
// Licensed under the MIT license.


using System;
using System.Collections.Generic;
using System.Diagnostics;
#if KODU_SKIA
using System.IO;
using SkiaSharp;
#elif !NETFX_CORE
using System.Drawing;
using System.Drawing.Imaging;
#endif
using System.Text;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Boku.Common
{

#if NETFX_CORE
    /// <summary>
    /// Empty placeholder class until we can figure out how to make this work for store builds.
    /// </summary>
    public class SystemFont
    {
    }
#elif KODU_SKIA
    /// <summary>
    /// Simple wrapper for a system Font class that
    /// helps it act more like SpriteFonts.  SkiaSharp backend.
    /// </summary>
    public class SystemFont : IDisposable
    {
        string familyName;
        float emSize;
        FontStyle style;
        SKTypeface typeface;
        SKFont font;

        public string Name
        {
            get { return familyName; }
        }

        public float Size
        {
            get { return emSize; }
        }

        public FontStyle Style
        {
            get { return style; }
        }

        public SKTypeface Typeface
        {
            get { return typeface; }
        }

        public SKFont SkFont
        {
            get { return font; }
        }

        /// <summary>
        /// GDI+'s DrawString adds padding at the beginning and end of a rendered
        /// string based on font size.  Skia adds none, so nothing to compensate.
        /// </summary>
        public float Padding
        {
            get { return 0.0f; }
        }

        public int LineSpacing
        {
            get
            {
                SKFontMetrics metrics = font.Metrics;
                return (int)(metrics.Descent - metrics.Ascent);
            }
        }

        public SystemFont(string familyName, float emSize, FontStyle style = FontStyle.Regular)
        {
            this.familyName = familyName;
            this.emSize = emSize;
            this.style = style;

            SKFontStyleWeight weight = (style & FontStyle.Bold) != 0 ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal;
            SKFontStyleSlant slant = (style & FontStyle.Italic) != 0 ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright;

            typeface = FontLookup.Resolve(familyName, weight, slant);

            // GDI+ sizes are in points at 96 dpi.  Skia sizes are in pixels.
            font = new SKFont(typeface, emSize * 96.0f / 72.0f);
            font.Edging = SKFontEdging.Antialias;
        }

        public void Dispose()
        {
            if (font != null)
            {
                font.Dispose();
                font = null;
            }
            if (typeface != null)
            {
                typeface.Dispose();
                typeface = null;
            }
        }

        /// <summary>
        /// Returns the actual size of the rendered string without padding.
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public Vector2 MeasureString(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Vector2.Zero;
            }

            SKFontMetrics metrics = font.Metrics;
            float width = font.MeasureText(text);
            float height = metrics.Descent - metrics.Ascent;

            return new Vector2(width - 2.0f * Padding, height);
        }   // end of MeasureString()

    }   // end of class SystemFont

    /// <summary>
    /// Maps Windows font family names to fonts that exist on the current
    /// system.  Calibri is the only one the UI depends on and macOS does not
    /// ship it, so a metric-compatible Carlito is bundled with the app.
    /// </summary>
    public static class FontLookup
    {
        static readonly Dictionary<string, string> bundled = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Calibri", "Fonts/Carlito-Regular.ttf" },
            { "Calibri Bold", "Fonts/Carlito-Bold.ttf" },
        };

        public static SKTypeface Resolve(string familyName, SKFontStyleWeight weight, SKFontStyleSlant slant)
        {
            string key = familyName;
            if (weight == SKFontStyleWeight.Bold)
            {
                key += " Bold";
            }

            string file;
            if (bundled.TryGetValue(key, out file))
            {
                string path = Path.Combine(AppContext.BaseDirectory, file);
                if (File.Exists(path))
                {
                    SKTypeface bundledFace = SKTypeface.FromFile(path);
                    if (bundledFace != null)
                    {
                        return bundledFace;
                    }
                }
            }

            return SKTypeface.FromFamilyName(familyName, weight, SKFontStyleWidth.Normal, slant)
                ?? SKTypeface.Default;
        }
    }   // end of class FontLookup
#else
    /// <summary>
    /// Simple wrapper for a System Font class that
    /// helps it act more like SpriteFonts.
    /// </summary>
    public class SystemFont
    {
        Font font;
        float padding;

        public Font Font
        {
            get { return font; }
        }

        /// <summary>
        /// graphics.DrawString adds padding at the beginning and end of a rendered
        /// string based on font size.  This is just one end, not the sum of both ends.
        /// </summary>
        public float Padding
        {
            get
            {
                if (padding == 0)
                {
                    Graphics graphics = SysFont.Graphics;

                    StringFormat format = new StringFormat(StringFormatFlags.MeasureTrailingSpaces);
                    SizeF m = graphics.MeasureString("M", font, PointF.Empty, format);
                    SizeF mm = graphics.MeasureString("MM", font, PointF.Empty, format);

                    padding = Math.Max(0.0f, (2.0f * m.Width - mm.Width) / 2.0f);
                }
                return padding;
            }
        }

        public int LineSpacing
        {
            get { return (int)font.GetHeight(); }
        }

        public SystemFont(string familyName, float emSize, System.Drawing.FontStyle style = FontStyle.Regular)
        {
            font = new Font(familyName, emSize, style);
        }

        /// <summary>
        /// Returns the actual size of the rendered string without padding.
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public Vector2 MeasureString(string text)
        {
            Graphics graphics = SysFont.Graphics;
            Vector2 result = Vector2.Zero;

            StringFormat format = new StringFormat(StringFormatFlags.MeasureTrailingSpaces);
            SizeF size = graphics.MeasureString(text, font, PointF.Empty, format);
            result = new Vector2(size.Width, size.Height);

            // Remove padding.
            result.X -= 2.0f * Padding;

            return result;
        }   // end of MeasureString()

    }   // end of class SystemFont
#endif
}   // end of namespace Boku.Common
