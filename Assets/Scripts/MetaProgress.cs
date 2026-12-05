using System;
using System.IO;
using UnityEngine;

namespace Yonkers
{
    [Serializable]
    public class MetaData
    {
        public int scrap;
        public int supplyRank;
        public int gunneryRank;
        public int bestWave;
        public int runs;
    }

    public class MetaProgress
    {
        public MetaData data = new MetaData();

        public int scrap { get { return data.scrap; } set { data.scrap = value; } }
        public int supplyRank { get { return data.supplyRank; } set { data.supplyRank = value; } }
        public int gunneryRank { get { return data.gunneryRank; } set { data.gunneryRank = value; } }
        public int bestWave { get { return data.bestWave; } set { data.bestWave = value; } }
        public int runs { get { return data.runs; } set { data.runs = value; } }

        static string FilePath
        {
            get { return Path.Combine(Application.persistentDataPath, "yonkers_meta.json"); }
        }

        public static MetaProgress Load()
        {
            var meta = new MetaProgress();
            try
            {
                if (File.Exists(FilePath))
                {
                    MetaData loaded = JsonUtility.FromJson<MetaData>(File.ReadAllText(FilePath));
                    if (loaded != null) meta.data = loaded;
                }
            }
            catch (Exception)
            {
                meta.data = new MetaData();
            }
            meta.data.supplyRank = Mathf.Clamp(meta.data.supplyRank, 0, 3);
            meta.data.gunneryRank = Mathf.Clamp(meta.data.gunneryRank, 0, 3);
            if (meta.data.scrap < 0) meta.data.scrap = 0;
            return meta;
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data));
            }
            catch (Exception)
            {
                // A failed save should not take the run down with it.
            }
        }
    }
}
