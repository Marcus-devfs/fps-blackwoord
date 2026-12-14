using System.Collections.Generic;

namespace TheLastCounty
{
    public class InvItem
    {
        public string id, name, description; public bool isKey;
    }

    public class Inventory
    {
        public int AmmoReserve = 16;      // .45 ACP (pistol)
        public int Shells;                // 12-gauge (shotgun)
        public int RifleRounds;           // .30-06 (hunting rifle)
        public int Medkits = 1;
        public readonly List<InvItem> Items = new List<InvItem>();
        public readonly List<string> Docs = new List<string>();

        public bool HasKey(string id) { foreach (var i in Items) if (i.id == id) return true; return false; }
        public bool HasItem(string id) => HasKey(id);
        public string KeyName(string id) { foreach (var i in Items) if (i.id == id) return i.name; return id; }

        public void AddKey(string id, string name, string desc)
        {
            if (HasKey(id)) return;
            Items.Add(new InvItem { id = id, name = name, description = desc, isKey = true });
        }

        public void AddItem(string id, string name, string desc)
        {
            if (HasItem(id)) return;
            Items.Add(new InvItem { id = id, name = name, description = desc });
        }

        public void RemoveItem(string id) => Items.RemoveAll(i => i.id == id);

        public int CollectibleCount()
        {
            int n = 0;
            foreach (var d in Docs) { var doc = StoryContent.Doc(d); if (doc != null && doc.collectible) n++; }
            return n;
        }
    }
}
