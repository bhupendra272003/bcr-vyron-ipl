using System;
using System.IO;
using UnityEngine;
using BCR.IPL.Data;

namespace BCR.IPL.SaveSystem
{
    public static class CareerSaveService
    {
        static string PathName => Path.Combine(Application.persistentDataPath, "bcr_ipl_career.json");
        static string TempName => PathName + ".tmp";
        static string BackupName => PathName + ".bak";

        public static void Save(CareerSave save)
        {
            if (save == null) return;

            var directory = Path.GetDirectoryName(PathName);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(TempName, JsonUtility.ToJson(save, true));

            if (File.Exists(PathName))
            {
                if (File.Exists(BackupName))
                    File.Delete(BackupName);
                File.Copy(PathName, BackupName, true);
            }

            try
            {
                if (File.Exists(PathName))
                    File.Delete(PathName);
                File.Move(TempName, PathName);
            }
            catch
            {
                if (!File.Exists(PathName) && File.Exists(BackupName))
                    File.Copy(BackupName, PathName, true);
                throw;
            }

            // The primary save is now in place. A leftover backup is safe to remove.
            if (File.Exists(BackupName))
            {
                try { File.Delete(BackupName); }
                catch (Exception e) { Debug.LogWarning("Could not remove old career backup: " + e.Message); }
            }
        }

        public static CareerSave Load()
        {
            var save = TryRead(PathName);
            if (save != null) return save;

            save = TryRead(BackupName);
            if (save != null)
            {
                RestorePrimary(BackupName);
                return save;
            }

            save = TryRead(TempName);
            if (save != null)
            {
                RestorePrimary(TempName);
                return save;
            }

            return null;
        }

        static CareerSave TryRead(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                return JsonUtility.FromJson<CareerSave>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Career save candidate could not be read (" + Path.GetFileName(path) + "): " + e.Message);
                return null;
            }
        }

        static void RestorePrimary(string source)
        {
            try { File.Copy(source, PathName, true); }
            catch (Exception e) { Debug.LogWarning("Career save recovery succeeded in memory but could not restore primary file: " + e.Message); }
        }

        public static void Delete()
        {
            if (File.Exists(PathName)) File.Delete(PathName);
            if (File.Exists(TempName)) File.Delete(TempName);
            if (File.Exists(BackupName)) File.Delete(BackupName);
        }
    }
}