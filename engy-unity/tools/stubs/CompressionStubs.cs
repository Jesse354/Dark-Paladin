// Compile-only stub of System.IO.Compression used by the editor build script.
// Unity's editor profile supplies the real assembly. Outside Assets.
namespace System.IO.Compression
{
    public static class ZipFile
    {
        public static void CreateFromDirectory(string sourceDirectoryName, string destinationArchiveFileName, CompressionLevel compressionLevel, bool includeBaseDirectory) { }
    }
}
