// Copyright (c) Microsoft Corporation.
// Licensed under the MIT license.

namespace Boku.Common
{
    /// <summary>
    /// Replacement for System.Drawing.FontStyle on platforms without GDI+.
    /// Values match the GDI+ enum so the rest of the code reads the same.
    /// </summary>
    [System.Flags]
    public enum FontStyle
    {
        Regular = 0,
        Bold = 1,
        Italic = 2,
        Underline = 4,
        Strikeout = 8,
    }
}
