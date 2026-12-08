using System;
using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    // Authoring stores scene references in inspector-visible pairs. Gameplay indexes them once.
    [Serializable]
    internal sealed class SceneLookup<TKey,TValue> : ISerializationCallbackReceiver
    {
        [Serializable] struct Entry { public TKey key; public TValue value; }
        [SerializeField] List<Entry> entries=new();
        Dictionary<TKey,TValue> index;
        Dictionary<TKey,TValue> Index {
            get {
                if(index!=null)return index;
                index=new(entries.Count);
                foreach(var entry in entries)index[entry.key]=entry.value;
                return index;
            }
        }
        public TValue this[TKey key] {
            get=>Index[key];
            set {
                if(!Index.ContainsKey(key)){Add(key,value);return;}
                Index[key]=value;
                int i=entries.FindIndex(item=>EqualityComparer<TKey>.Default.Equals(item.key,key));
                entries[i]=new Entry{key=key,value=value};
            }
        }
        public Dictionary<TKey,TValue>.Enumerator GetEnumerator()=>Index.GetEnumerator();
        public bool TryGetValue(TKey key,out TValue value)=>Index.TryGetValue(key,out value);
        public void Add(TKey key,TValue value){Index.Add(key,value);entries.Add(new Entry{key=key,value=value});}
        public bool TryAdd(TKey key,TValue value){if(Index.ContainsKey(key))return false;Add(key,value);return true;}
        public void OnBeforeSerialize(){}
        public void OnAfterDeserialize()=>index=null;
    }
}
