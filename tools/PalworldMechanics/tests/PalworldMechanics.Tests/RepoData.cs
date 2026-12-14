using PalworldMechanics.Data;

namespace PalworldMechanics.Tests;

/// <summary>測試用的 <c>data/palworld/</c>（版本控制內的解讀後資料，遊戲版本 1.0.5.102999）。</summary>
internal static class RepoData
{
    private static readonly Lazy<PalworldDataset> Cached = new(() => PalworldDataset.Load(DataDirectory));

    public static PalworldDataset Dataset => Cached.Value;

    public static string DataDirectory
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, ".git")) && !File.Exists(Path.Combine(dir.FullName, ".git")))
            {
                dir = dir.Parent;
            }

            return dir is null
                ? throw new DirectoryNotFoundException("找不到倉庫根目錄（.git）。")
                : Path.Combine(dir.FullName, "data", "palworld");
        }
    }
}
