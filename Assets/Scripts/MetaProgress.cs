using System;
using System.IO;
using UnityEngine;

namespace Yonkers
{
    [Serializable]
    public class FactionSlot
    {
        public string name;
        public int claimed;
    }

    [Serializable]
    public class MetaData
    {
        public int scrap;
        public int supplyRank;
        public int gunneryRank;
        public int bestWave;
        public int runs;
        public int profile;
        public int faction = -1;
        public FactionSlot[] slots;
        public float volume = 0.8f;
        public int volumeSet;
        public int mapPreset;
        public int mapSeed;
    }

    public class MetaProgress
    {
        public MetaData data = new MetaData();

        public int scrap { get { return data.scrap; } set { data.scrap = value; } }
        public int supplyRank { get { return data.supplyRank; } set { data.supplyRank = value; } }
        public int gunneryRank { get { return data.gunneryRank; } set { data.gunneryRank = value; } }
        public int bestWave { get { return data.bestWave; } set { data.bestWave = value; } }
        public int runs { get { return data.runs; } set { data.runs = value; } }
        public int faction { get { return data.faction; } set { data.faction = value; } }
        public float volume { get { return data.volume; } set { data.volume = value; } }
        public int mapPreset { get { return data.mapPreset; } set { data.mapPreset = value; } }
        public int mapSeed { get { return data.mapSeed; } set { data.mapSeed = value; } }
        public bool HasProfile { get { return data.profile == 1 && data.faction >= 0 && data.faction < FactionCatalog.Count; } }

        public static bool FileExists()
        {
            return File.Exists(FilePath);
        }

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
            if (meta.data.volumeSet == 0 || meta.data.volume <= 0f) meta.data.volume = 0.8f;
            meta.data.volume = Mathf.Clamp(meta.data.volume, 0.05f, 1f);
            meta.EnsureSlots();
            return meta;
        }

        public void EnsureSlots()
        {
            var next = new FactionSlot[FactionCatalog.Count];
            for (int i = 0; i < next.Length; i++)
            {
                next[i] = new FactionSlot();
                next[i].name = FactionCatalog.Name(i);
                if (data.slots != null && i < data.slots.Length && data.slots[i] != null)
                {
                    next[i].claimed = data.slots[i].claimed;
                    if (!string.IsNullOrEmpty(data.slots[i].name)) next[i].name = data.slots[i].name;
                }
            }
            data.slots = next;
            if (data.faction < -1 || data.faction >= FactionCatalog.Count) data.faction = -1;
        }

        public void ChooseFaction(int index)
        {
            if (index < 0 || index >= FactionCatalog.Count) return;
            EnsureSlots();
            data.profile = 1;
            data.faction = index;
            for (int i = 0; i < data.slots.Length; i++)
                data.slots[i].claimed = i == index ? 1 : data.slots[i].claimed;
            data.slots[index].claimed = 1;
            data.slots[index].name = FactionCatalog.Name(index);
            Save();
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
