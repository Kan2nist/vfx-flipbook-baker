using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Kan2nist.VfxFlipbookBaker.Editor
{
    /// <summary>Assembles captured frames into a single grid sprite-sheet and writes it to disk as PNG.</summary>
    public static class FlipbookSheetBuilder
    {
        /// <summary>Square-ish column count: ceil(sqrt(N)).</summary>
        public static int ColumnsFor(int frameCount) => Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(frameCount)));

        /// <summary>
        /// Lay frames left-to-right, top-to-bottom into a <paramref name="columns"/>-wide grid.
        /// All frames must be <paramref name="cellSize"/> square. Empty cells stay transparent.
        /// </summary>
        public static Texture2D Build(IReadOnlyList<Texture2D> frames, int cellSize, int columns, out int rows)
        {
            rows = Mathf.CeilToInt(frames.Count / (float)columns);
            int sheetW = columns * cellSize;
            int sheetH = rows * cellSize;

            var sheet = new Texture2D(sheetW, sheetH, TextureFormat.RGBA32, false);
            sheet.SetPixels32(new Color32[sheetW * sheetH]); // clear to transparent

            for (int i = 0; i < frames.Count; i++)
            {
                int col = i % columns;
                int row = i / columns;
                int x = col * cellSize;
                int y = (rows - 1 - row) * cellSize; // row 0 on top (texture origin is bottom-left)
                sheet.SetPixels32(x, y, cellSize, cellSize, frames[i].GetPixels32());
            }

            sheet.Apply(false, false);
            return sheet;
        }

        /// <summary>Encode to PNG and write to <paramref name="assetPath"/>. Imports as a Sprite when under Assets/.</summary>
        public static void WritePng(Texture2D sheet, string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllBytes(assetPath, sheet.EncodeToPNG());

            if (!assetPath.Replace('\\', '/').StartsWith("Assets/"))
                return; // outside the AssetDatabase: leave the raw PNG file as-is

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.isReadable = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;

            var def = imp.GetDefaultPlatformTextureSettings();
            def.maxTextureSize = Mathf.Max(2048, Mathf.NextPowerOfTwo(Mathf.Max(sheet.width, sheet.height)));
            imp.SetPlatformTextureSettings(def);

            imp.SaveAndReimport();
        }
    }
}
