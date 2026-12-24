using System.IO;

namespace GanimiKava.Meta
{
    public interface ISaveStorage
    {
        /// <summary>Null when there is no file.</summary>
        string ReadMain();
        string ReadBackup();
        /// <summary>The previous main file becomes the backup.</summary>
        void Write(string json);
        /// <summary>Moves an unreadable main file aside so it cannot overwrite a good backup.</summary>
        void SetAsideMain();
    }

    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string main, backup, temporary, corrupt;

        public FileSaveStorage(string folder, string fileName = "save.json")
        {
            Directory.CreateDirectory(folder);
            main = Path.Combine(folder, fileName);
            backup = main + ".bak";
            temporary = main + ".tmp";
            corrupt = main + ".corrupt";
        }

        public string ReadMain() => File.Exists(main) ? File.ReadAllText(main) : null;

        public string ReadBackup() => File.Exists(backup) ? File.ReadAllText(backup) : null;

        public void Write(string json)
        {
            File.WriteAllText(temporary, json);
            if (File.Exists(main))
            {
                File.Copy(main, backup, true);
                File.Delete(main);
            }
            // If the app dies here, the backup still holds the previous save.
            File.Move(temporary, main);
        }

        public void SetAsideMain()
        {
            if (!File.Exists(main)) return;
            File.Copy(main, corrupt, true);
            File.Delete(main);
        }
    }
}
