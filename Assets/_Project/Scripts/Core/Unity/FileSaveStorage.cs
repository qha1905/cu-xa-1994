using System.IO;
using System.Text;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Production ISaveStorage writing UTF-8 JSON files under Application.persistentDataPath/saves.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _directoryPath;

        public FileSaveStorage(string subFolder = "saves")
        {
            _directoryPath = Path.Combine(Application.persistentDataPath, subFolder);
        }

        public void Write(string slotName, string content)
        {
            if (!Directory.Exists(_directoryPath))
            {
                Directory.CreateDirectory(_directoryPath);
            }

            File.WriteAllText(GetSlotPath(slotName), content ?? string.Empty, Encoding.UTF8);
        }

        public bool TryRead(string slotName, out string content)
        {
            string path = GetSlotPath(slotName);
            if (!File.Exists(path))
            {
                content = null;
                return false;
            }

            content = File.ReadAllText(path, Encoding.UTF8);
            return true;
        }

        public bool Exists(string slotName)
        {
            return File.Exists(GetSlotPath(slotName));
        }

        public void Delete(string slotName)
        {
            string path = GetSlotPath(slotName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private string GetSlotPath(string slotName)
        {
            string safeName = string.IsNullOrWhiteSpace(slotName) ? SaveSystem.DefaultSlot : slotName.Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                safeName = safeName.Replace(invalid, '_');
            }
            return Path.Combine(_directoryPath, safeName + ".json");
        }
    }
}
