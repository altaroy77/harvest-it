using System;
using System.IO;
using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmSave : IDisposable
    {
        private readonly string path;
        private readonly FileStream writer;

        internal bool CanWrite => writer != null;

        internal static string DefaultDirectory
        {
            get
            {
                string directory = Application.persistentDataPath;
                return Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor
                    ? Path.Combine(Path.GetDirectoryName(directory), "Wheat Harvest")
                    : directory;
            }
        }

        internal FarmSave(string directory)
        {
            path = Path.Combine(directory, "farm.json");
            try
            {
                Directory.CreateDirectory(directory);
                writer = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning("Cannot open farm save for writing: " + error.Message);
            }
        }

        internal FarmState Load()
        {
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
            {
                if (!File.Exists(candidate))
                    continue;
                try
                {
                    FarmState state = JsonUtility.FromJson<FarmState>(File.ReadAllText(candidate));
                    state?.Upgrade();
                    if (state != null && state.IsValid())
                        return state;
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException
                    || error is ArgumentException || error is FormatException)
                {
                    Debug.LogWarning("Cannot read farm save: " + error.Message);
                }
            }
            return new FarmState();
        }

        internal bool Write(FarmState state)
        {
            if (!CanWrite)
                return false;
            string staging = path + ".tmp";
            try
            {
                File.WriteAllText(staging, JsonUtility.ToJson(state.ForSave()));
                if (File.Exists(path))
                    File.Replace(staging, path, path + ".bak");
                else
                    File.Move(staging, path);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning("Cannot write farm save: " + error.Message);
                return false;
            }
        }

        public void Dispose() => writer?.Dispose();
    }
}
