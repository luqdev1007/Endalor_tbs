using System.IO;
using _Project.Develop.Runtime.Infrastructure.DataManagement.Repository;
using UnityEditor;
using UnityEngine;

namespace _Project.Develop.Editor
{
    public static class DeleteSavesMenu
    {
        private const string MENU_PATH = "Tools/ArcherDefense/Delete Saves";

        [MenuItem(MENU_PATH)]
        private static void DeleteSaves()
        {
            string folderPath = LocalDataRepository.FolderPath;

            if (Directory.Exists(folderPath) == false)
            {
                Debug.Log($"No saves to delete: {folderPath}");
                return;
            }

            if (EditorUtility.DisplayDialog("Delete saves", $"Delete all saves in\n{folderPath}?", "Delete", "Cancel") == false)
                return;

            Directory.Delete(folderPath, recursive: true);
            Debug.Log($"Saves deleted: {folderPath}");
        }
    }
}
