using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Develop.Runtime.Infrastructure.DataManagement.Repository
{
    public sealed class LocalDataRepository : IDataRepository
    {
        private const string FOLDER_NAME = "Saves";
        private const string SAVE_FILE_EXTENSION = "json";
        private const string TEMP_FILE_EXTENSION = "tmp";
        private const string BACKUP_FILE_EXTENSION = "bak";
        private const string CORRUPTED_FILE_EXTENSION = "corrupted";

        public static string FolderPath => Path.Combine(Application.persistentDataPath, FOLDER_NAME);

        public UniTask<string> ReadAsync(string key, CancellationToken cancellationToken)
        {
            string path = FullPathFor(key);

            if (File.Exists(path) == false)
                return UniTask.FromResult<string>(null);

            return UniTask.FromResult(File.ReadAllText(path));
        }

        public UniTask WriteAsync(string key, string content)
        {
            Directory.CreateDirectory(FolderPath);

            string path = FullPathFor(key);
            string tempPath = WithExtension(path, TEMP_FILE_EXTENSION);

            File.WriteAllText(tempPath, content);

            if (File.Exists(path))
                File.Replace(tempPath, path, WithExtension(path, BACKUP_FILE_EXTENSION));
            else
                File.Move(tempPath, path);

            return UniTask.CompletedTask;
        }

        public UniTask RemoveAsync(string key)
        {
            string path = FullPathFor(key);

            DeleteIfExists(path);
            DeleteIfExists(WithExtension(path, BACKUP_FILE_EXTENSION));
            DeleteIfExists(WithExtension(path, CORRUPTED_FILE_EXTENSION));

            return UniTask.CompletedTask;
        }

        public UniTask<bool> ExistsAsync(string key, CancellationToken cancellationToken)
        {
            string path = FullPathFor(key);

            return UniTask.FromResult(File.Exists(path) || File.Exists(WithExtension(path, BACKUP_FILE_EXTENSION)));
        }

        public UniTask<bool> RestoreBackupAsync(string key)
        {
            string path = FullPathFor(key);
            string backupPath = WithExtension(path, BACKUP_FILE_EXTENSION);

            if (File.Exists(backupPath) == false)
                return UniTask.FromResult(false);

            if (File.Exists(path))
            {
                string corruptedPath = WithExtension(path, CORRUPTED_FILE_EXTENSION);

                DeleteIfExists(corruptedPath);
                File.Move(path, corruptedPath);
            }

            File.Copy(backupPath, path);

            return UniTask.FromResult(true);
        }

        private static string FullPathFor(string key) =>
            WithExtension(Path.Combine(FolderPath, key), SAVE_FILE_EXTENSION);

        private static string WithExtension(string path, string extension) => path + "." + extension;

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
